using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sena.Core;

namespace Sena.Modulo.Ambiental.Tests
{
    /// <summary>
    /// La medición de ruido sin Unity: el sorteo de interferencias, las dos capturas de 10 s, la pausa ante una
    /// interferencia y el guardado, que nunca dice si la captura fue válida.
    /// </summary>
    public sealed class NoiseSurveyTests
    {
        private const double Step = 0.05;
        private const double Delta = 1e-6;

        private readonly List<NoiseEvent> _events = new List<NoiseEvent>();

        private static NoiseSettings Settings() => new NoiseSettings();

        /// <summary>Una interferencia por captura, en un momento conocido.</summary>
        private NoiseSurvey Survey(double onset = 3.0, double visible = 4.0, string first = "avion", string second = "perro")
        {
            _events.Clear();
            var plan = new[] { new PlannedInterference(first, onset, visible), new PlannedInterference(second, onset, visible) };
            var survey = new NoiseSurvey(Settings(), plan);
            survey.Raised += _events.Add;
            return survey;
        }

        private static void Run(NoiseSurvey survey, double seconds)
        {
            for (double t = 0; t < seconds - Delta; t += Step) survey.Tick(Step);
        }

        private NoiseEvent Last(NoiseEventKind kind) => _events.Last(e => e.Kind == kind);

        /// <summary>Mide una captura limpia y la guarda: pausa ante la interferencia, espera y repite.</summary>
        private static void CleanCapture(NoiseSurvey survey)
        {
            Assert.IsTrue(survey.Start());
            Run(survey, 3.5);
            survey.Stop();
            survey.Start();
            Run(survey, 4.0 + 10.0);
            Assert.AreEqual(NoiseResult.Clean, survey.Pending);
        }

        // ---------- Sorteo ----------

        [Test]
        public void UnaConfiguracionImposible_SeAjustaAlValidar()
        {
            NoiseSettings settings = Settings();
            settings.captures = 5;
            settings.captureSeconds = 4f;
            settings.onsetRange = new UnityEngine.Vector2(3.8f, 9f);
            settings.interferences.perRun = 1;
            settings.Validate();
            Assert.AreEqual(settings.interferences.variants.Length, settings.captures, "Cada captura trae una interferencia distinta.");
            Assert.AreEqual(settings.captures, settings.interferences.perRun);
            Assert.Less(settings.onsetRange.y, settings.captureSeconds, "La interferencia debe salir antes de que termine la captura.");
            Assert.LessOrEqual(settings.onsetRange.x, settings.onsetRange.y);
            Assert.DoesNotThrow(() => new NoiseSurvey(settings, NoiseSurvey.Plan(settings, 1, System.Array.Empty<string>())));
        }

        [Test]
        public void LosValoresDeFabrica_SonValidos()
        {
            NoiseSettings settings = Settings();
            CollectionAssert.IsEmpty(settings.interferences.Problems());
            CollectionAssert.AreEquivalent(new[] { "avion", "perro", "rafaga" }, settings.interferences.variants);
            Assert.AreEqual(2, settings.interferences.perRun);
            Assert.IsTrue(settings.interferences.required);
            Assert.AreEqual(2, settings.captures);
            Assert.AreEqual(10f, settings.captureSeconds);
            Assert.Less(settings.onsetRange.y, settings.captureSeconds, "La interferencia debe salir antes de que termine la captura.");
        }

        [Test]
        public void DoscientosSorteos_SiempreDosInterferenciasDistintasYOtraCombinacion()
        {
            NoiseSettings settings = Settings();
            IReadOnlyList<string> previous = new[] { "avion", "perro" };
            for (int seed = 0; seed < 200; seed++)
            {
                PlannedInterference[] plan = NoiseSurvey.Plan(settings, seed, previous).ToArray();
                string[] ids = plan.Select(p => p.Id).ToArray();
                Assert.AreEqual(2, plan.Length, $"semilla {seed}");
                Assert.AreEqual(2, ids.Distinct().Count(), $"semilla {seed}: {string.Join(",", ids)}");
                CollectionAssert.IsSubsetOf(ids, settings.interferences.variants, $"semilla {seed}");
                CollectionAssert.AreNotEqual(previous, ids, $"semilla {seed}: repitió la partida anterior");
                foreach (PlannedInterference item in plan)
                {
                    Assert.That(item.OnsetSeconds, Is.InRange((double)settings.onsetRange.x, (double)settings.onsetRange.y), $"semilla {seed}");
                    Assert.AreEqual(settings.visibleSeconds, item.VisibleSeconds, Delta);
                    Assert.AreEqual(0, item.ValidBefore, "Cada captura trae la suya en su primer intento.");
                }
                previous = ids;
            }
        }

        [Test]
        public void LaMismaSemilla_DaElMismoPlan()
        {
            NoiseSettings settings = Settings();
            string Describe(int seed) => string.Join(" ", NoiseSurvey.Plan(settings, seed, null).Select(p => $"{p.Id}@{p.OnsetSeconds:0.###}"));
            Assert.AreEqual(Describe(42), Describe(42));
        }

        // ---------- Captura ----------

        [Test]
        public void GuardarAntesDeLos10Segundos_NoGuarda()
        {
            NoiseSurvey survey = Survey(onset: 8.0);
            Assert.AreEqual(SaveOutcome.NotMeasured, survey.Save(), "Sin medir no hay qué guardar.");
            survey.Start();
            Run(survey, 5.0);
            Assert.AreEqual(SaveOutcome.NotMeasured, survey.Save());
            Assert.AreEqual(0, survey.Saved);
            Assert.AreEqual(NoisePhase.Measuring, survey.Phase, "Pulsar ✓ antes de tiempo no detiene la captura.");
            Assert.AreEqual(5.0, survey.Seconds, 0.06);
        }

        [Test]
        public void PausarDuranteLaInterferencia_GuardaLaReaccionYLaRepeticionSaleLimpia()
        {
            NoiseSurvey survey = Survey(onset: 3.0, visible: 4.0);
            survey.Start();
            Run(survey, 3.5);
            Assert.AreEqual("avion", survey.ActiveInterference);
            Assert.AreEqual(NoisePhase.Measuring, survey.Phase, "La pantalla no dice que algo interfiere.");
            survey.Stop();
            NoiseEvent paused = Last(NoiseEventKind.InterferencePaused);
            Assert.AreEqual("avion", paused.InterferenceId);
            Assert.AreEqual(0, paused.Capture);
            Assert.AreEqual(0.5, paused.ReactionSeconds, 0.06);
            Assert.AreEqual(NoisePhase.Ready, survey.Phase);

            // Vuelve a empezar mientras el avión sigue pasando: la captura arranca cuando se despeja.
            Assert.IsTrue(survey.Start());
            Assert.IsTrue(survey.IsStarting);
            Run(survey, 3.6);
            Assert.AreEqual(NoisePhase.Measuring, survey.Phase);
            Assert.IsNull(survey.ActiveInterference);
            Run(survey, 10.0);
            Assert.AreEqual(NoisePhase.Measured, survey.Phase);
            Assert.AreEqual(NoiseResult.Clean, survey.Pending);
            Assert.AreEqual(10.0, survey.Seconds, Delta, "Al completar, el contador queda en 10 s.");
            Assert.AreEqual(SaveOutcome.Saved, survey.Save());
            Assert.AreEqual(1, survey.Saved);
            Assert.AreEqual(1, survey.ValidSaved);
            Assert.AreEqual(NoiseResult.Clean, Last(NoiseEventKind.Saved).Result);
        }

        [Test]
        public void SinPausar_LaCapturaQuedaConInterferenciaYSeGuardaIgual()
        {
            NoiseSurvey survey = Survey(onset: 3.0, visible: 4.0);
            survey.Start();
            Run(survey, 10.0);
            Assert.AreEqual(NoisePhase.Measured, survey.Phase, "Se ve igual que una captura limpia.");
            Assert.AreEqual(NoiseResult.Interfered, survey.Pending);
            Assert.AreEqual("avion", Last(NoiseEventKind.Measured).InterferenceId);
            Assert.AreEqual(SaveOutcome.Saved, survey.Save());
            Assert.AreEqual(1, survey.Saved, "Cuenta como guardada aunque no sea válida.");
            Assert.AreEqual(0, survey.ValidSaved);
            Assert.AreEqual(NoiseResult.Interfered, Last(NoiseEventKind.Saved).Result);
        }

        [Test]
        public void RepetirEnLugarDeGuardar_DescartaLaCapturaConInterferencia()
        {
            NoiseSurvey survey = Survey(onset: 3.0, visible: 9.0);
            survey.Start();
            Run(survey, 10.0);
            Assert.AreEqual(NoiseResult.Interfered, survey.Pending);
            Assert.IsTrue(survey.Start());
            Assert.AreEqual(NoiseResult.None, survey.Pending);
            Assert.IsTrue(survey.IsStarting, "Mientras la interferencia sigue, la nueva captura espera.");
            Run(survey, 2.1);
            Assert.AreEqual(NoisePhase.Measuring, survey.Phase);
            Run(survey, 10.0);
            Assert.AreEqual(NoiseResult.Clean, survey.Pending);
        }

        [Test]
        public void RepetirUnaCapturaLimpia_SaleOtraLimpia()
        {
            NoiseSurvey survey = Survey();
            CleanCapture(survey);
            Assert.IsTrue(survey.Start());
            Assert.AreEqual(NoisePhase.Measuring, survey.Phase);
            Run(survey, 10.0);
            Assert.AreEqual(NoiseResult.Clean, survey.Pending);
        }

        [Test]
        public void LaSegundaCaptura_TraeLaSegundaInterferencia()
        {
            NoiseSurvey survey = Survey(first: "rafaga", second: "perro");
            CleanCapture(survey);
            survey.Save();
            survey.Start();
            Run(survey, 3.5);
            Assert.AreEqual("perro", survey.ActiveInterference);
            Assert.AreEqual(1, Last(NoiseEventKind.InterferenceShown).Capture);
        }

        [Test]
        public void GuardarConLaInterferenciaAunVisible_LaSiguienteEsperaQueSeDespeje()
        {
            NoiseSurvey survey = Survey(onset: 5.0, visible: 8.0);
            survey.Start();
            Run(survey, 10.0);
            Assert.AreEqual(SaveOutcome.Saved, survey.Save());
            Assert.AreEqual("avion", survey.ActiveInterference, "Guardar no hace desaparecer el avión.");
            survey.Start();
            Assert.IsTrue(survey.IsStarting);
            Run(survey, 2.9);
            Assert.AreEqual(NoisePhase.Ready, survey.Phase);
            Run(survey, 0.2);
            Assert.AreEqual(NoisePhase.Measuring, survey.Phase);
            Assert.AreEqual("avion", Last(NoiseEventKind.InterferenceCleared).InterferenceId);
            Run(survey, 5.0);
            Assert.AreEqual("perro", survey.ActiveInterference, "La segunda captura trae la suya.");
        }

        [Test]
        public void DosCapturasGuardadas_TerminaLaMedicion()
        {
            NoiseSurvey survey = Survey();
            CleanCapture(survey);
            Assert.AreEqual(SaveOutcome.Saved, survey.Save());
            CleanCapture(survey);
            Assert.AreEqual(SaveOutcome.Finished, survey.Save());
            Assert.AreEqual(NoisePhase.Done, survey.Phase);
            Assert.AreEqual(2, survey.ValidSaved);
            Assert.AreEqual(1, _events.Count(e => e.Kind == NoiseEventKind.Finished));
            Assert.IsFalse(survey.Start(), "Terminada, ya no mide.");
            Assert.AreEqual(SaveOutcome.NotMeasured, survey.Save());
        }

        [Test]
        public void LaInterferencia_TerminaSolaAunqueLaCapturaSiga()
        {
            NoiseSurvey survey = Survey(onset: 3.0, visible: 2.0);
            survey.Start();
            Run(survey, 4.9);
            Assert.AreEqual("avion", survey.ActiveInterference);
            Run(survey, 0.2);
            Assert.IsNull(survey.ActiveInterference, "El avión ya pasó: el sonómetro vuelve a marcar solo la maquinaria.");
            Assert.AreEqual("avion", Last(NoiseEventKind.InterferenceCleared).InterferenceId);
            Assert.AreEqual(NoisePhase.Measuring, survey.Phase);
            Run(survey, 5.0);
            Assert.AreEqual(NoiseResult.Interfered, survey.Pending, "Aunque ya pasó, la captura la tuvo.");
        }

        [Test]
        public void PausarCuandoYaPaso_NoEsUnaReaccionATiempo()
        {
            NoiseSurvey survey = Survey(onset: 3.0, visible: 2.0);
            survey.Start();
            Run(survey, 7.0);
            survey.Stop();
            Assert.IsFalse(_events.Any(e => e.Kind == NoiseEventKind.InterferencePaused));
            NoiseEvent late = Last(NoiseEventKind.PausedLate);
            Assert.AreEqual("avion", late.InterferenceId);
            Assert.AreEqual(4.0, late.ReactionSeconds, 0.06);
            Assert.AreEqual(NoisePhase.Ready, survey.Phase);
            Assert.IsTrue(survey.Start());
            Assert.AreEqual(NoisePhase.Measuring, survey.Phase, "Ya no hay nada que esperar.");
        }

        [Test]
        public void PausarSinInterferencia_NoEsUnaReaccion()
        {
            NoiseSurvey survey = Survey(onset: 6.0);
            survey.Start();
            Run(survey, 2.0);
            survey.Stop();
            Assert.AreEqual(NoisePhase.Ready, survey.Phase);
            Assert.AreEqual(0.0, survey.Seconds, Delta, "Al pausar, la captura vuelve a empezar de cero.");
            Assert.IsFalse(_events.Any(e => e.Kind == NoiseEventKind.InterferencePaused || e.Kind == NoiseEventKind.InterferenceShown));
        }

        [Test]
        public void LaPausaDelJuego_CongelaLaCapturaYLaInterferencia()
        {
            NoiseSurvey survey = Survey(onset: 3.0, visible: 4.0);
            survey.Start();
            Run(survey, 3.5);
            survey.Pause();
            Run(survey, 20.0);
            Assert.AreEqual(3.5, survey.Seconds, 0.06);
            Assert.AreEqual("avion", survey.ActiveInterference);
            survey.Resume();
            survey.Stop();
            Assert.AreEqual(0.5, Last(NoiseEventKind.InterferencePaused).ReactionSeconds, 0.06, "La pausa del juego no cuenta en la reacción.");
        }
    }
}
