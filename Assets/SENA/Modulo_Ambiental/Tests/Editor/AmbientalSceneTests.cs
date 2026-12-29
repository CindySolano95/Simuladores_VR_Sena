using Sena.Runtime;
using System.Linq;
using Autohand;
using NUnit.Framework;
using Sena.Tests.Editor;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Ambiental.Tests
{
    /// <summary>La escena del diseñador, lista para el visor: sin objetos rotos, con un solo jugador y todo lo generado aparte.</summary>
    public sealed class AmbientalSceneTests
    {
        private const string ScenePath = "Assets/SENA/Modulo_Ambiental/Escenas/Modulo1_Ambiental.unity";
        private static readonly string[] DesignerRoots = { "Zona_SENA_Modulo1", "Instancias_Meshy", "Animales_y_Personas", "Iluminacion", "Sondas", "SENA_Ambiente_Zona" };

        private OpenedScene _opened;

        [OneTimeSetUp]
        public void OpenScene() => _opened = new OpenedScene(ScenePath);

        [OneTimeTearDown]
        public void CloseScene() => _opened?.Dispose();

        [Test]
        public void NoQuedanObjetosRotos()
        {
            string[] broken = SceneAudit.AllObjects(_opened.Scene)
                .Where(o => PrefabUtility.IsPrefabAssetMissing(o) || GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(o) > 0)
                .Select(o => o.name).ToArray();
            CollectionAssert.IsEmpty(broken);
        }

        [Test]
        public void LoGenerado_CuelgaDeUnSoloObjeto()
        {
            string[] roots = _opened.Scene.GetRootGameObjects().Select(r => r.name).ToArray();
            CollectionAssert.AreEquivalent(DesignerRoots.Append("Monitoreo Ambiental (generado)"), roots);
        }

        [Test]
        public void NoSeAgreganLuces()
        {
            GameObject generated = _opened.Scene.GetRootGameObjects().Single(r => r.name == "Monitoreo Ambiental (generado)");
            CollectionAssert.IsEmpty(generated.GetComponentsInChildren<Light>(true));
        }

        /// <summary>El módulo es al aire libre: se ven el cielo y los cerros, y solo un par de ojos dibuja.</summary>
        [Test]
        public void ElJugador_VeElCieloYLosCerros()
        {
            Camera head = SceneAudit.AllComponents<AutoHandPlayer>(_opened.Scene).Single().headCamera;
            Assert.AreEqual(CameraClearFlags.Skybox, head.clearFlags);
            Renderer hills = SceneAudit.AllComponents<Renderer>(_opened.Scene).Single(r => r.name == "Cerros_Lejanos");
            float farthest = SceneAudit.AllComponents<StationStop>(_opened.Scene)
                .Max(s => Vector3.Distance(s.PlayerSpot.position, hills.bounds.center) + hills.bounds.extents.magnitude);
            Assert.GreaterOrEqual(head.farClipPlane, Mathf.Min(farthest, RenderSettings.fogEndDistance));
            CollectionAssert.AreEquivalent(new[] { head }, SceneAudit.AllComponents<Camera>(_opened.Scene).Where(c => c.isActiveAndEnabled && c.targetTexture == null && c.CompareTag("MainCamera")));
            Assert.AreEqual(1, SceneAudit.AllComponents<AudioListener>(_opened.Scene).Count(l => l.isActiveAndEnabled), "Solo un oído.");
        }
    }
}
