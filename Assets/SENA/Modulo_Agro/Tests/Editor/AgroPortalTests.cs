using System.IO;
using System.Linq;
using NUnit.Framework;
using Sena.Runtime;
using Sena.Tests.Editor;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Agro.Tests
{
    /// <summary>
    /// El módulo se abre desde el pasillo de la bienvenida: su portal tiene escena, vista y datos, y al terminar el módulo
    /// vuelve al pasillo.
    /// </summary>
    public sealed class AgroPortalTests
    {
        private const string RoutePath = "Assets/SENA/DATA/Comun/Recorrido.asset";
        private const string ScenePath = "Assets/SENA/Modulo_Agro/Escenas/Modulo2_Agro.unity";

        private static RouteDefinition Route => AssetDatabase.LoadAssetAtPath<RouteDefinition>(RoutePath);

        private static PortalDefinition Portal() => Route.portals.Single(p => p.code == "PRO");

        [Test]
        public void ElPortal_AbreLaEscenaDelModulo()
        {
            PortalDefinition portal = Portal();
            Assert.IsTrue(portal.IsAvailable, "El portal sigue como «Próximamente».");
            Assert.AreEqual(Path.GetFileNameWithoutExtension(ScenePath), portal.scene);
            Assert.AreEqual(1, AssetDatabase.FindAssets($"{portal.scene} t:Scene", new[] { "Assets/SENA" })
                .Select(AssetDatabase.GUIDToAssetPath).Count(p => Path.GetFileNameWithoutExtension(p) == portal.scene));
        }

        [Test]
        public void ElPortal_TieneVistaYDatosParaLaTarjeta()
        {
            PortalDefinition portal = Portal();
            Assert.AreEqual(2, portal.number);
            Assert.IsNotNull(portal.preview, "Sin vista el portal se ve de un solo color.");
            // La misma ventana para todos los portales: la vista tiene las medidas de la de Motores.
            Texture2D engines = Route.portals.Single(p => p.code == "MOT").preview;
            Assert.AreEqual(engines.width, portal.preview.width);
            Assert.AreEqual(engines.height, portal.preview.height);
            Assert.AreEqual("Auxiliar técnico", portal.role, "La tarjeta del pasillo muestra el cargo, igual que las demás.");
            // Las cinco tareas suman la misma meta que Monitoreo y Motores.
            Assert.AreEqual(8, portal.minutes);
        }

        [Test]
        public void ElPortal_EntraEnElRecorridoEnSuLugar()
        {
            CollectionAssert.AreEqual(new[] { "MON", "PRO", "MOT", "SIS" }, Route.portals.Where(p => p.IsAvailable).Select(p => p.code));
        }

        [Test]
        public void AlTerminar_VuelveAlPasillo()
        {
            using var opened = new OpenedScene(ScenePath);
            ModuleRunner runner = opened.Scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ModuleRunner>(true)).Single();
            Assert.AreEqual("Bienvenida", new SerializedObject(runner).FindProperty("homeScene").stringValue);
        }
    }
}
