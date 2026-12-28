using System.Linq;
using NUnit.Framework;
using Sena.Runtime;
using Sena.Tests.Editor;
using SenaAmbiental;
using UnityEngine;

namespace Sena.Modulo.Ambiental.Tests
{
    /// <summary>
    /// El camión de la vía avanza hacia donde mira su cabina, entra y sale lejos de la persona y vuelve tras una pausa.
    /// En el visor iba en reversa y desaparecía a mitad de la vía, cerca de la persona.
    /// </summary>
    public sealed class TruckRouteTests
    {
        private static readonly Vector3 Origin = new Vector3(75f, 0f, -11.75f);

        [Test]
        public void Avanza_HaciaLaCabina()
        {
            var route = new TruckRoute();
            Assert.IsTrue(route.TryPosition(Origin, 1f, out Vector3 early));
            Assert.IsTrue(route.TryPosition(Origin, 5f, out Vector3 later));
            Assert.Greater(Vector3.Dot(later - early, route.direction), 0f, "Debe avanzar en la dirección de la cabina.");
            Assert.AreEqual(route.speed * 4f, (later - early).magnitude, 0.01f, "Debe ir a su velocidad.");
        }

        [Test]
        public void SaleDeVista_AlTerminarYVuelveTrasLaPausa()
        {
            var route = new TruckRoute();
            float duration = route.length / route.speed;
            Assert.IsTrue(route.TryPosition(Origin, 0f, out Vector3 start));
            Assert.AreEqual(route.Start(Origin), start);
            Assert.IsFalse(route.TryPosition(Origin, duration + 0.5f, out _), "Al terminar la vía no se ve.");
            Assert.Greater(route.period, duration, "Debe haber pausa entre una pasada y otra.");
            Assert.IsTrue(route.TryPosition(Origin, route.period + 0.1f, out Vector3 again), "Vuelve a pasar.");
            Assert.Less((again - route.Start(Origin)).magnitude, 2f, "Vuelve a entrar por el mismo extremo.");
        }

        [Test]
        public void EnLaEscena_EntraYSaleLejosDeLosPuestos()
        {
            using var opened = new OpenedScene(AmbientalTaskTests.ScenePath);
            AmbAmbiente scenery = SceneAudit.AllComponents<AmbAmbiente>(opened.Scene).Single();
            Transform truck = SceneAudit.AllObjects(opened.Scene).Single(g => g.name == "Camion_Via").transform;
            Vector3[] spots = SceneAudit.AllComponents<TaskController>(opened.Scene).Where(t => t.PlayerSpot != null)
                .Select(t => t.PlayerSpot.position).ToArray();
            CollectionAssert.IsNotEmpty(spots);
            foreach (Vector3 end in new[] { scenery.truckRoute.Start(truck.position), scenery.truckRoute.End(truck.position) })
            {
                float nearest = spots.Min(spot => Vector3.Distance(Flat(spot), Flat(end)));
                Assert.GreaterOrEqual(nearest, MinDistance, $"El camión aparece o desaparece a {nearest:F0} m de un puesto ({end}).");
            }
            Assert.Greater(Vector3.Dot(scenery.truckRoute.direction.normalized, Vector3.right), 0.99f,
                "La cabina del camión del diseñador mira hacia +X: debe avanzar hacia allá.");
        }

        private const float MinDistance = 100f;

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
