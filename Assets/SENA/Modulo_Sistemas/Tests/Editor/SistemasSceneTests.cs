using System;
using System.Linq;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using Sena.Tests.Editor;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Sena.Modulo.Sistemas.Tests
{
    /// <summary>
    /// Regresión de la escena generada de M05. Solo lee: la escena se abre aditiva y se cierra sin guardar.
    /// La revisión de ids contra los datos (D5) es genérica y está en SceneIntegrityTests; aquí se fija su línea base.
    /// </summary>
    public sealed class SistemasSceneTests
    {
        private const string ScenePath = "Assets/SENA/Modulo_Sistemas/Escenas/Modulo5_Sistemas.unity";
        private const string DataFolder = "Assets/SENA/DATA/Sistemas/";

        private OpenedScene _opened;
        private ModuleRunner _runner;
        private SerializedObject _serializedRunner;

        [OneTimeSetUp]
        public void Open()
        {
            _opened = new OpenedScene(ScenePath);
            ModuleRunner[] runners = SceneAudit.AllComponents<ModuleRunner>(_opened.Scene).ToArray();
            Assert.AreEqual(1, runners.Length, "Debe haber un único ModuleRunner");
            _runner = runners[0];
            _serializedRunner = new SerializedObject(_runner);
        }

        [OneTimeTearDown]
        public void Close()
        {
            _serializedRunner?.Dispose();
            _opened?.Dispose();
        }

        private Object Field(string name) => _serializedRunner.FindProperty(name).objectReferenceValue;

        private TaskController[] Tasks()
        {
            SerializedProperty tasks = _serializedRunner.FindProperty("tasks");
            return Enumerable.Range(0, tasks.arraySize)
                .Select(i => (TaskController)tasks.GetArrayElementAtIndex(i).objectReferenceValue)
                .ToArray();
        }

        private static int ArraySize(Object target, string property)
        {
            using var serialized = new SerializedObject(target);
            return serialized.FindProperty(property).arraySize;
        }

        // Falla si la escena de M05 queda fuera de las pruebas genéricas de integridad (por ejemplo, al mover su carpeta).
        [Test]
        public void Escena_EstaCubiertaPorLasPruebasGenericas() =>
            CollectionAssert.Contains(SceneAudit.ProjectScenes().ToList(), ScenePath);

        // Falla si el flujo pierde una pieza: sin ella ModuleRunner lanza una excepción al iniciar.
        [Test]
        public void ModuleRunner_EstaConectado()
        {
            string[] required = { "module", "rules", "player", "mission", "dialog", "result", "pauseMenu", "hud", "fader" };
            string[] missing = required.Where(name => Field(name) == null).ToArray();
            Assert.IsEmpty(missing, "Sin asignar: " + string.Join(", ", missing));

            Assert.AreEqual("SIS", ((ModuleDefinition)Field("module")).code);
            Assert.AreEqual("Assets/SENA/DATA/Comun/Reglas.asset", AssetDatabase.GetAssetPath(Field("rules")));
        }

        // Falla si cambia el orden de las estaciones o una tarea apunta a datos de otra.
        [Test]
        public void Tareas_EnOrdenConSusDatos()
        {
            Type[] expectedTypes = { typeof(KitTask), typeof(NetworkSetupTask), typeof(PreventiveMaintenanceTask), typeof(CaptureTask), typeof(ClosingTask) };
            TaskController[] tasks = Tasks();
            Assert.AreEqual(expectedTypes.Length, tasks.Length);
            for (int i = 0; i < tasks.Length; i++)
            {
                Assert.IsNotNull(tasks[i], $"Tarea {i + 1} vacía");
                Assert.AreEqual(expectedTypes[i], tasks[i].GetType(), $"Tarea {i + 1}");
                Assert.AreEqual($"{DataFolder}Tarea_{i + 1}.asset", AssetDatabase.GetAssetPath(tasks[i].Definition), $"Tarea {i + 1}");
                using var serialized = new SerializedObject(tasks[i]);
                foreach (string spot in new[] { "playerSpot", "panelSpot", "noticeSpot", "hudSpot" })
                    Assert.IsNotNull(serialized.FindProperty(spot).objectReferenceValue, $"Tarea {i + 1}: {spot}");
            }
        }

        /// <summary>
        /// Falla si la revisión de ids deja de ver los de M05 (y pasaría en verde sin revisar nada) o si cambia
        /// cuántos hay. Serializados: T1 2 + 9 del kit, T4 1 + 2, T5 7. Constantes: T2 9, T3 8.
        /// </summary>
        [Test]
        public void IdsDeTareas_LineaBase()
        {
            EventIdReport report = SceneAudit.AuditEventIds(_runner);
            Assert.IsEmpty(report.Problems, string.Join("\n", report.Problems));
            Assert.AreEqual(21, report.Serialized, "Ids en la escena");
            Assert.AreEqual(17, report.Constants, "Ids en el código");
        }

        // Línea base de la estructura de M05 descrita en H0. Un cambio intencional exige aprobación.
        [Test]
        public void LineaBase_EstructuraDeTareas()
        {
            TaskController[] tasks = Tasks();

            using (var kit = new SerializedObject(tasks[0]))
            {
                SerializedProperty entries = kit.FindProperty("entries");
                int required = Enumerable.Range(0, entries.arraySize)
                    .Count(i => entries.GetArrayElementAtIndex(i).FindPropertyRelative("required").boolValue);
                Assert.AreEqual(9, entries.arraySize, "Elementos del kit");
                Assert.AreEqual(5, required, "Elementos correctos del kit");
            }

            Assert.AreEqual(3, ArraySize(tasks[2], "anomalies"), "Anomalías de hardware");
            Assert.AreEqual(2, ArraySize(tasks[3], "validEventIds"), "Pruebas válidas");
            Assert.AreEqual(7, ArraySize(tasks[4], "steps"), "Pasos de cierre");
        }
    }
}
