using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sena.Tests.Editor
{
    /// <summary>
    /// Comprueba que los detectores de SceneAudit encuentran lo que dicen encontrar.
    /// Sin esto, SceneIntegrityTests podría pasar en verde aunque el detector no funcionara.
    /// Trabaja en una escena de vista previa aislada, para no tocar la escena abierta en el Editor.
    /// </summary>
    public sealed class SceneAuditTests
    {
        private Scene _scene;
        private readonly System.Collections.Generic.List<Object> _assets = new System.Collections.Generic.List<Object>();

        [SetUp]
        public void CrearEscena() => _scene = EditorSceneManager.NewPreviewScene();

        [TearDown]
        public void CerrarEscena()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
            foreach (Object asset in _assets) Object.DestroyImmediate(asset);
            _assets.Clear();
        }

        [Test]
        public void ReferenciaABorrado_SeReporta()
        {
            GameObject target = Create("Destino");
            Create("Sostiene").AddComponent<FixedJoint>().connectedBody = target.AddComponent<Rigidbody>();

            Object.DestroyImmediate(target);

            CollectionAssert.IsNotEmpty(SceneAudit.MissingReferences(_scene, _ => true));
        }

        [Test]
        public void ReferenciaVaciaOValida_NoSeReporta()
        {
            GameObject target = Create("Destino");
            GameObject holder = Create("Sostiene");
            holder.AddComponent<FixedJoint>().connectedBody = target.AddComponent<Rigidbody>();
            holder.AddComponent<HingeJoint>();

            CollectionAssert.IsEmpty(SceneAudit.MissingReferences(_scene, _ => true));
        }

        // Falla si la prueba cerrara una escena que ya estaba abierta en el Editor (se perderían cambios sin guardar).
        [Test]
        public void EscenaYaAbierta_NoSeCierra()
        {
            string path = SceneAudit.ProjectScenes().First();
            using var outer = new OpenedScene(path);
            using (new OpenedScene(path)) { }
            Assert.IsTrue(outer.Scene.isLoaded);
        }

        [TestCase("SIS.T3.E04", true)]
        [TestCase("MOT.T1.X02", true)]
        [TestCase("SIS.T3.E4", false)]
        [TestCase("sis.T3.E04", false)]
        [TestCase("SIS.T3.E04 ", false)]
        public void FormaDeIds(string id, bool valid) => Assert.AreEqual(valid, SceneAudit.EventId.IsMatch(id));

        /// <summary>Un módulo que se arma por partes puede tener la tarea 1 y la 5: se revisa cada una contra sus propios datos.</summary>
        [Test]
        public void TareasSaltadasEnOrden_NoSeReportan() =>
            CollectionAssert.IsEmpty(SceneAudit.AuditEventIds(Runner(Task(1, "MON.T1.A01"), Task(5, "MON.T5.R01"))).Problems);

        [Test]
        public void TareasEnDesorden_SeReportan() =>
            CollectionAssert.IsNotEmpty(SceneAudit.AuditEventIds(Runner(Task(5, "MON.T5.R01"), Task(1, "MON.T1.A01"))).Problems);

        [Test]
        public void IdDeOtraTarea_SeReporta() =>
            CollectionAssert.IsNotEmpty(SceneAudit.AuditEventIds(Runner(Task(1, "MON.T1.A01"), Task(5, "MON.T1.A01"))).Problems);

        /// <summary>Una tarea con datos del número indicado que usa el id dado, como lo escribe el constructor de la escena.</summary>
        private Sena.Interaction.KitTask Task(int number, string usedId)
        {
            var definition = ScriptableObject.CreateInstance<Sena.Runtime.TaskDefinition>();
            _assets.Add(definition);
            definition.events.Add(new Sena.Runtime.EventDefinition { id = $"MON.T{number}.A01" });
            definition.events.Add(new Sena.Runtime.EventDefinition { id = $"MON.T{number}.R01" });
            var task = Create($"Tarea {number}").AddComponent<Sena.Interaction.KitTask>();
            var fields = new SerializedObject(task);
            fields.FindProperty("definition").objectReferenceValue = definition;
            fields.FindProperty("protectionEventId").stringValue = usedId;
            fields.FindProperty("sequenceEventId").stringValue = $"MON.T{number}.R01";
            fields.ApplyModifiedPropertiesWithoutUndo();
            return task;
        }

        private Sena.Runtime.ModuleRunner Runner(params Sena.Runtime.TaskController[] tasks)
        {
            var module = ScriptableObject.CreateInstance<Sena.Runtime.ModuleDefinition>();
            _assets.Add(module);
            module.code = "MON";
            var runner = Create("Flujo").AddComponent<Sena.Runtime.ModuleRunner>();
            var fields = new UnityEditor.SerializedObject(runner);
            fields.FindProperty("module").objectReferenceValue = module;
            SerializedProperty list = fields.FindProperty("tasks");
            list.arraySize = tasks.Length;
            for (int i = 0; i < tasks.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = tasks[i];
            fields.ApplyModifiedPropertiesWithoutUndo();
            return runner;
        }

        private GameObject Create(string name)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, _scene);
            return go;
        }
    }
}
