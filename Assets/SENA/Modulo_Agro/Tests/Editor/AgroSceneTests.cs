using System.Linq;
using Autohand;
using NUnit.Framework;
using Sena.Runtime;
using Sena.Tests.Editor;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Agro.Tests
{
    /// <summary>La finca del diseñador, lista para el visor: sin objetos rotos, con un solo jugador, el arte igual y lo generado aparte.</summary>
    public sealed class AgroSceneTests
    {
        public const string ScenePath = "Assets/SENA/Modulo_Agro/Escenas/Modulo2_Agro.unity";
        private const string GeneratedRoot = "Producción Agropecuaria (generado)";
        private static readonly string[] DesignerRoots = { "Finca_SENA_Modulo2", "Instancias_Meshy", "Animales_y_Personas", "Iluminacion", "Sondas" };
        // Lo que trajo la finca el 28 de diciembre de 2026. Si el diseñador cambia el arte, se actualiza aquí a propósito.
        private const int DesignerRenderers = 1207;
        private const string DesignerFolder = "Assets/SENA/Modulo_Agro/";
        private const string OwnFolder = "Assets/SENA/Modulo_Agro/Generado/";

        private OpenedScene _opened;

        [OneTimeSetUp]
        public void OpenScene() => _opened = new OpenedScene(ScenePath);

        [OneTimeTearDown]
        public void CloseScene() => _opened?.Dispose();

        private GameObject Generated => _opened.Scene.GetRootGameObjects().Single(r => r.name == GeneratedRoot);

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
            CollectionAssert.AreEquivalent(DesignerRoots.Append(GeneratedRoot), roots);
        }

        /// <summary>El viento del surco usa la misma pieza que la ráfaga de Monitoreo: polvo fino, nube baja y hojas.</summary>
        [Test]
        public void ElVientoDelSurco_TienePolvoNubeYHojas()
        {
            SprayWind wind = Generated.GetComponentsInChildren<SprayWind>(true).Single();
            var dust = (ParticleSystem)new SerializedObject(wind).FindProperty("dust").objectReferenceValue;
            CollectionAssert.IsEmpty(WindAudit.Problems(dust).ToArray());
        }

        [Test]
        public void NoSeAgreganLuces() => CollectionAssert.IsEmpty(Generated.GetComponentsInChildren<Light>(true));

        /// <summary>
        /// Con la asistencia, cada superficie que se frota responde al rayo con el paño escogido. Las tareas con varias
        /// paradas tienen superficies fuera de su contenido principal: también esas quedan unidas a la asistencia.
        /// </summary>
        [Test]
        public void CadaFrotadoAsistido_TieneSuAsistencia()
        {
            string[] loose = Generated.GetComponentsInChildren<Sena.Interaction.AssistedRub>(true)
                .Where(rub => new[] { "carry", "surface", "target" }.Any(f => new SerializedObject(rub).FindProperty(f).objectReferenceValue == null))
                .Select(rub => $"{rub.transform.parent.name}/{rub.name}").ToArray();
            CollectionAssert.IsEmpty(loose);
        }

        private static bool Unwired(Object component, params string[] fields) =>
            fields.Any(f => new SerializedObject(component).FindProperty(f).objectReferenceValue == null);

        /// <summary>Con la asistencia, cada cosa se escoge con un solo destino del rayo: repetida, tendría dos.</summary>
        [Test]
        public void CadaCosaQueSeEscoge_TieneUnSoloDestino()
        {
            string[] repeated = Generated.GetComponentsInChildren<Sena.Interaction.AssistedCarry>(true)
                .SelectMany(carry =>
                {
                    SerializedProperty items = new SerializedObject(carry).FindProperty("items");
                    return Enumerable.Range(0, items.arraySize).Select(i => items.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue);
                })
                .GroupBy(item => item).Where(g => g.Count() > 1).Select(g => g.Key != null ? g.Key.name : "(vacío)").ToArray();
            CollectionAssert.IsEmpty(repeated);
        }

        /// <summary>Con la asistencia, cada toque de la bomba (tapa, fugas, palanca y alivio) se hace con el rayo.</summary>
        [Test]
        public void CadaToqueDeLaBomba_TieneSuAsistencia()
        {
            PumpSprayTask pump = Generated.GetComponentsInChildren<PumpSprayTask>(true).Single();
            Sena.Interaction.TouchTarget[] touches = pump.GetComponentsInChildren<Sena.Interaction.TouchTarget>(true);
            Assert.AreEqual(4, touches.Length);
            string[] loose = touches.Where(t => !t.TryGetComponent(out Sena.Interaction.AssistedTouch assisted) || Unwired(assisted, "target", "touch"))
                .Select(t => t.name).ToArray();
            CollectionAssert.IsEmpty(loose);
        }

        /// <summary>Con la asistencia, la prueba y la aplicación se hacen sosteniendo el rayo sobre cada zona.</summary>
        [Test]
        public void LaAplicacion_TieneSuAsistencia()
        {
            PumpSprayTask pump = Generated.GetComponentsInChildren<PumpSprayTask>(true).Single();
            Assert.IsFalse(Unwired(pump, "testHold", "furrowHold"), "La tarea no conoce las zonas asistidas.");
            foreach (Sena.Interaction.AssistedHold hold in new[] { "testHold", "furrowHold" }
                         .Select(f => (Sena.Interaction.AssistedHold)new SerializedObject(pump).FindProperty(f).objectReferenceValue))
                Assert.IsFalse(Unwired(hold, "target"), hold.name);
        }

        /// <summary>Con la asistencia, cada vertido (bulto al balde y balde al comedero) se hace con el rayo y lo escogido.</summary>
        [Test]
        public void CadaVertido_TieneSuAsistencia()
        {
            Sena.Interaction.AssistedPour[] pours = Generated.GetComponentsInChildren<Sena.Interaction.AssistedPour>(true);
            Sena.Interaction.PourSpout[] spouts = Generated.GetComponentsInChildren<Sena.Interaction.PourSpout>(true);
            Assert.AreEqual(2, spouts.Length);
            CollectionAssert.AreEquivalent(spouts, pours.Select(p => new SerializedObject(p).FindProperty("spout").objectReferenceValue));
            string[] loose = pours.Where(p => Unwired(p, "carry", "spout", "into", "hold")).Select(p => p.name).ToArray();
            CollectionAssert.IsEmpty(loose);
        }

        /// <summary>Las mallas del diseñador siguen todas y con sus propios materiales: lo nuestro no tiñe ni reemplaza nada.</summary>
        [Test]
        public void ElArteDelDisenador_QuedaIgual()
        {
            Renderer[] art = SceneAudit.AllComponents<Renderer>(_opened.Scene).Where(r => !r.transform.IsChildOf(Generated.transform)).ToArray();
            Assert.AreEqual(DesignerRenderers, art.Length, "Cambió el número de mallas del diseñador.");
            // Las tres zonas del lote de café, con sus charcos, rocas y terrones, se integran al suelo con materiales propios:
            // autorizado por el cliente el 2026-12-29, solo ahí.
            bool Zone(Renderer r) => r.name.StartsWith("Zona_") && r.transform.parent != null && r.transform.parent.name == "ENV-A02_Lote_Cafe";
            string[] foreign = art.Where(r => !Zone(r)).SelectMany(r => r.sharedMaterials.Where(m => m != null).Select(m => (r, path: AssetDatabase.GetAssetPath(m))))
                .Where(x => !x.path.StartsWith(DesignerFolder) || x.path.StartsWith(OwnFolder))
                .Select(x => $"{x.r.name}: {x.path}").Distinct().ToArray();
            CollectionAssert.IsEmpty(foreign, "Mallas del diseñador con materiales que no son suyos.");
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

        /// <summary>
        /// La finca es abierta, como el río de Monitoreo: no se hornea oclusión. Lo que el diseñador marcó como oclusor no
        /// esconde nada mientras no haya datos horneados; si algún día se hornea, la prueba común revisa los oclusores.
        /// </summary>
        [Test]
        public void SinOclusionHorneada_NadaSeEsconde() => Assert.IsFalse(SceneAudit.HasBakedOcclusion(ScenePath));
    }
}
