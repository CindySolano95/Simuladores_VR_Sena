using NUnit.Framework;
using Sena.EditorTools;
using Sena.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Highlighter = Sena.Interaction.Highlighter;

namespace Sena.Modulo.Sistemas.Tests
{
    /// <summary>
    /// SceneKit.Item: por defecto fija los destinos del contorno como hasta ahora (M05); con el parámetro opcional
    /// los deja vacíos para que Highlighter tome las mallas del nodo al mostrarse por primera vez.
    /// Vive en las pruebas de M05 porque usa su carpeta generada, donde el material de contorno ya existe, y así no
    /// crea assets. Puede pasar a Sena.Tests.Editor cuando exista un material de contorno común.
    /// </summary>
    public sealed class SceneKitItemTests
    {
        private Scene _scene;
        private string _previousOutput;

        [SetUp]
        public void Preparar()
        {
            _previousOutput = SceneKit.Output;
            SceneKit.Output = "Assets/SENA/Modulo_Sistemas/Generado";
            _scene = EditorSceneManager.NewPreviewScene();
        }

        [TearDown]
        public void Limpiar()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
            SceneKit.Output = _previousOutput;
        }

        private Transform Node()
        {
            var node = new GameObject("Objeto").transform;
            SceneManager.MoveGameObjectToScene(node.gameObject, _scene);
            GameObject.CreatePrimitive(PrimitiveType.Cube).transform.SetParent(node, false);
            GameObject.CreatePrimitive(PrimitiveType.Sphere).transform.SetParent(node, false);
            return node;
        }

        private static int Targets(ToolItem item)
        {
            using var serialized = new SerializedObject(item.GetComponent<Highlighter>());
            return serialized.FindProperty("targets").arraySize;
        }

        [Test]
        public void PorDefecto_FijaLosDestinosDelContorno() =>
            Assert.AreEqual(2, Targets(SceneKit.Item(Node(), "Objeto")));

        [Test]
        public void ConLlamadaPosicionalDeM05_FijaLosDestinos() =>
            Assert.AreEqual(2, Targets(SceneKit.Item(Node(), "Objeto", new Vector3(0f, 0f, 0.1f), "Detalle")));

        [Test]
        public void SinFijarDestinos_LosDejaVaciosParaResolverAlUsarse() =>
            Assert.AreEqual(0, Targets(SceneKit.Item(Node(), "Objeto", bakeHighlightTargets: false)));
    }
}
