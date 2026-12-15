using System.Linq;
using NUnit.Framework;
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

        [SetUp]
        public void CrearEscena() => _scene = EditorSceneManager.NewPreviewScene();

        [TearDown]
        public void CerrarEscena() => EditorSceneManager.ClosePreviewScene(_scene);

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

        private GameObject Create(string name)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, _scene);
            return go;
        }
    }
}
