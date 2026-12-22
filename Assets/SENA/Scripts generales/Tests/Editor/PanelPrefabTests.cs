using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sena.EditorTools;
using Sena.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sena.Tests.Editor
{
    /// <summary>
    /// Los paneles comunes son prefabs compartidos: un cambio en el prefab llega a todos los módulos.
    /// Cada escena solo puede ajustar la raíz (dónde queda y de qué tamaño); nada de su contenido.
    /// </summary>
    public sealed class PanelPrefabTests
    {
        /// <summary>Cada escena y la clave de su módulo, que decide la variante de la misión.</summary>
        private static readonly object[] Scenes =
        {
            new object[] { "Assets/SENA/Bienvenida/Escenas/Bienvenida.unity", "" },
            new object[] { "Assets/SENA/Modulo_Ambiental/Escenas/Modulo1_Ambiental.unity", "M1" },
            new object[] { "Assets/SENA/Modulo_Diesel/Escenas/Modulo4_Diesel_Garaje.unity", "M4" },
            new object[] { "Assets/SENA/Modulo_Sistemas/Escenas/Modulo5_Sistemas.unity", "M5" }
        };

        private static readonly Dictionary<Type, string> Shared = new Dictionary<Type, string>
        {
            { typeof(DialogPanel), CommonPanels.DialogPath },
            { typeof(MissionPanel), CommonPanels.MissionBasePath },
            { typeof(ResultPanel), CommonPanels.ResultPath },
            { typeof(PauseMenu), CommonPanels.PausePath },
            { typeof(TaskHud), CommonPanels.HudPath }
        };

        /// <summary>Lo único que una escena le cambia a su panel: el lugar, el giro, el tamaño y el nombre de la raíz.</summary>
        private static readonly string[] RootSettings = { "m_LocalPosition", "m_LocalRotation", "m_LocalScale", "m_LocalEulerAnglesHint", "m_RootOrder", "m_Name" };

        [TestCaseSource(nameof(Scenes))]
        public void LosPanelesComunes_SonElPrefabCompartidoSinCambiosAdentro(string scene, string moduleKey)
        {
            using var opened = new OpenedScene(scene);
            Component[] panels = Panels(opened.Scene).ToArray();
            Assert.IsNotEmpty(panels, $"{scene} no tiene paneles comunes.");
            foreach (Component panel in panels)
            {
                GameObject root = panel.gameObject;
                Assert.IsTrue(PrefabUtility.IsOutermostPrefabInstanceRoot(root), $"{root.name} en {scene} no es un prefab compartido.");
                string expected = panel is MissionPanel ? CommonPanels.MissionPath(moduleKey) : Shared[panel.GetType()];
                Assert.AreEqual(expected, AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(root)), $"{root.name} en {scene} no sale de {expected}.");
                Assert.AreEqual(Shared[panel.GetType()], BaseOf(root), $"{root.name} en {scene} no sale del panel común.");

                string[] inside = PrefabUtility.GetPropertyModifications(root)
                    .Where(m => !(IsRoot(m.target, root) && RootSettings.Any(s => m.propertyPath.StartsWith(s, StringComparison.Ordinal))))
                    .Select(m => $"{m.target?.name}.{m.propertyPath}").ToArray();
                CollectionAssert.IsEmpty(inside, $"{root.name} en {scene} cambia el contenido del prefab: esos cambios no llegarían a los demás módulos.");
                CollectionAssert.IsEmpty(PrefabUtility.GetAddedGameObjects(root), $"{root.name} en {scene} tiene objetos agregados.");
                CollectionAssert.IsEmpty(PrefabUtility.GetAddedComponents(root), $"{root.name} en {scene} tiene componentes agregados.");
                CollectionAssert.IsEmpty(PrefabUtility.GetRemovedComponents(root), $"{root.name} en {scene} le quitó componentes.");
                CollectionAssert.IsEmpty(PrefabUtility.GetRemovedGameObjects(root), $"{root.name} en {scene} le quitó objetos.");
            }
        }

        // La variante de cada módulo solo pone su color de estación; todo lo demás lo hereda de la misión base.
        [Test]
        public void CadaVarianteDeMision_SoloCambiaElCirculoDeEstacion()
        {
            string[] variants = AssetDatabase.FindAssets("t:Prefab", new[] { CommonPanels.Folder.TrimEnd('/') })
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => p != CommonPanels.MissionBasePath && p.Contains("Panel de mision")).ToArray();
            Assert.IsNotEmpty(variants);
            foreach (string path in variants)
            {
                GameObject variant = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.AreEqual(PrefabAssetType.Variant, PrefabUtility.GetPrefabAssetType(variant), $"{path} no es variante.");
                Assert.AreEqual(CommonPanels.MissionBasePath, AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(variant)));
                string key = path.Substring(path.LastIndexOf(' ') + 1).Replace(".prefab", "");
                Image[] circles = variant.GetComponentsInChildren<Image>(true).Where(i => i.name == CommonPanels.StationCircle).ToArray();
                Assert.AreEqual(CommonPanels.Stations, circles.Length, path);
                foreach (Image circle in circles) Assert.AreEqual(CommonPanels.StationIcon + key, circle.sprite.name, path);

                string[] others = PrefabUtility.GetPropertyModifications(variant)
                    .Where(m => !(m.target is Image image && image.name == CommonPanels.StationCircle && m.propertyPath == "m_Sprite"))
                    .Where(m => !(IsRoot(m.target, variant) && RootSettings.Any(s => m.propertyPath.StartsWith(s, StringComparison.Ordinal))))
                    .Select(m => $"{m.target?.name}.{m.propertyPath}").ToArray();
                CollectionAssert.IsEmpty(others, $"{path} cambia más que el círculo de estación.");
            }
        }

        [Test]
        public void ElTablero_AlcanzaParaLaTareaMasLarga()
        {
            int longest = AssetDatabase.FindAssets("t:TaskDefinition")
                .Select(g => AssetDatabase.LoadAssetAtPath<TaskDefinition>(AssetDatabase.GUIDToAssetPath(g)))
                .Max(t => t.steps.Count);
            TaskHud hud = AssetDatabase.LoadAssetAtPath<GameObject>(CommonPanels.HudPath).GetComponent<TaskHud>();
            int rows = new SerializedObject(hud).FindProperty("steps").arraySize;
            Assert.AreEqual(rows, CommonPanels.HudRows(), "El generador debe medir el tablero real.");
            Assert.GreaterOrEqual(rows, longest, "Una tarea tiene más pasos que filas el tablero.");
        }

        /// <summary>
        /// Los que usa el flujo de la escena como paneles comunes. Bienvenida tiene otros con el mismo componente,
        /// como la tarjeta, que son propios y no cuentan.
        /// </summary>
        // Mientras un módulo arma sus tareas, la misión muestra las que hay y deja vacías las demás estaciones.
        [Test]
        public void LaMision_ConMenosTareasQueEstaciones_DejaVaciasLasQueFaltan()
        {
            var module = ScriptableObject.CreateInstance<ModuleDefinition>();
            var task = ScriptableObject.CreateInstance<TaskDefinition>();
            task.place = "Laboratorio";
            task.placeDetail = "alistar";
            var panel = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CommonPanels.MissionBasePath));
            try
            {
                MissionPanel mission = panel.GetComponent<MissionPanel>();
                Assert.DoesNotThrow(() => mission.ShowAndWait(module, new[] { task, task }));
                var places = new SerializedObject(mission).FindProperty("places");
                Assert.AreEqual("Laboratorio", TextOf(places.GetArrayElementAtIndex(1)));
                Assert.AreEqual("", TextOf(places.GetArrayElementAtIndex(2)));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(panel);
                UnityEngine.Object.DestroyImmediate(task);
                UnityEngine.Object.DestroyImmediate(module);
            }
        }

        private static string TextOf(SerializedProperty label) =>
            new SerializedObject(label.objectReferenceValue).FindProperty("m_text").stringValue;

        private static IEnumerable<Component> Panels(Scene scene) =>
            scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true))
                .Where(b => b != null)
                .SelectMany(b =>
                {
                    var fields = new SerializedObject(b);
                    return CommonPanels.Fields.Select(f => fields.FindProperty(f)?.objectReferenceValue as Component);
                })
                .Where(c => c != null && Shared.ContainsKey(c.GetType()))
                .Distinct();

        /// <summary>El prefab del que sale, saltando la variante del módulo.</summary>
        private static string BaseOf(GameObject root)
        {
            GameObject source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(root);
            return AssetDatabase.GetAssetPath(source);
        }

        private static bool IsRoot(UnityEngine.Object target, GameObject root)
        {
            GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(root);
            return target == source || target == source.transform;
        }
    }
}
