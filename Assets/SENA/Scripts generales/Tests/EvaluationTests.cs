using NUnit.Framework;

namespace Sena.Core.Tests
{
    public sealed class EvaluationTests
    {
        private EvaluationRules _rules;
        private EvaluationLedger _ledger;

        [SetUp]
        public void SetUp()
        {
            _rules = new EvaluationRules();
            _ledger = new EvaluationLedger(_rules);
        }

        private void Add(string id, int task = 1, EvaluationVariable variable = EvaluationVariable.Protocol,
            ErrorType type = ErrorType.Safety, bool blocking = false, string action = null) =>
            _ledger.Add(new EvaluationEvent(id, task, variable, type, blocking, action));

        [Test]
        public void PrimerIntento_ValeUno()
        {
            Add("a");
            _ledger.Complete("a");
            Assert.AreEqual(1.0, _ledger.Get("a").Value);
        }

        [Test]
        public void CorregidoOConPista_ValeSieteDecimas()
        {
            Add("a");
            Add("b");
            Assert.AreEqual(FailOutcome.Warned, _ledger.Fail("a"));
            _ledger.Complete("a");
            _ledger.UseHint("b");
            _ledger.Complete("b");
            Assert.AreEqual(0.7, _ledger.Get("a").Value);
            Assert.AreEqual(0.7, _ledger.Get("b").Value);
            Assert.IsFalse(_ledger.Get("b").IsError);
        }

        [Test]
        public void SegundoError_EsDefinitivo()
        {
            Add("a");
            _ledger.Fail("a");
            Assert.AreEqual(FailOutcome.Definitive, _ledger.Fail("a"));
            _ledger.Complete("a");
            Assert.AreEqual(0.0, _ledger.Get("a").Value);
        }

        [Test]
        public void Bloqueo_PermiteCorregirSiempreYGuardaIntentos()
        {
            Add("a", blocking: true);
            for (int i = 0; i < 3; i++) Assert.AreEqual(FailOutcome.Blocked, _ledger.Fail("a"));
            _ledger.Complete("a");
            Assert.AreEqual(0.7, _ledger.Get("a").Value);
            Assert.AreEqual(3, _ledger.Get("a").Failures);
        }

        [Test]
        public void CerrarTarea_DejaOmisionesSoloEnEsaTarea()
        {
            Add("a", 1);
            Add("b", 2);
            _ledger.CloseTask(1);
            Assert.IsTrue(_ledger.Get("a").Omitted);
            Assert.IsTrue(_ledger.Get("a").IsError);
            Assert.IsFalse(_ledger.Get("b").Resolved);
        }

        [TestCase(60.0, 1.0)]
        [TestCase(60.9, 1.0)]
        [TestCase(61.0, 0.95)]
        [TestCase(68.0, 0.6)]
        [TestCase(79.9, 0.05)]
        [TestCase(80.0, 0.0)]
        public void Tiempo_PierdePorSegundoCompleto(double elapsed, double expected) =>
            Assert.AreEqual(expected, _rules.TimeValue(elapsed, 60.0), 1e-9);

        [Test]
        public void Indice_EjemploAprobado() =>
            Assert.AreEqual(74.75, ScoreCalculator.IndexOf(85, 70, 60, _rules), 1e-9);

        [TestCase(80.0, AffinityLevel.High)]
        [TestCase(79.96, AffinityLevel.Medium)]
        [TestCase(60.0, AffinityLevel.Medium)]
        [TestCase(59.99, AffinityLevel.NeedsStrengthening)]
        public void Nivel_UsaElIndiceSinRedondear(double index, AffinityLevel expected) =>
            Assert.AreEqual(expected, _rules.LevelFor(index));

        [Test]
        public void UnaAccionEnDosVariables_CuentaComoUnError()
        {
            Add("a", action: "toma");
            Add("b", variable: EvaluationVariable.Interpretation, action: "toma");
            Add("c");
            foreach (string id in new[] { "a", "b" }) { _ledger.Fail(id); _ledger.Complete(id); }
            _ledger.CloseTask(1);
            ScoreReport report = ScoreCalculator.Calculate(_ledger.Events, _rules);
            Assert.AreEqual(35.0, report.Variables[EvaluationVariable.Correction], 1e-9);
        }

        [Test]
        public void Transferencia_ComparaTiposRepetibles()
        {
            Add("s1", 1);
            Add("s2", 2);
            Add("o1", 1, type: ErrorType.OrderAndCleaning);
            Add("o2", 2, type: ErrorType.OrderAndCleaning);
            Add("r2", 2, type: ErrorType.Recording);
            foreach (string id in new[] { "s1", "o1", "o2", "r2" }) _ledger.Fail(id);
            foreach (string id in new[] { "s1", "s2", "o1", "o2", "r2" }) _ledger.Complete(id);
            ScoreReport report = ScoreCalculator.Calculate(_ledger.Events, _rules);
            Assert.AreEqual(50.0, report.Variables[EvaluationVariable.Transfer], 1e-9);
        }

        [Test]
        public void SinErrores_TodoQuedaEnCien()
        {
            foreach (EvaluationVariable v in new[] { EvaluationVariable.Preparation, EvaluationVariable.Protocol,
                EvaluationVariable.Recording, EvaluationVariable.Interpretation, EvaluationVariable.Anomalies,
                EvaluationVariable.Pressure, EvaluationVariable.Closure })
            {
                Add(v.ToString(), variable: v);
                _ledger.Complete(v.ToString());
            }
            ScoreReport report = ScoreCalculator.Calculate(_ledger.Events, _rules);
            Assert.AreEqual(100.0, report.Index, 1e-9);
            Assert.AreEqual(AffinityLevel.High, report.Level);
        }
    }
}
