using NUnit.Framework;

namespace Sena.Core.Tests
{
    /// <summary>El reloj de una tarea: quién lo detiene, cuándo vuelve y que nada lo deje detenido para siempre.</summary>
    public sealed class TaskClockTests
    {
        private const float SupplyLimit = 60f;
        private TaskClock _clock;
        private int _expired;

        [SetUp]
        public void SetUp()
        {
            _expired = 0;
            _clock = new TaskClock();
            _clock.SupplyExpired += () => _expired++;
            _clock.Begin(100f, SupplyLimit);
        }

        [Test]
        public void SinPausas_CuentaElTiempoYLaInactividad()
        {
            _clock.Advance(110f);
            _clock.ResetIdle();
            _clock.Advance(112f);
            Assert.AreEqual(12f, _clock.Elapsed, 1e-3f);
            Assert.AreEqual(2f, _clock.Idle, 1e-3f);
        }

        [TestCase(ClockStop.Menu)]
        [TestCase(ClockStop.Headset)]
        [TestCase(ClockStop.Supply)]
        public void Detenido_NoAvanza_YAlVolverSigueDondeIba(ClockStop reason)
        {
            Assert.IsTrue(_clock.Stop(reason, 105f));
            _clock.Advance(130f);
            Assert.AreEqual(5f, _clock.Elapsed, 1e-3f);
            Assert.AreEqual(5f, _clock.Idle, 1e-3f, "La pista tampoco debe acercarse en pausa.");
            Assert.IsTrue(_clock.Continue(reason, 140f));
            _clock.Advance(143f);
            Assert.AreEqual(8f, _clock.Elapsed, 1e-3f);
        }

        [Test]
        public void ConDosMotivos_SoloVuelveCuandoTerminanLosDos()
        {
            _clock.Stop(ClockStop.Supply, 101f);
            _clock.Stop(ClockStop.Menu, 102f);
            _clock.Continue(ClockStop.Supply, 103f);
            _clock.Advance(110f);
            Assert.AreEqual(1f, _clock.Elapsed, 1e-3f);
            _clock.Continue(ClockStop.Menu, 110f);
            _clock.Advance(111f);
            Assert.AreEqual(2f, _clock.Elapsed, 1e-3f);
        }

        // Si la persona nunca toma la reposición, la tarea igual tiene que poder terminar.
        [Test]
        public void ReposicionSinTomar_ElRelojVuelveSoloAlLlegarAlLimite()
        {
            _clock.Stop(ClockStop.Supply, 110f);
            _clock.Advance(169f);
            Assert.AreEqual(0, _expired);
            _clock.Advance(175f);
            Assert.AreEqual(1, _expired);
            Assert.AreEqual(ClockStop.None, _clock.Stops);
            Assert.AreEqual(15f, _clock.Elapsed, 1e-3f, "Lo que pasa del límite ya cuenta.");
            Assert.IsFalse(_clock.Continue(ClockStop.Supply, 175f), "Ya había vuelto: no hay nada que reanudar.");
        }

        [Test]
        public void VariasReposiciones_CompartenUnSoloLimite()
        {
            for (int i = 0; i < 100; i++)
            {
                _clock.Stop(ClockStop.Supply, 100f + i * 10f);
                _clock.Continue(ClockStop.Supply, 109f + i * 10f);
            }
            _clock.Advance(1100f);
            Assert.AreEqual(1000f - SupplyLimit, _clock.Elapsed, 0.05f);
            Assert.IsFalse(_clock.Stop(ClockStop.Supply, 1100f), "Agotado el límite, la tarea ya no puede detener el reloj.");
        }

        // Abrir el menú o quitarse el visor no debe gastar el tiempo de la reposición.
        [TestCase(ClockStop.Menu)]
        [TestCase(ClockStop.Headset)]
        public void PausarDuranteLaReposicion_NoGastaSuLimite(ClockStop reason)
        {
            _clock.Stop(ClockStop.Supply, 100f);
            _clock.Stop(reason, 110f);
            _clock.Continue(reason, 500f);
            Assert.AreEqual(SupplyLimit - 10f, _clock.SupplyLeft, 1e-3f);
            Assert.AreEqual(ClockStop.Supply, _clock.Stops);
            Assert.AreEqual(0, _expired);
        }

        [Test]
        public void RepetirUnMotivo_NoLoAcumula()
        {
            Assert.IsTrue(_clock.Stop(ClockStop.Headset, 101f));
            Assert.IsFalse(_clock.Stop(ClockStop.Headset, 102f));
            Assert.IsTrue(_clock.Continue(ClockStop.Headset, 103f));
            Assert.IsFalse(_clock.Continue(ClockStop.Headset, 104f));
            Assert.AreEqual(ClockStop.None, _clock.Stops);
        }

        [Test]
        public void AlTerminar_NadaLoMueve_YLaSiguienteTareaEmpiezaLibre()
        {
            _clock.Stop(ClockStop.Supply, 103f);
            _clock.Stop(ClockStop.Menu, 104f);
            _clock.End(105f);
            Assert.IsFalse(_clock.IsRunning);
            Assert.IsFalse(_clock.Stop(ClockStop.Supply, 106f), "Una tarea cerrada no puede detener el reloj.");
            _clock.Advance(120f);
            Assert.AreEqual(3f, _clock.Elapsed, 1e-3f);

            _clock.Begin(200f, SupplyLimit);
            _clock.Advance(207f);
            Assert.AreEqual(7f, _clock.Elapsed, 1e-3f, "Una pausa de la tarea anterior no puede detener la siguiente.");
            Assert.AreEqual(SupplyLimit, _clock.SupplyLeft, 1e-3f);
        }

        [Test]
        public void SinElVisorPuestoAlEmpezar_EsperaAQueVuelva()
        {
            _clock.End(100f);
            _clock.Stop(ClockStop.Headset, 100f);
            _clock.Begin(110f, SupplyLimit);
            _clock.Advance(150f);
            Assert.AreEqual(0f, _clock.Elapsed, 1e-3f);
            _clock.Continue(ClockStop.Headset, 160f);
            _clock.Advance(161f);
            Assert.AreEqual(1f, _clock.Elapsed, 1e-3f);
        }
    }
}
