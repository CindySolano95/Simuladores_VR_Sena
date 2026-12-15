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

            for (int i = 0; i < tasks.arraySize; i++)
            {
                var task = (TaskController)tasks.GetArrayElementAtIndex(i).objectReferenceValue;
                if (task == null || task.Definition == null)
                {
                    report.Problems.Add($"{module.code} tarea {i + 1}: sin componente o sin datos");
                    continue;
                }

                string label = $"{module.code} tarea {i + 1}";
                string prefix = $"{module.code}.T{i + 1}.";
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
