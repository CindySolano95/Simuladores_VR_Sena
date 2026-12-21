#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Sena.Core;
using Sena.Runtime;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Management;
using static Sena.Modulo.Diesel.PlayTests.DieselDriver;

namespace Sena.Modulo.Diesel.PlayTests
{
    /// <summary>M04 de principio a fin, en la escena real: manos de Auto Hand, clics de puntero, evaluación y archivos guardados.</summary>
    [Category("M04")]
    public sealed class DieselModuleTests
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        /// <summary>Cada error inyectado se corrige al segundo intento: vale 0,7 con una falla.</summary>
        private static readonly string[] CorrectedEvents =
        {
            "T1.E03=0.7/1", "T1.E09=0.7/1", "T1.E10=0.7/1",
            "T2.E02=0.7/1", "T2.E03=0.7/1", "T2.E04=0.7/1", "T2.E05=0.7/1", "T2.E07=0.7/1", "T2.E08=0.7/1",
            "T3.E01=0.7/1", "T3.E02=0.7/1", "T3.E03=0.7/1", "T3.E04=0.7/1", "T3.E05=0.7/1", "T3.E07=0.7/1",
            "T4.E01=0.7/1",
            "T5.E02=0.7/1", "T5.E06=0.7/1", "T5.E07=0.7/1", "T5.E08=0.7/1"
        };

        private readonly List<string> _errors = new List<string>();
        private DieselEnvironment _environment;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _errors.Clear();
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += Collect;
            yield break;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= Collect;
            LogAssert.ignoreFailingMessages = false;
            DieselEnvironment environment = _environment;
            _environment = null;
            if (environment != null) yield return environment.Close();
        }

        private void Collect(string condition, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) _errors.Add($"{type}: {condition}\n{stack}");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator SinErrores_TodoValeUno() => Run(Plan.Ideal, 1f, e => Assert.AreEqual("1/0", Score(e), e.Id));

        [UnityTest, Timeout(600000)]
        public IEnumerator ErroresCorregidos_ValoranLaCorreccion() => Run(Plan.Corrected, 1f, CheckCorrected);

        /// <summary>El mismo recorrido con la asistencia encendida: vale exactamente lo mismo y solo se agrega la marca.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ConAsistencia_LaValoracionEsLaMisma() => Run(Plan.Corrected, 1f, CheckCorrected, true);

        private static void CheckCorrected(EvaluationEvent e)
        {
            string expected = CorrectedEvents.FirstOrDefault(c => c.StartsWith(e.Id.Substring(4) + "="));
            Assert.AreEqual(expected?.Split('=')[1] ?? "1/0", Score(e), e.Id);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TiempoAgotado_CierraCadaTarea() => Run(Plan.Idle, 8f, e => Assert.AreEqual(0d, e.Value, e.Id));

        private IEnumerator Run(Plan plan, float timeScale, Action<EvaluationEvent> check, bool assisted = false)
        {
            XRGeneralSettings xr = XRGeneralSettings.Instance;
            if (xr != null && xr.Manager != null && xr.Manager.activeLoader != null) Assert.Ignore("Hay un visor activo: esta prueba se corre sin visor.");

            _environment = new DieselEnvironment(1);
            yield return _environment.LoadScene(assisted ? SharedFlowTests.TurnAssistanceOn : null);
            var runner = Find<ModuleRunner>();
            int count = Field<TaskController[]>(runner, "tasks").Length;
            Time.timeScale = timeScale;
            yield return Until(() => runner.State == ModuleState.Mission, "misión");
            yield return ClickPanel<MissionPanel>();

            var walkthrough = new DieselWalkthrough(new DieselDriver(), runner, plan);
            for (int i = 0; i < count; i++)
            {
                int index = i;
                yield return Until(() => runner.State == ModuleState.Instruction && runner.TaskIndex == index, $"instrucción {index + 1}");
                yield return ClickPanel<DialogPanel>();
                yield return Until(() => runner.State == ModuleState.TaskActive, $"tarea {index + 1} activa");
                float started = Time.time;
                yield return walkthrough.RunTask(index);
                string time = $"MOT.T{index + 1}.TIEMPO";
                yield return Until(() => runner.Events.First(e => e.Id == time).Resolved, $"fin de la tarea {index + 1}", 180f);
                Debug.Log($"M04 {plan} tarea {index + 1} ({Time.time - started:0.0} s): {string.Join(" ", runner.Events.Where(e => e.Task == index + 1).Select(e => $"{e.Id.Substring(4)}={Score(e)}"))}");
            }
            yield return Until(() => runner.State == ModuleState.Completed && PanelButton<ResultPanel>() != null, "resultado");

            CollectionAssert.IsEmpty(_errors, "El módulo registró errores durante el recorrido.");
            Assert.IsTrue(runner.Events.All(e => e.Resolved), "Quedaron eventos sin resolver.");
            foreach (EvaluationEvent item in runner.Events) check(item);
            Debug.Log($"M04 {plan}: índice {runner.Report.Index:0.00}, {runner.Report.Level}");

            int events = runner.Events.Count;
            double score = runner.Report.Index;
            yield return _environment.UnloadScene();
            AssertFiles(events, score, assisted ? count : 0);
        }

        private static string Score(EvaluationEvent e) => $"{e.Value.ToString("0.##", Invariant)}/{e.Failures}{(e.Omitted ? "o" : "")}";

        private void AssertFiles(int events, double index, int assistedTasks)
        {
            string[] files = _environment.OwnFiles();
            Assert.AreEqual(2, files.Length, "La sesión debe dejar un .jsonl y un .csv: " + string.Join(", ", files));
            StringAssert.Contains("_MOT_", Path.GetFileName(files[0]));
            string[] lines = File.ReadAllLines(files.Single(f => f.EndsWith(".jsonl")));
            Assert.AreEqual(events, lines.Count(l => l.Contains("\"type\":\"evento\"")), "Una resolución por evento");
            Assert.AreEqual(assistedTasks, lines.Count(l => l.Contains("\"type\":\"asistencia\"")), "Una marca de asistencia por tarea, solo si se usó");
            string[] csv = File.ReadAllLines(files.Single(f => f.EndsWith(".csv")));
            Assert.AreEqual(assistedTasks > 0 ? 1 : 0, csv.Count(l => l.Contains(";Ajuste razonable;")));
            string last = csv.Last();
            StringAssert.Contains($";ICO;{ResultText.Number(index, "0.00")};", last);
        }
    }
}
#endif
