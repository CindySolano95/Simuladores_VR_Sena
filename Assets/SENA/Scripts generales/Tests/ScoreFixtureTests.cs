using System.Collections.Generic;
using NUnit.Framework;

namespace Sena.Core.Tests
{
    /// <summary>
    /// Línea base de regresión del puntaje (H1.0). Los valores esperados se calcularon a mano,
    /// sin usar el código bajo prueba; cualquier diferencia exige aprobación antes de aceptarse.
    /// </summary>
    public sealed class ScoreFixtureTests
    {
        private const double Tolerance = 1e-6;

        private EvaluationRules _rules;
        private EvaluationLedger _ledger;

        [SetUp]
        public void SetUp()
        {
            _rules = new EvaluationRules();
            _ledger = new EvaluationLedger(_rules);
        }

        private void Add(string id, int task, EvaluationVariable variable, ErrorType type,
            bool blocking = false, string action = null) =>
            _ledger.Add(new EvaluationEvent(id, task, variable, type, blocking, action));

        private ScoreReport Calculate() => ScoreCalculator.Calculate(_ledger.Events, _rules);

        // Falla si la presión deja de pertenecer a HCC (agrupación errónea del Excel: daría 93,33).
        [Test]
        public void SoloTiemposAgotados_DaOchentaYOchoComaTres()
        {
            EvaluationVariable[] others =
            {
                EvaluationVariable.Preparation, EvaluationVariable.Protocol, EvaluationVariable.Recording,
                EvaluationVariable.Interpretation, EvaluationVariable.Anomalies, EvaluationVariable.Closure
            };
            foreach (EvaluationVariable variable in others)
            {
                Add(variable.ToString(), 1, variable, ErrorType.Safety);
                _ledger.Complete(variable.ToString());
            }
            for (int task = 1; task <= 5; task++)
            {
                string id = $"T{task}.TIEMPO";
                Add(id, task, EvaluationVariable.Pressure, ErrorType.None);
                _ledger.CompleteWithValue(id, _rules.TimeValue(80.0, 60.0));
            }

            ScoreReport report = Calculate();

            Assert.AreEqual(0.0, report.Variables[EvaluationVariable.Pressure], Tolerance);
            Assert.AreEqual(66.666666667, report.Cognitive, Tolerance);
            Assert.AreEqual(88.333333333, report.Index, Tolerance);
            Assert.AreEqual(AffinityLevel.High, report.Level);
        }

        /// <summary>
        /// Recorrido sintético de M05 con la configuración real de eventos (SistemasData) y las
        /// mismas llamadas que hacen sus tareas: distractor corregido, bloqueo corregido, error
        /// definitivo, pista, limpieza corregida, tiempo agotado en T3 con omisión y cierre revisado.
        /// </summary>
        [Test]
        public void RecorridoSinteticoM05_ConErrores()
        {
            AddSistemasEvents();

            // T1: protección primero, kit con un distractor que se retira tras el aviso. 65 s.
            _ledger.Complete("SIS.T1.E01");
            _ledger.Complete("SIS.T1.E07");
            Add("SIS.T1.X01", 1, EvaluationVariable.Preparation, ErrorType.EquipmentUse);
            Assert.AreEqual(FailOutcome.Warned, _ledger.Fail("SIS.T1.X01"));
            foreach (string id in new[] { "SIS.T1.E02", "SIS.T1.E03", "SIS.T1.E04", "SIS.T1.E05", "SIS.T1.E06", "SIS.T1.X01" })
                _ledger.Complete(id);
            CloseTask(1, 65.0, 60.0);

            // T2: toma no regulada (bloqueo) y luego la correcta; IP errada dos veces; pista en el guardado. 120 s.
            Assert.AreEqual(FailOutcome.Blocked, _ledger.Fail("SIS.T2.E01"));
            Assert.AreEqual(FailOutcome.Blocked, _ledger.Fail("SIS.T2.E02"));
            _ledger.Complete("SIS.T2.E01");
            _ledger.Complete("SIS.T2.E02");
            foreach (string id in new[] { "SIS.T2.E03", "SIS.T2.E04", "SIS.T2.E05", "SIS.T2.E06" }) _ledger.Complete(id);
            _ledger.Fail("SIS.T2.E07");
            Assert.AreEqual(FailOutcome.Definitive, _ledger.Fail("SIS.T2.E07"));
            _ledger.Complete("SIS.T2.E08");
            _ledger.UseHint("SIS.T2.E09");
            _ledger.Complete("SIS.T2.E09");
            CloseTask(2, 120.0, 120.0);

            // T3: limpieza corregida; vence el límite sin etiquetar.
            foreach (string id in new[] { "SIS.T3.E01", "SIS.T3.E03", "SIS.T3.E04", "SIS.T3.E05", "SIS.T3.E06", "SIS.T3.E07" })
                _ledger.Complete(id);
            Assert.AreEqual(FailOutcome.Warned, _ledger.Fail("SIS.T3.E02"));
            _ledger.Complete("SIS.T3.E02");
            CloseTask(3, 120.0, 100.0);

            // T4: descarta la prueba con falla y guarda dos estables. 30 s.
            foreach (string id in new[] { "SIS.T4.E01", "SIS.T4.E02", "SIS.T4.E03" }) _ledger.Complete(id);
            CloseTask(4, 30.0, 40.0);

            // T5: primer «Finalizar» con la ponchadora pendiente; luego la ubica. 60 s.
            for (int i = 1; i <= 6; i++) _ledger.Complete($"SIS.T5.E{i:00}");
            Assert.AreEqual(FailOutcome.Warned, _ledger.Fail("SIS.T5.E07"));
            _ledger.Complete("SIS.T5.E07");
            CloseTask(5, 60.0, 60.0);

            ScoreReport report = Calculate();

            var expected = new Dictionary<EvaluationVariable, double>
            {
                { EvaluationVariable.Preparation, 95.714285714 },
                { EvaluationVariable.Protocol, 85.454545455 },
                { EvaluationVariable.Recording, 50.0 },
                { EvaluationVariable.Interpretation, 92.5 },
                { EvaluationVariable.Anomalies, 100.0 },
                { EvaluationVariable.Pressure, 75.0 },
                { EvaluationVariable.Correction, 46.666666667 },
                { EvaluationVariable.Transfer, 33.333333333 },
                { EvaluationVariable.Closure, 92.5 }
            };
            foreach (KeyValuePair<EvaluationVariable, double> pair in expected)
                Assert.AreEqual(pair.Value, report.Variables[pair.Key], Tolerance, pair.Key.ToString());

            Assert.AreEqual(77.056277056, report.Basic, Tolerance);
            Assert.AreEqual(89.166666667, report.Cognitive, Tolerance);
            Assert.AreEqual(57.5, report.Learning, Tolerance);
            Assert.AreEqual(77.383658009, report.Index, Tolerance);
            Assert.AreEqual(AffinityLevel.Medium, report.Level);
            Assert.IsTrue(_ledger.Get("SIS.T3.E08").Omitted);
        }

        private void CloseTask(int task, double elapsed, double goal)
        {
            _ledger.CompleteWithValue($"SIS.T{task}.TIEMPO", _rules.TimeValue(elapsed, goal));
            _ledger.CloseTask(task);
        }

        /// <summary>Copia literal de los eventos de SistemasData más el evento de tiempo que agrega ModuleRunner.</summary>
        private void AddSistemasEvents()
        {
            const EvaluationVariable prep = EvaluationVariable.Preparation, protocol = EvaluationVariable.Protocol,
                recording = EvaluationVariable.Recording, interp = EvaluationVariable.Interpretation,
                anomalies = EvaluationVariable.Anomalies, closure = EvaluationVariable.Closure;
            const ErrorType safety = ErrorType.Safety, equipment = ErrorType.EquipmentUse, sequence = ErrorType.Sequence,
                decision = ErrorType.AnomalyOrDecision, record = ErrorType.Recording, order = ErrorType.OrderAndCleaning;

            Add("SIS.T1.E01", 1, prep, safety);
            for (int i = 2; i <= 6; i++) Add($"SIS.T1.E{i:00}", 1, prep, equipment);
            Add("SIS.T1.E07", 1, protocol, sequence);

            Add("SIS.T2.E01", 2, interp, safety, true, "toma");
            Add("SIS.T2.E02", 2, protocol, safety, true, "toma");
            Add("SIS.T2.E03", 2, protocol, safety, false, "pulsera");
            Add("SIS.T2.E04", 2, anomalies, safety, false, "pulsera");
            Add("SIS.T2.E05", 2, protocol, sequence);
            Add("SIS.T2.E06", 2, protocol, sequence);
            Add("SIS.T2.E07", 2, protocol, equipment);
            Add("SIS.T2.E08", 2, recording, record);
            Add("SIS.T2.E09", 2, closure, order);

            Add("SIS.T3.E01", 3, interp, safety, true);
            Add("SIS.T3.E02", 3, protocol, order);
            Add("SIS.T3.E03", 3, protocol, sequence);
            Add("SIS.T3.E04", 3, protocol, equipment);
            Add("SIS.T3.E05", 3, protocol, equipment);
            Add("SIS.T3.E06", 3, protocol, equipment);
            Add("SIS.T3.E07", 3, anomalies, decision);
            Add("SIS.T3.E08", 3, recording, record);

            Add("SIS.T4.E01", 4, anomalies, decision);
            Add("SIS.T4.E02", 4, interp, decision);
            Add("SIS.T4.E03", 4, interp, decision);

            for (int i = 1; i <= 7; i++) Add($"SIS.T5.E{i:00}", 5, closure, order);

            for (int task = 1; task <= 5; task++)
                Add($"SIS.T{task}.TIEMPO", task, EvaluationVariable.Pressure, ErrorType.None);
        }
    }
}
