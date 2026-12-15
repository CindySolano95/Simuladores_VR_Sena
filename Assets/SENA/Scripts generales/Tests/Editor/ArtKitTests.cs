using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Sena.EditorTools;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Sena.Tests.Editor
{
    /// <summary>
    /// ModelKit compartido y ArtContext: rutas, escala real, sustitutos provisionales, anclajes y modos
    /// graybox/producción. Los modelos son objetos en memoria servidos por un cargador de prueba: no se crean assets.
    /// </summary>
    public sealed class ArtKitTests
    {
        private const string Folder = "Assets/Prueba/Arte";

        private Scene _scene;
        private Transform _parent;
        private readonly Dictionary<string, GameObject> _assets = new Dictionary<string, GameObject>();

        [SetUp]
        public void Preparar()
        {
            _scene = EditorSceneManager.NewPreviewScene();
            _parent = new GameObject("Contenido").transform;
            SceneManager.MoveGameObjectToScene(_parent.gameObject, _scene);
            _assets.Clear();
        }

        [TearDown]
        public void Limpiar()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
            foreach (GameObject asset in _assets.Values)
                if (asset != null) Object.DestroyImmediate(asset);
        }

        // ---------- Rutas ----------

        [TestCase("Assets/A", "m.fbx", "Assets/A/m.fbx")]
        [TestCase("Assets/A/", "m.fbx", "Assets/A/m.fbx")]
        [TestCase("Assets/A", "sub/m.prefab", "Assets/A/sub/m.prefab")]
        [TestCase("Assets\\A\\", "m.fbx", "Assets/A/m.fbx")]
        public void PathOf_UneCarpetaYArchivo(string folder, string file, string expected) =>
            Assert.AreEqual(expected, ModelKit.PathOf(folder, file));

        [Test]
        public void ModelKit_ArchivoInexistente_LanzaFileNotFoundConLaRuta()
        {
            var error = Assert.Throws<FileNotFoundException>(() => ModelKit.Model(_parent, Folder, "no_existe.fbx", Vector3.zero));
            StringAssert.Contains(Folder + "/no_existe.fbx", error.Message);
            Assert.AreEqual(0, _parent.childCount, "No debe quedar un nodo huérfano");
        }

        // ---------- Escala ----------

        [Test]
        public void Build_ConTamano_AjustaElLadoMasLargo()
        {
            Transform node = ModelKit.Build(_parent, Box("caja", new Vector3(2f, 1f, 0.5f)), "caja", Vector3.zero, 0.5f);
            Assert.AreEqual(0.5f, SceneKit.BoundsOf(node).size.x, 1e-4f);
        }

        [Test]
        public void Build_SinTamano_ConservaLaEscalaReal()
        {
            Transform node = ModelKit.Build(_parent, Box("caja", new Vector3(2f, 1f, 0.5f)), "caja", Vector3.zero);
            Assert.AreEqual(new Vector3(2f, 1f, 0.5f), SceneKit.BoundsOf(node).size);
            Assert.AreEqual(Vector3.one, node.Find("Modelo").localScale);
        }

        [Test]
        public void Build_ApoyadoEnLaBase_PoneLaBaseEnElNodo()
        {
            Transform node = ModelKit.Build(_parent, Box("caja", Vector3.one, new Vector3(3f, 3f, 3f)), "caja", new Vector3(0f, 1f, 0f));
            Bounds bounds = SceneKit.BoundsOf(node);
            Assert.AreEqual(1f, bounds.min.y, 1e-4f);
            Assert.AreEqual(0f, bounds.center.x, 1e-4f);
        }

        [Test]
        public void Build_PivoteOriginal_NoRecentra()
        {
            Transform node = ModelKit.Build(_parent, Box("caja", Vector3.one, new Vector3(3f, 3f, 3f)), "caja", Vector3.zero, pivot: ModelPivot.AsAuthored);
            Assert.AreEqual(new Vector3(3f, 3f, 3f), SceneKit.BoundsOf(node).center);
        }

        [Test]
        public void Build_PivoteOriginalSinMallas_NoFalla()
        {
            var empty = new GameObject("vacio");
            SceneManager.MoveGameObjectToScene(empty, _scene);
            Transform node = ModelKit.Build(_parent, empty, "vacio", Vector3.one, pivot: ModelPivot.AsAuthored);
            Assert.AreEqual(Vector3.one, node.localPosition);
        }

        [Test]
        public void Build_QuitaCollidersYSombras()
        {
            Transform node = ModelKit.Build(_parent, Box("caja", Vector3.one, withCollider: true), "caja", Vector3.zero);
            Assert.IsEmpty(node.GetComponentsInChildren<Collider>(true));
            Assert.IsTrue(node.GetComponentsInChildren<Renderer>(true).All(r => r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off));
        }

        [Test]
        public void ArtContext_ModeloExistente_UsaEscalaRealSinNormalizar()
        {
            Register("motor.prefab", Box("motor", new Vector3(0.8f, 0.6f, 1.2f)));
            ArtModel model = Graybox().Model(_parent, Spec("motor.prefab"), Vector3.zero);
            Assert.IsFalse(model.IsPlaceholder);
            Assert.AreEqual(1.2f, SceneKit.BoundsOf(model.Node).size.z, 1e-4f);
        }

        [Test]
        public void ArtContext_ColocaElNodoYConservaLaRotacionDelArte()
        {
            GameObject motor = Box("motor", Vector3.one);
            motor.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Register("motor.prefab", motor);

            ArtModel model = Graybox().Model(_parent, Spec("motor.prefab"), new Vector3(1f, 0f, 2f), new Vector3(0f, 45f, 0f));

            Assert.AreEqual(new Vector3(1f, 0f, 2f), model.Node.localPosition);
            Assert.AreEqual(45f, model.Node.localEulerAngles.y, 1e-3f);
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.Euler(0f, 90f, 0f), model.Node.Find("Modelo").localRotation), 0.01f);
        }

        // ---------- Sustituto provisional ----------

        [Test]
        public void Graybox_ModeloFaltante_UsaProvisionalDelTamanoDeLosDatos()
        {
            LogAssert.Expect(LogType.Warning, new Regex("motor.prefab.*provisional"));
            ArtContext art = Graybox();
            ArtModel model = art.Model(_parent, Spec("motor.prefab", size: new Vector3(0.8f, 0.6f, 1.2f)), Vector3.zero);

            Assert.IsTrue(model.IsPlaceholder);
            Assert.IsTrue(model.Node.GetComponentsInChildren<Transform>(true).Any(t => t.name == ModelKit.PlaceholderMarker), "El provisional debe quedar marcado");
            Bounds bounds = SceneKit.BoundsOf(model.Node);
            Assert.AreEqual(new Vector3(0.8f, 0.6f, 1.2f).ToString("F3"), bounds.size.ToString("F3"));
            Assert.AreEqual(0f, bounds.min.y, 1e-4f, "El provisional se apoya en su base");
            Assert.AreEqual(1, art.Issues.Count);
        }

        [Test]
        public void Produccion_ModeloFaltante_Falla()
        {
            var error = Assert.Throws<ArtContractException>(() => Production().Model(_parent, Spec("motor.prefab"), Vector3.zero));
            StringAssert.Contains(Folder + "/motor.prefab", error.Message);
        }

        [Test]
        public void Graybox_Provisional_TieneLosAnclajesDeLosDatos()
        {
            LogAssert.Expect(LogType.Warning, new Regex("provisional"));
            ArtModel model = Graybox().Model(_parent, Spec("motor.prefab", anchors: Anchor("ANC_OBD", new Vector3(0.1f, 0.2f, 0.3f))), Vector3.zero);
            Assert.AreEqual(new Vector3(0.1f, 0.2f, 0.3f), model.Node.InverseTransformPoint(model.Anchor("ANC_OBD").position));
            Assert.IsNotNull(model.Anchor("ANC_OBD").Find(ModelKit.PlaceholderMarker), "El anclaje sacado de los datos debe quedar marcado");
        }

        [Test]
        public void Produccion_ModeloMarcadoComoProvisional_Falla()
        {
            GameObject motor = Box("motor", Vector3.one);
            Child(motor.transform, ModelKit.PlaceholderMarker, Vector3.zero);
            Register("motor.prefab", motor);
            var error = Assert.Throws<ArtContractException>(() => Production().Model(_parent, Spec("motor.prefab"), Vector3.zero));
            StringAssert.Contains("provisional", error.Message);
        }

        [Test]
        public void Graybox_ModeloMarcadoComoProvisional_SeUsaYSeInforma()
        {
            GameObject motor = Box("motor", Vector3.one);
            Child(motor.transform, ModelKit.PlaceholderMarker, Vector3.zero);
            Register("motor.prefab", motor);
            LogAssert.Expect(LogType.Warning, new Regex("motor.prefab.*provisional"));
            ArtContext art = Graybox();
            Assert.IsTrue(art.Model(_parent, Spec("motor.prefab"), Vector3.zero).IsPlaceholder);
            Assert.AreEqual(1, art.Issues.Count);
        }

        // ---------- Anclajes ----------

        [Test]
        public void Anclaje_Existente_SeUsaElDelArte()
        {
            GameObject motor = Box("motor", Vector3.one);
            Child(motor.transform, "ANC_OBD", new Vector3(0.4f, 0.1f, 0f));
            Register("motor.prefab", motor);

            ArtContext art = Production();
            ArtModel model = art.Model(_parent, Spec("motor.prefab", anchors: Anchor("ANC_OBD", Vector3.zero)), Vector3.zero);

            Assert.AreEqual("ANC_OBD", model.Anchor("ANC_OBD").name);
            Assert.AreEqual(0.4f, model.Node.InverseTransformPoint(model.Anchor("ANC_OBD").position).x, 1e-4f);
            Assert.IsNull(model.Anchor("ANC_OBD").Find(ModelKit.PlaceholderMarker), "Un anclaje del arte no es provisional");
            Assert.IsEmpty(art.Issues);
        }

        [Test]
        public void Graybox_AnclajeFaltante_SeCreaEnLaPosicionDeLosDatosYAvisa()
        {
            Register("motor.prefab", Box("motor", Vector3.one));
            LogAssert.Expect(LogType.Warning, new Regex("ANC_SCHRADER"));
            ArtContext art = Graybox();
            ArtModel model = art.Model(_parent, Spec("motor.prefab", anchors: Anchor("ANC_SCHRADER", new Vector3(0f, 0.5f, 0f), new Vector3(90f, 0f, 0f))), Vector3.zero);

            Transform anchor = model.Anchor("ANC_SCHRADER");
            Assert.AreEqual(new Vector3(0f, 0.5f, 0f), model.Node.InverseTransformPoint(anchor.position));
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.Euler(90f, 0f, 0f), Quaternion.Inverse(model.Node.rotation) * anchor.rotation), 0.01f);
            Assert.IsNotNull(anchor.Find(ModelKit.PlaceholderMarker), "El anclaje sacado de los datos debe quedar marcado");
            Assert.AreEqual(1, art.Issues.Count);
        }

        [Test]
        public void Produccion_AnclajeFaltante_Falla()
        {
            Register("motor.prefab", Box("motor", Vector3.one));
            var error = Assert.Throws<ArtContractException>(() =>
                Production().Model(_parent, Spec("motor.prefab", anchors: Anchor("ANC_SCHRADER", Vector3.zero)), Vector3.zero));
            StringAssert.Contains("ANC_SCHRADER", error.Message);
            Assert.AreEqual(0, _parent.childCount, "Un modelo rechazado no debe quedar a medio construir");
        }

        [Test]
        public void Graybox_AnclajeDuplicado_UsaElPrimeroYAvisa()
        {
            GameObject motor = Box("motor", Vector3.one);
            Child(motor.transform, "ANC_PERNO_01", new Vector3(0.1f, 0f, 0f));
            Child(motor.transform, "ANC_PERNO_01", new Vector3(0.9f, 0f, 0f));
            Register("motor.prefab", motor);
            LogAssert.Expect(LogType.Warning, new Regex("ANC_PERNO_01.*2"));

            ArtContext art = Graybox();
            ArtModel model = art.Model(_parent, Spec("motor.prefab", anchors: Anchor("ANC_PERNO_01", Vector3.zero)), Vector3.zero);

            Assert.AreEqual(0.1f, model.Node.InverseTransformPoint(model.Anchor("ANC_PERNO_01").position).x, 1e-4f);
            Assert.AreEqual(1, art.Issues.Count);
        }

        [Test]
        public void Produccion_AnclajeDuplicado_Falla()
        {
            GameObject motor = Box("motor", Vector3.one);
            Child(motor.transform, "ANC_PERNO_01", Vector3.zero);
            Child(motor.transform, "ANC_PERNO_01", Vector3.one);
            Register("motor.prefab", motor);
            Assert.Throws<ArtContractException>(() =>
                Production().Model(_parent, Spec("motor.prefab", anchors: Anchor("ANC_PERNO_01", Vector3.zero)), Vector3.zero));
            Assert.AreEqual(0, _parent.childCount, "Un modelo rechazado no debe quedar a medio construir");
        }

        [Test]
        public void Anclaje_NoDeclarado_Falla() =>
            Assert.Throws<KeyNotFoundException>(() =>
            {
                Register("motor.prefab", Box("motor", Vector3.one));
                Production().Model(_parent, Spec("motor.prefab"), Vector3.zero).Anchor("ANC_OTRO");
            });

        [TestCase("ANC_A", "ANC_A")]
        [TestCase("ANC_A", "")]
        public void Spec_ConAnclajesRepetidosOVacios_SeRechaza(string first, string second)
        {
            Register("motor.prefab", Box("motor", Vector3.one));
            ModelSpec spec = Spec("motor.prefab", anchors: new[] { Anchor(first, Vector3.zero)[0], Anchor(second, Vector3.zero)[0] });
            Assert.Throws<ArgumentException>(() => Graybox().Model(_parent, spec, Vector3.zero));
            Assert.Throws<ArgumentException>(() => Graybox().Inspect(spec));
        }

        [Test]
        public void Spec_SinArchivo_SeRechaza() =>
            Assert.Throws<ArgumentException>(() => Graybox().Model(_parent, Spec(""), Vector3.zero));

        // ---------- Validación estricta sin construir ----------

        [Test]
        public void Inspect_ArteCompleto_NoTieneProblemas()
        {
            GameObject motor = Box("motor", Vector3.one);
            Child(motor.transform, "ANC_OBD", Vector3.zero);
            Register("motor.prefab", motor);
            CollectionAssert.IsEmpty(Production().Inspect(Spec("motor.prefab", anchors: Anchor("ANC_OBD", Vector3.zero))));
        }

        [Test]
        public void Inspect_ReportaFaltantesDuplicadosYProvisionales()
        {
            GameObject tapa = Box("tapa", Vector3.one);
            Child(tapa.transform, "ANC_PERNO_01", Vector3.zero);
            Child(tapa.transform, "ANC_PERNO_01", Vector3.one);
            Child(tapa.transform, ModelKit.PlaceholderMarker, Vector3.zero);
            Register("tapa.prefab", tapa);

            List<string> problems = Production().Inspect(Spec("tapa.prefab", anchors: new[] { Anchor("ANC_PERNO_01", Vector3.zero)[0], Anchor("ANC_PERNO_02", Vector3.zero)[0] }));
            List<string> missingFile = Production().Inspect(Spec("motor.prefab"));

            Assert.AreEqual(3, problems.Count, string.Join("\n", problems));
            Assert.IsTrue(problems.Any(p => p.Contains("ANC_PERNO_01")), "duplicado");
            Assert.IsTrue(problems.Any(p => p.Contains("ANC_PERNO_02")), "faltante");
            Assert.IsTrue(problems.Any(p => p.Contains("provisional")), "provisional");
            Assert.AreEqual(1, missingFile.Count);
        }

        [Test]
        public void Inspect_NoCreaObjetos()
        {
            Register("motor.prefab", Box("motor", Vector3.one));
            int before = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Length;
            Production().Inspect(Spec("motor.prefab", anchors: Anchor("ANC_OBD", Vector3.zero)));
            Assert.AreEqual(before, Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Length);
        }

        // ---------- Ayudas ----------

        private ArtContext Graybox() => new ArtContext(Folder, ArtMode.Graybox, Load);
        private ArtContext Production() => new ArtContext(Folder, ArtMode.Production, Load);

        private GameObject Load(string path) =>
            _assets.TryGetValue(path, out GameObject asset) ? asset : null;

        private void Register(string file, GameObject asset) => _assets[Folder + "/" + file] = asset;

        private static ModelSpec Spec(string file, Vector3? size = null, AnchorSpec[] anchors = null) =>
            new ModelSpec { file = file, placeholderSize = size ?? new Vector3(0.2f, 0.2f, 0.2f), anchors = anchors ?? Array.Empty<AnchorSpec>() };

        private static AnchorSpec[] Anchor(string name, Vector3 position, Vector3 euler = default) =>
            new[] { new AnchorSpec { name = name, position = position, euler = euler } };

        /// <summary>Caja en memoria que hace de modelo; queda fuera de las escenas hasta que se instancia.</summary>
        private GameObject Box(string name, Vector3 size, Vector3 offset = default, bool withCollider = false)
        {
            var root = new GameObject(name);
            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            if (!withCollider) Object.DestroyImmediate(mesh.GetComponent<Collider>());
            mesh.transform.SetParent(root.transform, false);
            mesh.transform.localScale = size;
            mesh.transform.localPosition = offset;
            SceneManager.MoveGameObjectToScene(root, _scene);
            _assets["__" + name + Guid.NewGuid()] = root;
            return root;
        }

        private static void Child(Transform parent, string name, Vector3 position)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
        }
    }
}
