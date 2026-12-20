using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Kind = Sena.Core.CaptureEventKind;

namespace Sena.Core.Tests
{
    public sealed class TimedCaptureSessionTests
    {
        private const double Delta = 1e-6;
        private readonly List<CaptureEvent> _events = new List<CaptureEvent>();

        [SetUp]
        public void SetUp() => _events.Clear();

        private TimedCaptureSession Session(params PlannedInterference[] plan)
        {
            var session = new TimedCaptureSession(new TimedCaptureSettings { durationSeconds = 10, requiredValid = 2 }, plan);
            session.Raised += _events.Add;
            return session;
        }

        private static PlannedInterference Soot(double onset = 3, double visible = 2) =>
            new PlannedInterference("M04.T4.HOLLIN", onset, visible);

        private Kind[] Kinds() => _events.Select(e => e.Kind).ToArray();
        private CaptureEvent Last(Kind kind) => _events.Last(e => e.Kind == kind);

        // --- Captura válida y límites de tiempo ---

        [Test]
        public void CapturaSinInterferencia_ValeAlCumplirLaDuracion()
        {
            TimedCaptureSession session = Session();
            Assert.IsTrue(session.Press());
            session.Tick(9.99);
            CollectionAssert.DoesNotContain(Kinds(), Kind.Validated);
            session.Tick(0.01);
            Assert.AreEqual(1, session.ValidCount);
            Assert.AreEqual(CaptureState.Ready, session.State);
            Assert.AreEqual(10.0, Last(Kind.Validated).AtSeconds, Delta);
        }

        [TestCase(100, 0.1)]
        [TestCase(720, 1f / 72f)]
        public void AcumularFotogramas_ValidaJustoEnElUltimo(int frames, double frame)
        {
            TimedCaptureSession session = Session();
            session.Press();
            for (int i = 0; i < frames - 1; i++) session.Tick(frame);
            Assert.AreEqual(0, session.ValidCount, "Validó antes de cumplir la duración.");
            session.Tick(frame);
            Assert.AreEqual(1, session.ValidCount, "No validó al cumplir la duración por errores de redondeo.");
        }

        [Test]
        public void DosCapturasValidas_CompletanUnaSolaVez_YDespuesNoHayMasEventos()
        {
            TimedCaptureSession session = Session();
            session.Press();
            session.Tick(10);
            session.Press();
            session.Tick(10);
            CollectionAssert.AreEqual(new[] { Kind.Started, Kind.Validated, Kind.Started, Kind.Validated, Kind.Completed }, Kinds());
            Assert.AreEqual(CaptureState.Completed, session.State);

            int count = _events.Count;
            Assert.IsFalse(session.Press());
            session.Release();
            session.Tick(10);
            session.Pause();
            Assert.IsFalse(session.IsPaused, "Una sesión completada no se pausa.");
            session.Resume(false);
            Assert.AreEqual(count, _events.Count);
        }

        [Test]
        public void SoltarAntesDeTiempo_NoCompleta_YLaSiguienteEmpiezaDeCero()
        {
            TimedCaptureSession session = Session();
            session.Press();
            session.Tick(6);
            session.Release();
            Assert.AreEqual(InterruptReason.Released, Last(Kind.Interrupted).Reason);
            Assert.AreEqual(0.0, session.Progress);

            session.Press();
            Assert.AreEqual(2, Last(Kind.Started).Attempt);
            session.Tick(6);
            Assert.AreEqual(0, session.ValidCount);
            session.Tick(4);
            Assert.AreEqual(1, session.ValidCount);
        }

        // --- Interferencias ---

        [Test]
        public void Interferencia_SoltarYEsperar_PermiteRepetir()
        {
            TimedCaptureSession session = Session(Soot(onset: 3, visible: 2));
            session.Press();
            session.Tick(3);
            CaptureEvent shown = Last(Kind.InterferenceShown);
            Assert.AreEqual("M04.T4.HOLLIN", shown.InterferenceId);
            Assert.AreEqual(3.0, shown.AtSeconds, Delta);
            Assert.AreEqual(CaptureState.Interfered, session.State);

            session.Tick(0.5);
            session.Release();
            Assert.AreEqual(0.5, Last(Kind.InterferenceReleased).ReactionSeconds, Delta);
            Assert.AreEqual(InterruptReason.Released, Last(Kind.InterferenceReleased).Reason);
            Assert.AreEqual(CaptureState.WaitingClear, session.State);
            Assert.IsFalse(session.Press(), "Debe esperar a que desaparezca el ícono.");

            session.Tick(1.4);
            Assert.AreEqual(CaptureState.WaitingClear, session.State);
            session.Tick(0.1);
            Assert.AreEqual(CaptureState.Ready, session.State);
            Assert.AreEqual(5.0, Last(Kind.InterferenceCleared).AtSeconds, Delta);

            session.Press();
            session.Tick(10);
            Assert.AreEqual(1, session.ValidCount);
            Assert.AreEqual(0, session.PendingInterferences);
        }

        [Test]
        public void CapturaQueTerminaEnRojo_SeInvalida_YNuncaCuentaComoValida()
        {
            TimedCaptureSession session = Session(Soot(onset: 3, visible: 2));
            session.Press();
            session.Tick(10);
            Assert.AreEqual(0, session.ValidCount);
            Assert.AreEqual(10.0, Last(Kind.Invalidated).AtSeconds, Delta);
            CollectionAssert.DoesNotContain(Kinds(), Kind.Validated);
            CollectionAssert.DoesNotContain(Kinds(), Kind.InterferenceReleased);
            Assert.AreEqual(CaptureState.Ready, session.State);
        }

        [Test]
        public void UnPasoGrande_ConservaElOrdenYElMomentoDeCadaEvento()
        {
            TimedCaptureSession session = Session(Soot(onset: 3, visible: 2));
            session.Press();
            session.Tick(30);
            CollectionAssert.AreEqual(
                new[] { Kind.Started, Kind.InterferenceShown, Kind.Invalidated, Kind.InterferenceCleared }, Kinds());
            CollectionAssert.AreEqual(new[] { 0.0, 3.0, 10.0, 10.0 }, _events.Select(e => e.AtSeconds).ToArray());
        }

        [Test]
        public void InterferenciaQueNoAlcanzoAparecer_PasaAlSiguienteIntento()
        {
            TimedCaptureSession session = Session(Soot(onset: 5));
            session.Press();
            session.Tick(2);
            session.Release();
            Assert.AreEqual(1, session.PendingInterferences);

            session.Press();
            session.Tick(5);
            Assert.AreEqual(2, Last(Kind.InterferenceShown).Attempt);
            Assert.AreEqual(0, session.PendingInterferences);
        }

        [Test]
        public void EjecucionPerfecta_MuestraCadaInterferenciaPlanificadaUnaVez()
        {
            TimedCaptureSession session = Session(
                new PlannedInterference("A", 2, 1), new PlannedInterference("B", 9.5, 1));
            for (int step = 0; step < 50 && session.State != CaptureState.Completed; step++)
            {
                session.Press();
                for (int i = 0; i < 100 && session.State == CaptureState.Capturing; i++) session.Tick(0.1);
                if (session.State == CaptureState.Interfered) session.Release();
                while (session.State == CaptureState.WaitingClear) session.Tick(0.1);
            }

            Assert.AreEqual(CaptureState.Completed, session.State);
            CollectionAssert.AreEqual(new[] { "A", "B" },
                _events.Where(e => e.Kind == Kind.InterferenceShown).Select(e => e.InterferenceId).ToArray());
            CollectionAssert.DoesNotContain(Kinds(), Kind.Invalidated);
        }

        [Test]
        public void InterferenciaDeLaSegundaCaptura_NoSaleAlRepetirLaPrimera()
        {
            TimedCaptureSession session = Session(
                new PlannedInterference("A", 2, 1), new PlannedInterference("B", 3, 1, validBefore: 1));
            session.Press();
            session.Tick(2);
            session.Release();
            session.Tick(1);

            session.Press();
            session.Tick(10);
            Assert.AreEqual(1, session.ValidCount, "La repetición de la primera captura queda limpia.");

            session.Press();
            session.Tick(3);
            Assert.AreEqual("B", Last(Kind.InterferenceShown).InterferenceId);
            Assert.AreEqual(0, session.PendingInterferences);
        }

        [Test]
        public void InterferenciaAlInicio_ApareceEnElPrimerInstante()
        {
            TimedCaptureSession session = Session(Soot(onset: 0));
            session.Tick(4);
            session.Press();
            session.Tick(0.01);
            Assert.AreEqual(4.0, Last(Kind.InterferenceShown).AtSeconds, Delta);
        }

        // --- Pausa ---

        [Test]
        public void Pausa_CongelaLaCaptura_YAlReanudarConElGatilloContinua()
        {
            TimedCaptureSession session = Session();
            session.Press();
            session.Tick(4);
            session.Pause();
            session.Tick(50);
            Assert.AreEqual(4.0, session.Progress, Delta);
            Assert.AreEqual(4.0, session.ActiveSeconds, Delta);

            session.Resume(triggerHeld: true);
            session.Tick(6);
            Assert.AreEqual(1, session.ValidCount);
            Assert.AreEqual(10.0, Last(Kind.Validated).AtSeconds, Delta);
        }

        [Test]
        public void ReanudarSinElGatillo_ConservaElProgreso_YContinuaAlPresionar()
        {
            TimedCaptureSession session = Session();
            session.Press();
            session.Tick(4);
            session.Pause();
            session.Resume(triggerHeld: false);
            Assert.AreEqual(CaptureState.Ready, session.State);
            Assert.AreEqual(4.0, session.Progress, Delta);

            session.Press();
            Assert.AreEqual(1, Last(Kind.Continued).Attempt);
            session.Tick(6);
            Assert.AreEqual(1, session.ValidCount);
            Assert.AreEqual(1, _events.Count(e => e.Kind == Kind.Started));
        }

        [Test]
        public void PausaDuranteInterferencia_NoCuentaEnLaReaccionNiEnLaEspera()
        {
            TimedCaptureSession session = Session(Soot(onset: 3, visible: 2));
            session.Press();
            session.Tick(3.5);
            session.Pause();
            session.Tick(20);
            session.Resume(triggerHeld: true);
            session.Tick(0.5);
            session.Release();
            Assert.AreEqual(1.0, Last(Kind.InterferenceReleased).ReactionSeconds, Delta);

            session.Tick(0.9);
            Assert.AreEqual(CaptureState.WaitingClear, session.State);
            session.Tick(0.1);
            Assert.AreEqual(CaptureState.Ready, session.State);
        }

        [Test]
        public void ReanudarSinElGatilloDuranteInterferencia_CuentaComoSoltar()
        {
            TimedCaptureSession session = Session(Soot(onset: 3, visible: 2));
            session.Press();
            session.Tick(3.25);
            session.Pause();
            session.Resume(triggerHeld: false);
            Assert.AreEqual(0.25, Last(Kind.InterferenceReleased).ReactionSeconds, Delta);
            Assert.AreEqual(InterruptReason.Released, Last(Kind.InterferenceReleased).Reason);
            Assert.AreEqual(CaptureState.WaitingClear, session.State);
        }

        [Test]
        public void DuranteLaPausa_NoSeAceptanAcciones()
        {
            TimedCaptureSession session = Session();
            session.Pause();
            Assert.IsFalse(session.CanStart);
            Assert.IsFalse(session.Press());
            session.Release();
            session.Pause();
            Assert.IsEmpty(_events);
            session.Resume(false);
            session.Resume(false);
            Assert.IsTrue(session.Press());
        }

        // --- Condiciones de inicio, interrupción y duplicados ---

        [Test]
        public void SinCondicionDeInicio_NoArranca()
        {
            TimedCaptureSession session = Session();
            session.SetArmed(false);
            Assert.IsFalse(session.CanStart);
            Assert.IsFalse(session.Press());
            session.SetArmed(true);
            Assert.IsTrue(session.Press());
        }

        [Test]
        public void PerderLaCondicionDuranteLaCaptura_LaInterrumpe()
        {
            TimedCaptureSession session = Session();
            session.Press();
            session.Tick(4);
            session.SetArmed(false);
            Assert.AreEqual(InterruptReason.Disarmed, Last(Kind.Interrupted).Reason);
            Assert.AreEqual(0.0, session.Progress);
        }

        [Test]
        public void PerderLaCondicionConProgresoEnPausa_LoDescarta()
        {
            TimedCaptureSession session = Session();
            session.Press();
            session.Tick(4);
            session.Pause();
            session.Resume(false);
            session.SetArmed(false);
            Assert.AreEqual(InterruptReason.Disarmed, Last(Kind.Interrupted).Reason);
            Assert.AreEqual(0.0, session.Progress);
        }

        [Test]
        public void PerderLaCondicionDuranteLaPausa_InterrumpeAlReanudar()
        {
            TimedCaptureSession session = Session();
            session.Press();
            session.Tick(4);
            session.Pause();
            session.SetArmed(false);
            CollectionAssert.DoesNotContain(Kinds(), Kind.Interrupted, "En pausa no se emiten eventos.");
            session.Resume(triggerHeld: true);
            Assert.AreEqual(InterruptReason.Disarmed, Last(Kind.Interrupted).Reason);
            session.Tick(6);
            Assert.AreEqual(0, session.ValidCount);
        }

        [Test]
        public void PerderLaCondicionDuranteInterferencia_SaleDeLaInterferencia_YSeDistingueDeSoltar()
        {
            TimedCaptureSession session = Session(Soot(onset: 3, visible: 2));
            session.Press();
            session.Tick(3.5);
            session.SetArmed(false);
            CaptureEvent released = Last(Kind.InterferenceReleased);
            Assert.AreEqual(InterruptReason.Disarmed, released.Reason, "La evaluación debe distinguir soltar a tiempo de perder la condición.");
            Assert.AreEqual(0.5, released.ReactionSeconds, Delta);
            Assert.AreEqual(CaptureState.WaitingClear, session.State);
        }

        [Test]
        public void AccionesRepetidas_NoDuplicanEventos()
        {
            TimedCaptureSession session = Session();
            session.Release();
            Assert.IsTrue(session.Press());
            Assert.IsFalse(session.Press());
            session.Tick(1);
            session.Release();
            session.Release();
            session.SetArmed(true);
            CollectionAssert.AreEqual(new[] { Kind.Started, Kind.Interrupted }, Kinds());
        }

        [Test]
        public void Reiniciar_DejaLaSesionComoNueva()
        {
            TimedCaptureSession session = Session(Soot(onset: 3, visible: 2));
            void Play()
            {
                session.Press();
                session.Tick(3.5);
                session.Release();
                session.Tick(2);
                session.Press();
                session.Tick(10);
                session.Pause();
            }

            Play();
            List<CaptureEvent> first = _events.ToList();
            session.Reset();
            Assert.AreEqual(0, session.ValidCount);
            Assert.AreEqual(1, session.PendingInterferences);
            Assert.AreEqual(0.0, session.ActiveSeconds);
            Assert.IsFalse(session.IsPaused);
            Assert.IsTrue(session.CanStart);

            _events.Clear();
            Play();
            CollectionAssert.AreEqual(first, _events);
        }

        [Test]
        public void Reiniciar_ConservaLaCondicionDeInicio_QueEsExterna()
        {
            TimedCaptureSession session = Session();
            session.SetArmed(false);
            session.Reset();
            Assert.IsFalse(session.IsArmed);
            Assert.IsFalse(session.Press(), "Sin la condición de inicio, una sesión reiniciada no debe arrancar.");
        }

        [Test]
        public void ReiniciarAntesDeMostrarLaInterferencia_NoDuplicaElPlan()
        {
            TimedCaptureSession session = Session(Soot(onset: 3, visible: 2));
            session.Press();
            session.Tick(1);
            session.Reset();
            Assert.AreEqual(1, session.PendingInterferences);
        }

        // --- Configuración ---

        private static IEnumerable<TestCaseData> InvalidSetups()
        {
            var ok = new PlannedInterference[0];
            yield return new TestCaseData(new TimedCaptureSettings { durationSeconds = 0 }, ok).SetName("DuracionCero");
            yield return new TestCaseData(new TimedCaptureSettings { durationSeconds = double.NaN }, ok).SetName("DuracionNoNumerica");
            yield return new TestCaseData(new TimedCaptureSettings { requiredValid = 0 }, ok).SetName("SinCapturasRequeridas");
            yield return new TestCaseData(new TimedCaptureSettings(), new[] { new PlannedInterference(" ", 1, 1) })
                .SetName("InterferenciaSinIdentificador");
            yield return new TestCaseData(new TimedCaptureSettings(), new[] { new PlannedInterference("A", -1, 1) })
                .SetName("InterferenciaAntesDelInicio");
            yield return new TestCaseData(new TimedCaptureSettings(), new[] { new PlannedInterference("A", 10, 1) })
                .SetName("InterferenciaQueNuncaAparece");
            yield return new TestCaseData(new TimedCaptureSettings(), new[] { new PlannedInterference("A", 1, 0) })
                .SetName("InterferenciaSinDuracionVisible");
            yield return new TestCaseData(new TimedCaptureSettings(), new[] { new PlannedInterference("A", 1, 1, 2) })
                .SetName("InterferenciaDespuesDeLaUltimaCaptura");
        }

        [TestCaseSource(nameof(InvalidSetups))]
        public void ConfiguracionInvalida_SeReportaConMotivo(TimedCaptureSettings settings, PlannedInterference[] plan)
        {
            IReadOnlyList<string> problems = TimedCaptureSession.Problems(settings, plan);
            Assert.IsNotEmpty(problems);
            var error = Assert.Throws<ArgumentException>(() => new TimedCaptureSession(settings, plan));
            StringAssert.Contains(problems[0], error.Message);
        }

        [Test]
        public void ValoresPorDefecto_SonLosDelGuion()
        {
            var settings = new TimedCaptureSettings();
            Assert.AreEqual(10.0, settings.durationSeconds);
            Assert.AreEqual(2, settings.requiredValid);
            Assert.IsEmpty(TimedCaptureSession.Problems(settings, null));
        }

        [TestCase(-0.1)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void TiempoNegativoONoNumerico_Falla(double delta)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Session().Tick(delta));
        }
    }
}
