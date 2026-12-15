using System.Globalization;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Sena.EditorTools;
using Sena.Interaction;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using M05 = Sena.Modulo.Sistemas.Editor.ModelKit;

namespace Sena.Modulo.Sistemas.Tests
{
    /// <summary>
    /// Caracterización de ModelKit de M05 con sus modelos reales (línea base de H1.1). Fija el resultado exacto
    /// de llamadas representativas del constructor de M05, para que la extracción al ModelKit compartido no cambie
    /// la escena que se generaría. Trabaja en una escena de vista previa y no crea assets.
    /// </summary>
    public sealed class ModelKitCompatibilityTests
    {
        private const string Generated = "Assets/SENA/Modulo_Sistemas/Generado";

        private Scene _scene;
        private Transform _content;
        private string _previousOutput;

        [SetUp]
        public void Preparar()
        {
            _previousOutput = SceneKit.Output;
            SceneKit.Output = Generated;
            _scene = EditorSceneManager.NewPreviewScene();
            _content = new GameObject("Contenido").transform;
            SceneManager.MoveGameObjectToScene(_content.gameObject, _scene);
        }

        [TearDown]
        public void Limpiar()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
            SceneKit.Output = _previousOutput;
        }

        // Modelo ajustado a un tamaño, girado y apoyado en su base (chasis del mantenimiento).
        [Test]
        public void Model_AjustadoYApoyado() => AssertSnapshot(
            M05.Model(_content, "chasis.fbx", new Vector3(-0.62f, 0.75f, 0.76f), 0.48f, new Vector3(0f, 0f, -90f)),
            "nodo chasis (-0.6200;0.7500;0.7600) (0.0000;0.0000;0.0000) (1.0000;1.0000;1.0000) capa 0\n"
            + "modelo (-0.2312;0.1052;0.0000) (0.0000;0.0000;270.0000) (0.6982;0.6982;0.6982)\n"
            + "colliders del modelo 0\n"
            + "renderers 29, con sombra 0\n"
            + "mallas backpanel_LP,backwall_LP,boltiki_LP,boltiki_LP1,cables_board,cooler_LP,gpu_LP,motherboard_detail_LP,motherboard_LP,powersupply_LP,ram2_LP,block_ram,block_ram1,block_ram2,block_ram3,block_ram4,block_ram5,block_ram6,block_ram7,ram_LP,detalka_LP,Door,frontpanel_LP,frontwall_LP,grid_LP,logo_LP,misc_LP,skeleton_LP,upperwall_LP\n"
            + "limites (0.0000;0.1052;0.0000) (0.4625;0.2104;0.4800)\n");

        // Modelo a su escala original (teclado).
        [Test]
        public void Model_EscalaOriginal() => AssertSnapshot(
            M05.Model(_content, "Keyboard_02.prefab", new Vector3(0f, 0.75f, 0.5f)),
            "nodo Keyboard_02 (0.0000;0.7500;0.5000) (0.0000;0.0000;0.0000) (1.0000;1.0000;1.0000) capa 0\n"
            + "modelo (0.0000;0.0000;0.0000) (0.0000;0.0000;0.0000) (1.0000;1.0000;1.0000)\n"
            + "colliders del modelo 0\n"
            + "renderers 1, con sombra 0\n"
            + "mallas Modelo\n"
            + "limites (0.0000;0.0078;0.0000) (0.3548;0.0155;0.1559)\n");

        // Modelo centrado (no apoyado) y con giro del nodo (toma eléctrica).
        [Test]
        public void Model_CentradoYGirado() => AssertSnapshot(
            M05.Model(_content, "Toma eléctrica regulada.fbx", new Vector3(0.52f, 0.92f, 0.86f), 0.11f, default, false, new Vector3(0f, 180f, 0f)),
            "nodo Toma eléctrica regulada (0.5200;0.9200;0.8600) (0.0000;180.0000;0.0000) (1.0000;1.0000;1.0000) capa 0\n"
            + "modelo (-0.0673;0.0000;0.0069) (0.0000;0.0000;0.0000) (1.0397;1.0397;1.0397)\n"
            + "colliders del modelo 0\n"
            + "renderers 1, con sombra 0\n"
            + "mallas Modelo\n"
            + "limites (0.0000;0.0000;0.0000) (0.0449;0.1100;0.0268)\n");

        // Herramienta con punta, giro del modelo, giro de reposo y malla omitida (brocha).
        [Test]
        public void Tool_ConPuntaYMallaOmitida() => AssertSnapshot(
            M05.Tool(_content, "PaintBrush3.fbx", "Brocha", new Vector3(0.1f, 0.75f, 0.3f), 0.24f, new Vector3(90f, -30f, 0f), new Vector3(0f, 0f, 0.11f), 25f, "PaintBrush3v2").transform,
            "nodo Brocha (0.1000;0.7789;0.3000) (0.0000;25.0000;0.0000) (1.0000;1.0000;1.0000) capa 7\n"
            + "modelo (0.0000;0.0000;0.0000) (90.0000;330.0000;0.0000) (1.0935;1.0935;1.0935)\n"
            + "colliders del modelo 0\n"
            + "renderers 1, con sombra 0\n"
            + "mallas PaintBrush3\n"
            + "limites (0.0000;0.0000;0.0000) (0.1128;0.0538;0.2244)\n"
            + "agarre (0.0000;0.0000;0.0000) (0.0220;0.0538;0.2400) cinemático True\n"
            + "punta (0.0000;0.0000;0.1100)\n"
            + "contorno True\n");

        // Herramienta simple (pulsera antiestática del kit).
        [Test]
        public void Tool_Simple() => AssertSnapshot(
            M05.Tool(_content, "manilla.fbx", "Pulsera antiestática", new Vector3(-0.36f, 0.75f, 0.38f), 0.19f).transform,
            "nodo Pulsera antiestática (-0.3600;0.8108;0.3800) (0.0000;0.0000;0.0000) (1.0000;1.0000;1.0000) capa 7\n"
            + "modelo (-0.0462;-0.0386;-0.0622) (0.0000;0.0000;0.0000) (0.0927;0.0927;0.0927)\n"
            + "colliders del modelo 0\n"
            + "renderers 5, con sombra 0\n"
            + "mallas manilla:manillaMesh,manilla:manillaMesh1,manilla:manillapolySurface5,manilla:manillapolySurface7,manilla:Meshmanilla\n"
            + "limites (0.0000;0.0000;0.0000) (0.1900;0.1177;0.1476)\n"
            + "agarre (0.0000;0.0000;0.0000) (0.1900;0.1177;0.1476) cinemático True\n"
            + "punta -\n"
            + "contorno True\n");

        [Test]
        public void ModeloInexistente_LanzaFileNotFound() =>
            Assert.Throws<System.IO.FileNotFoundException>(() => M05.Model(_content, "no_existe.fbx", Vector3.zero));

        private static void AssertSnapshot(Transform node, string expected)
        {
            string actual = Snapshot(node);
            Assert.AreEqual(expected, actual, "Instantánea actual:\n" + actual);
            if (node.TryGetComponent(out Highlighter highlighter)) AssertTargetsBaked(node, highlighter);
        }

        /// <summary>Como antes de H1.1, las herramientas de M05 dejan fijadas todas sus mallas como destinos del contorno.</summary>
        private static void AssertTargetsBaked(Transform node, Highlighter highlighter)
        {
            using (var serialized = new UnityEditor.SerializedObject(highlighter))
            {
                int expected = node.GetComponentsInChildren<MeshFilter>(true).Length;
                Assert.Greater(expected, 0);
                Assert.AreEqual(expected, serialized.FindProperty("targets").arraySize, "Destinos del contorno fijados");
            }
        }

        /// <summary>Resumen determinista de lo que el constructor deja en la escena para un modelo o herramienta.</summary>
        private static string Snapshot(Transform node)
        {
            var text = new StringBuilder();
            Transform model = node.Find("Modelo");
            text.Append($"nodo {node.name} {V(node.localPosition)} {V(node.localEulerAngles)} {V(node.localScale)} capa {node.gameObject.layer}\n");
            text.Append($"modelo {V(model.localPosition)} {V(model.localEulerAngles)} {V(model.localScale)}\n");
            text.Append($"colliders del modelo {model.GetComponentsInChildren<Collider>(true).Length}\n");
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            text.Append($"renderers {renderers.Length}, con sombra {renderers.Count(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off)}\n");
            text.Append($"mallas {string.Join(",", model.GetComponentsInChildren<MeshFilter>(true).Select(f => f.name))}\n");
            Bounds bounds = SceneKit.BoundsOf(node);
            text.Append($"limites {V(node.InverseTransformPoint(bounds.center))} {V(bounds.size)}\n");

            if (node.TryGetComponent(out ToolItem _))
            {
                var box = node.GetComponent<BoxCollider>();
                text.Append($"agarre {V(box.center)} {V(box.size)} cinemático {node.GetComponent<Rigidbody>().isKinematic}\n");
                Transform tip = node.Find("Punta");
                text.Append($"punta {(tip == null ? "-" : V(tip.localPosition))}\n");
                text.Append($"contorno {node.GetComponent<Highlighter>() != null}\n");
            }
            return text.ToString();
        }

        private static string V(Vector3 v) =>
            string.Format(CultureInfo.InvariantCulture, "({0:F4};{1:F4};{2:F4})", v.x, v.y, v.z);
    }
}
