using System.Collections.Generic;
using NUnit.Framework;
using Sena.Interaction;
using UnityEngine;

namespace Sena.Tests.Editor
{
    /// <summary>
    /// Sostener con el rayo lo que a mano se sostiene: el gatillo de la lanza, el bulto sobre el balde. Avisa al empezar,
    /// entrega los segundos de cada cuadro y avisa al soltar; y verter así entra por el mismo aviso que inclinarlo.
    /// </summary>
    public sealed class AssistedHoldTests
    {
        private readonly List<string> _log = new List<string>();

        private HoldTracker Tracker()
        {
            var tracker = new HoldTracker();
            tracker.Pressed += () => _log.Add("aprieta");
            tracker.Held += seconds => _log.Add($"sostiene {seconds:0.0}");
            tracker.Released += () => _log.Add("suelta");
            return tracker;
        }

        [SetUp]
        public void SetUp() => _log.Clear();

        [Test]
        public void Sostener_AvisaUnaVezAlEmpezar_YCadaCuadroLoSostenido()
        {
            HoldTracker tracker = Tracker();
            tracker.Work(0.5f, 1);
            tracker.EndFrame(1);
            tracker.Work(0.5f, 2);
            tracker.EndFrame(2);
            CollectionAssert.AreEqual(new[] { "aprieta", "sostiene 0.5", "sostiene 0.5" }, _log);
            Assert.IsTrue(tracker.IsHeld);
        }

        [Test]
        public void UnCuadroSinTrabajo_EsSoltar()
        {
            HoldTracker tracker = Tracker();
            tracker.Work(0.5f, 1);
            tracker.EndFrame(1);
            tracker.EndFrame(2);
            tracker.EndFrame(3);
            CollectionAssert.AreEqual(new[] { "aprieta", "sostiene 0.5", "suelta" }, _log, "Suelta una sola vez.");
            Assert.IsFalse(tracker.IsHeld);
        }

        [Test]
        public void VolverASostener_EsApretarDeNuevo()
        {
            HoldTracker tracker = Tracker();
            tracker.Work(0.5f, 1);
            tracker.EndFrame(2);
            tracker.Work(0.5f, 3);
            CollectionAssert.AreEqual(new[] { "aprieta", "sostiene 0.5", "suelta", "aprieta", "sostiene 0.5" }, _log);
        }

        [Test]
        public void Soltar_SinHaberApretado_NoAvisa()
        {
            HoldTracker tracker = Tracker();
            tracker.Release();
            tracker.EndFrame(1);
            CollectionAssert.IsEmpty(_log);
        }

        [Test]
        public void VerterSinInclinar_AvisaAlEmpezarYLoVertido_ComoInclinarlo()
        {
            var spout = new GameObject("Bulto").AddComponent<PourSpout>();
            var bucket = new GameObject("Balde").AddComponent<PourTarget>();
            spout.Began += (_, target) => _log.Add("empieza en " + target.name);
            spout.Pouring += (_, target, seconds) => _log.Add($"vierte {seconds:0.0}");
            spout.Ended += _ => _log.Add("termina");

            spout.Assist(bucket, 0.5f);
            spout.Assist(bucket, 0.5f);
            Assert.IsTrue(spout.IsPouring);
            spout.Stop();
            CollectionAssert.AreEqual(new[] { "empieza en Balde", "vierte 0.5", "vierte 0.5", "termina" }, _log);
            Object.DestroyImmediate(spout.gameObject);
            Object.DestroyImmediate(bucket.gameObject);
        }

        [Test]
        public void VerterSinInclinar_EnUnDestinoCerrado_NoVierte()
        {
            var spout = new GameObject("Balde").AddComponent<PourSpout>();
            var trough = new GameObject("Comedero").AddComponent<PourTarget>();
            trough.IsOpen = false;
            spout.Began += (_, _) => _log.Add("empieza");
            spout.Pouring += (_, _, _) => _log.Add("vierte");

            spout.Assist(trough, 0.5f);
            Assert.IsFalse(spout.IsPouring);
            CollectionAssert.IsEmpty(_log);
            Object.DestroyImmediate(spout.gameObject);
            Object.DestroyImmediate(trough.gameObject);
        }
    }
}
