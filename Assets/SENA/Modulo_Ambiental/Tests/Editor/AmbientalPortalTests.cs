using System.IO;
using System.Linq;
using NUnit.Framework;
using Sena.Runtime;
using Sena.Tests.Editor;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Ambiental.Tests
{
    /// <summary>
    /// El módulo se abre desde el pasillo de la bienvenida: su portal tiene escena, vista y datos,
    /// y al terminar el módulo vuelve al pasillo.
    /// </summary>
    public sealed class AmbientalPortalTests
    {
        private const string RoutePath = "Assets/SENA/DATA/Comun/Recorrido.asset";
        private const string ScenePath = "Assets/SENA/Modulo_Ambiental/Escenas/Modulo1_Ambiental.unity";

        private static PortalDefinition Portal() =>
            AssetDatabase.LoadAssetAtPath<RouteDefinition>(RoutePath).portals.Single(p => p.code == "MON");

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
            Assert.AreEqual(1, portal.number);
            Assert.IsNotNull(portal.preview, "Sin vista el portal se ve de un solo color.");
            // La misma ventana para todos los portales: la vista tiene las medidas de la de Motores.
            Texture2D engines = AssetDatabase.LoadAssetAtPath<RouteDefinition>(RoutePath).portals.Single(p => p.code == "MOT").preview;
            Assert.AreEqual(engines.width, portal.preview.width);
            Assert.AreEqual(engines.height, portal.preview.height);
            Assert.IsFalse(string.IsNullOrEmpty(portal.role), "La tarjeta del pasillo muestra el cargo.");
            Assert.AreEqual(8, portal.minutes);
        }

        [Test]
        public void ElPortal_EsElPrimeroDelRecorrido()
        {
            RouteDefinition route = AssetDatabase.LoadAssetAtPath<RouteDefinition>(RoutePath);
            Assert.AreEqual("MON", route.portals.First(p => p.IsAvailable).code);
            CollectionAssert.AreEqual(new[] { "MON", "PRO", "MOT", "SIS" }, route.portals.Where(p => p.IsAvailable).Select(p => p.code));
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
