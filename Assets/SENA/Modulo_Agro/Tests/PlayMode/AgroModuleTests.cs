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
using Sena.Tests.PlayMode;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Management;
using static Sena.Tests.PlayMode.HandDriver;

namespace Sena.Modulo.Agro.PlayTests
{
    /// <summary>
    /// M02 de principio a fin, en la escena real: las cinco tareas con el rayo y el gatillo de la asistencia, la evaluación y
    /// los archivos guardados. Sin asistencia, cada tarea se cierra sola al agotarse el tiempo.
    /// </summary>
    [Category("M02")]
    public sealed class AgroModuleTests
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private readonly List<string> _errors = new List<string>();
        private AgroEnvironment _environment;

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
            Time.timeScale = 1f;
            AgroEnvironment environment = _environment;
            _environment = null;
            if (environment != null) yield return environment.Close();
        }

        private void Collect(string condition, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) _errors.Add($"{type}: {condition}\n{stack}");
        }

        /// <summary>
        /// Todo con el rayo y el gatillo, sin agarrar nada: vale exactamente lo mismo que a mano y solo se agrega la marca
        /// de asistencia de cada tarea. En la aspersión se suelta el gatillo ante cada evento adverso: dos tiempos de reacción.
        /// </summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator ConAsistencia_SeHaceTodoSinAgarrar() => Run(Plan.Assisted, 1f, e => Assert.AreEqual("1/0", Score(e), e.Id), true, 2);

        [UnityTest, Timeout(900000)]
        public IEnumerator TiempoAgotado_CierraCadaTarea() => Run(Plan.Idle, 8f, e => Assert.AreEqual(0d, e.Value, e.Id), reactions: 0);

        private IEnumerator Run(Plan plan, float timeScale, Action<EvaluationEvent> check, bool assisted = false, int reactions = 0)
        {
            XRGeneralSettings xr = XRGeneralSettings.Instance;
            if (xr != null && xr.Manager != null && xr.Manager.activeLoader != null) Assert.Ignore("Hay un visor activo: esta prueba se corre sin visor.");

            _environment = new AgroEnvironment(1);
            yield return _environment.LoadScene(assisted ? TurnAssistanceOn : null);
            var runner = Find<ModuleRunner>();
            TaskController[] tasks = Field<TaskController[]>(runner, "tasks");
            Assert.AreEqual(5, tasks.Length, "Producción Agropecuaria tiene cinco tareas.");
            Time.timeScale = timeScale;
            yield return Until(() => runner.State == ModuleState.Mission, "misión");
            yield return ClickPanel<MissionPanel>();

            var walkthrough = new AgroWalkthrough(plan);
            for (int i = 0; i < tasks.Length; i++)
            {
                int index = i;
                yield return Until(() => runner.State == ModuleState.Instruction && runner.TaskIndex == index, $"instrucción {index + 1}");
                yield return ClickPanel<DialogPanel>();
                yield return Until(() => runner.State == ModuleState.TaskActive, $"tarea {index + 1} activa");
                float started = Time.time;
                yield return walkthrough.RunTask(tasks[index]);
                yield return Until(() => !tasks[index].IsRunning, $"fin de la tarea {index + 1}", 180f);
                Debug.Log($"M02 {plan} tarea {index + 1} ({Time.time - started:0.0} s): {string.Join(" ", runner.Events.Where(e => e.Task == index + 1).Select(e => $"{e.Id.Substring(4)}={Score(e)}"))}");
            }
            yield return Until(() => runner.State == ModuleState.Completed && PanelButton<ResultPanel>() != null, "resultado");

            CollectionAssert.IsEmpty(_errors, "El módulo registró errores durante el recorrido.");
            Assert.IsTrue(runner.Events.All(e => e.Resolved), "Quedaron eventos sin resolver.");
            // El evento de tiempo se numera por la posición de la tarea: debe coincidir con el número de la tarea en el anexo.
            foreach (EvaluationEvent item in runner.Events) StringAssert.StartsWith($"PRO.T{item.Task}.", item.Id);
            foreach (EvaluationEvent item in runner.Events) check(item);
            Debug.Log($"M02 {plan}: índice {runner.Report.Index:0.00}, {runner.Report.Level}");

            int events = runner.Events.Count;
            double score = runner.Report.Index;
            yield return _environment.UnloadScene();
            AssertFiles(events, score, assisted ? tasks.Length : 0, reactions);
        }

        /// <summary>Enciende la asistencia en una copia de los datos del módulo.</summary>
        private static void TurnAssistanceOn(ModuleRunner runner)
        {
            ModuleDefinition copy = UnityEngine.Object.Instantiate(Field<ModuleDefinition>(runner, "module"));
            copy.assistance = AssistanceMode.Always;
            var fields = new UnityEditor.SerializedObject(runner);
            fields.FindProperty("module").objectReferenceValue = copy;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        private static string Score(EvaluationEvent e) => $"{e.Value.ToString("0.##", Invariant)}/{e.Failures}{(e.Omitted ? "o" : "")}";

        private void AssertFiles(int events, double index, int assistedTasks, int reactions)
        {
            string[] files = _environment.OwnFiles();
            Assert.AreEqual(2, files.Length, "La sesión debe dejar un .jsonl y un .csv: " + string.Join(", ", files));
            StringAssert.Contains("_PRO_", Path.GetFileName(files[0]));
            string[] lines = File.ReadAllLines(files.Single(f => f.EndsWith(".jsonl")));
            Assert.AreEqual(events, lines.Count(l => l.Contains("\"type\":\"evento\"")), "Una resolución por evento");
            Assert.AreEqual(assistedTasks, lines.Count(l => l.Contains("\"type\":\"asistencia\"")), "Una marca de asistencia por tarea, solo si se usó");
            Assert.AreEqual(reactions, lines.Count(l => l.Contains("\"type\":\"dato\"") && l.Contains("PRO.T4.I0")), "Un tiempo de reacción por evento adverso soltado a tiempo");
            string[] csv = File.ReadAllLines(files.Single(f => f.EndsWith(".csv")));
            Assert.AreEqual(assistedTasks > 0 ? 1 : 0, csv.Count(l => l.Contains(";Ajuste razonable;")));
            StringAssert.Contains($";ICO;{ResultText.Number(index, "0.00")};", csv.Last());
        }
    }
}
#endif
