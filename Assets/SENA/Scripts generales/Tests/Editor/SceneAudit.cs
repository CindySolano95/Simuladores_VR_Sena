using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Sena.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Sena.Tests.Editor
{
    /// <summary>
    /// Utilidades de prueba para revisar escenas y datos sin modificarlos.
    /// </summary>
    public static class SceneAudit
    {
        /// <summary>Forma de los identificadores de eventos, por ejemplo SIS.T3.E04 o MOT.T1.X02.</summary>
        public static readonly Regex EventId = new Regex(@"^[A-Z]{3}\.T\d+\.[A-Z]\d{2}$");

        /// <summary>
        /// Convención de los campos serializados que guardan ids: terminan en eventId, EventId o EventIds
        /// (KitEntry.eventId, protectionEventId, validEventIds, ClosingStep.eventId...).
        /// </summary>
        private static readonly Regex EventIdField = new Regex(@"[Ee]ventIds?(\.Array\.data\[\d+\])?$");

        /// <summary>Escenas propias del proyecto. Las de paquetes de terceros (PROYECTO) quedan fuera.</summary>
        public static IEnumerable<string> ProjectScenes() =>
            AssetDatabase.FindAssets("t:Scene", new[] { "Assets/SENA" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.IndexOf("/Escenas/", StringComparison.OrdinalIgnoreCase) >= 0
                               && path.IndexOf("/PROYECTO/", StringComparison.OrdinalIgnoreCase) < 0)
                .OrderBy(path => path);

        /// <summary>Si la escena guarda datos de oclusión horneados (los demás no ocultan nada por oclusión).</summary>
        public static bool HasBakedOcclusion(string scenePath) =>
            System.IO.File.ReadLines(scenePath).Any(line => line.TrimStart().StartsWith("m_OcclusionCullingData:") && !line.Contains("fileID: 0}"));

        public static IEnumerable<GameObject> AllObjects(Scene scene) =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject);

        public static IEnumerable<T> AllComponents<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));

        /// <summary>Objetos con componentes cuyo script ya no existe.</summary>
        public static List<string> MissingScripts(Scene scene) =>
            AllObjects(scene)
                .Where(go => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) > 0)
                .Select(PathOf)
                .ToList();

        /// <summary>Referencias serializadas que apuntaban a algo que ya no existe (GUID perdido o objeto borrado).</summary>
        public static List<string> MissingReferences(Scene scene, Func<Component, bool> include)
        {
            var missing = new List<string>();
            foreach (Component component in AllComponents<Component>(scene))
            {
                if (component == null || !include(component)) continue;
                using var serialized = new SerializedObject(component);
                SerializedProperty property = serialized.GetIterator();
                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    if (property.objectReferenceValue == null && property.objectReferenceEntityIdValue.IsValid())
                        missing.Add($"{PathOf(component.gameObject)} · {component.GetType().Name}.{property.propertyPath}");
                }
            }
            return missing;
        }

        /// <summary>
        /// Valores de los campos de id del componente, elegidos por el nombre del campo y no por su contenido,
        /// para que un id vacío o mal escrito también se revise.
        /// </summary>
        public static List<(string path, string id)> SerializedEventIds(Object target)
        {
            var found = new List<(string, string)>();
            using var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.GetIterator();
            while (property.Next(true))
                if (property.propertyType == SerializedPropertyType.String && EventIdField.IsMatch(property.propertyPath))
                    found.Add((property.propertyPath, property.stringValue));
            return found;
        }

        /// <summary>
        /// Ids escritos en el código del tipo como constantes o campos estáticos de solo lectura que empiezan
        /// por el código del módulo. Convención: las tareas declaran sus ids así, nunca como literales sueltos.
        /// </summary>
        public static List<string> ConstantEventIds(Type type, string moduleCode) =>
            type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                .Where(f => f.FieldType == typeof(string) && (f.IsLiteral || f.IsInitOnly))
                .Select(f => (string)(f.IsLiteral ? f.GetRawConstantValue() : f.GetValue(null)))
                .Where(id => id != null && id.StartsWith(moduleCode + "."))
                .ToList();

        /// <summary>
        /// Revisa que cada id usado por las tareas de un ModuleRunner (en la escena o en el código) exista
        /// en los datos de esa misma tarea. Si no existe, EvaluationLedger lanza KeyNotFoundException en plena partida (D5).
        /// Los elementos opcionales del kit son eventos dinámicos y no deben estar en los datos.
        /// </summary>
        public static EventIdReport AuditEventIds(ModuleRunner runner)
        {
            var report = new EventIdReport();
            using var serializedRunner = new SerializedObject(runner);
            var module = (ModuleDefinition)serializedRunner.FindProperty("module").objectReferenceValue;
            SerializedProperty tasks = serializedRunner.FindProperty("tasks");
            if (module == null)
            {
                report.Problems.Add($"{PathOf(runner.gameObject)}: ModuleRunner sin módulo");
                return report;
            }

            int previous = 0;
            for (int i = 0; i < tasks.arraySize; i++)
            {
                var task = (TaskController)tasks.GetArrayElementAtIndex(i).objectReferenceValue;
                if (task == null || task.Definition == null)
                {
                    report.Problems.Add($"{module.code} tarea {i + 1}: sin componente o sin datos");
                    continue;
                }

                // El número es el de sus datos: un módulo que se arma por partes puede saltarse tareas que aún no existen,
                // pero nunca cambiarles el orden.
                int number = NumberOf(task.Definition, module.code) ?? i + 1;
                string label = $"{module.code} tarea {i + 1}";
                if (number <= previous) report.Problems.Add($"{label}: sus datos son de la tarea {number}, que no va después de la {previous}");
                previous = number;
                string prefix = $"{module.code}.T{number}.";
                var defined = new HashSet<string>(task.Definition.events.Select(e => e.id));
                using var serializedTask = new SerializedObject(task);

                foreach ((string path, string id) in SerializedEventIds(task))
                {
                    report.Serialized++;
                    if (string.IsNullOrEmpty(id)) report.Problems.Add($"{label}: {path} está vacío");
                    else if (!id.StartsWith(prefix)) report.Problems.Add($"{label}: {path} usa «{id}», que no es de esta tarea");
                    else if (IsOptionalKitEntry(serializedTask, path))
                    {
                        if (defined.Contains(id)) report.Problems.Add($"{label}: {id} es dinámico y no debe estar en los datos");
                    }
                    else if (!defined.Contains(id)) report.Problems.Add($"{label}: {path} usa «{id}», que no está en sus datos");
                }

                foreach (string id in ConstantEventIds(task.GetType(), module.code))
                {
                    report.Constants++;
                    if (!defined.Contains(id)) report.Problems.Add($"{label}: la constante «{id}» de {task.GetType().Name} no está en sus datos");
                }
            }
            return report;
        }

        /// <summary>El número de tarea que comparten los ids de sus datos, o nada si no tiene eventos o no coinciden.</summary>
        private static int? NumberOf(TaskDefinition definition, string moduleCode)
        {
            int[] numbers = definition.events.Select(e => e.id ?? string.Empty).Where(id => id.StartsWith(moduleCode + ".T"))
                .Select(id => int.TryParse(id.Substring(moduleCode.Length + 2).Split('.')[0], out int n) ? n : 0).Distinct().ToArray();
            return numbers.Length == 1 && numbers[0] > 0 ? numbers[0] : (int?)null;
        }

        private static bool IsOptionalKitEntry(SerializedObject serialized, string path)
        {
            if (!path.StartsWith("entries.Array.data[") || !path.EndsWith(".eventId")) return false;
            SerializedProperty required = serialized.FindProperty(path.Substring(0, path.Length - "eventId".Length) + "required");
            return required != null && !required.boolValue;
        }

        public static string PathOf(GameObject go)
        {
            string path = go.name;
            for (Transform parent = go.transform.parent; parent != null; parent = parent.parent) path = parent.name + "/" + path;
            return path;
        }
    }

    /// <summary>Resultado de SceneAudit.AuditEventIds: problemas encontrados y cuántos ids se revisaron de cada origen.</summary>
    public sealed class EventIdReport
    {
        public readonly List<string> Problems = new List<string>();
        public int Serialized;
        public int Constants;
    }
}
