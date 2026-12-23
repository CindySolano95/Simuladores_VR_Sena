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

namespace Sena.Modulo.Ambiental.PlayTests
{
    /// <summary>M01 de principio a fin, en la escena real: manos de Auto Hand, clics de puntero, evaluación y archivos guardados.</summary>
    [Category("M01")]
    public sealed class AmbientalModuleTests
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        /// <summary>
        /// Lo que deja el recorrido con errores. Corregido vale 0,7 con una falla; la caneca equivocada no tiene arreglo.
        /// En el ruido, dejar pasar la primera interferencia y repetir la captura también vale 0,7. En el río se corrige todo:
        /// orilla, guantes, entrada boca arriba, burbujas, sonda en el fondo y planilla. En el suelo: el sitio rocoso, perforar
        /// sobre la hojarasca y ladear el barreno.
        /// </summary>
        private static readonly string[] CorrectedEvents =
        {
            "T1.E02=0.7/1", "T1.X01=0.7/1",
            "T2.E01=0.7/1", "T2.E02=0.7/1", "T2.E03=0.7/1", "T2.E04=0.7/1", "T2.E05=0.7/1", "T2.E06=0.7/1",
            "T3.E01=0.7/1", "T3.E02=0.7/1", "T3.E03=0.7/1",
            "T4.I01=0.7/1",
            "T5.R01=0/2", "T5.R02=0.7/1", "T5.R03=0.7/1", "T5.R04=0.7/1", "T5.E02=0.7/1", "T5.E03=0.7/1", "T5.E04=0.7/1"
        };

        private readonly List<string> _errors = new List<string>();
        private AmbientalEnvironment _environment;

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
            AmbientalEnvironment environment = _environment;
            _environment = null;
            if (environment != null) yield return environment.Close();
        }

        private void Collect(string condition, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) _errors.Add($"{type}: {condition}\n{stack}");
        }

        // Tiempos de reacción que quedan en el registro: uno por cada interferencia pausada a tiempo.
        [UnityTest, Timeout(600000)]
        public IEnumerator SinErrores_TodoValeUno() => Run(Plan.Ideal, 1f, e => Assert.AreEqual("1/0", Score(e), e.Id), reactions: 2);

        [UnityTest, Timeout(600000)]
        public IEnumerator ErroresCorregidos_ValoranLaCorreccion() => Run(Plan.Corrected, 1f, CheckCorrected, reactions: 1);

        /// <summary>Todo con el rayo y el gatillo: vale exactamente lo mismo y solo se agrega la marca de asistencia.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ConAsistencia_SeHaceTodoSinAgarrar() => Run(Plan.Assisted, 1f, e => Assert.AreEqual("1/0", Score(e), e.Id), true, 2);

        /// <summary>
        /// Con la maleta vacía, el río ofrece cada cosa en el paso que la pide (guantes y frasco, multiparámetro, planillas y
        /// esfero, nevera) con el reloj detenido: la muestra vale lo mismo. El alistamiento queda con sus errores.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator MaletaVacia_SeReponeEnElRio() => Run(Plan.EmptyKit, 1f, ExceptTheKit, reactions: 2, supplies: 4);

        /// <summary>Sin guantes ni planillas: si toma el frasco sin ponerse los guantes repuestos, sigue trabajando con el reloj en marcha y la reposición de las planillas no se traba.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator SinGuantes_ElFrascoNoDejaLaReposicionAbierta() =>
            Run(Plan.ForgotGloves, 1f, e => { if (e.Task != 1) Assert.AreEqual(e.Id.EndsWith("T2.E02") ? "0.7/1" : "1/0", Score(e), e.Id); }, reactions: 2, supplies: 2);

        [UnityTest, Timeout(600000)]
        public IEnumerator MultiparametroDescargado_SeReponeAlMedir() => Run(Plan.DrainedMeter, 1f, ExceptTheKit, reactions: 2, supplies: 1);

        [UnityTest, Timeout(600000)]
        public IEnumerator TiempoAgotado_CierraCadaTarea() => Run(Plan.Idle, 8f, e => Assert.AreEqual(0d, e.Value, e.Id), reactions: 0);

        private static void ExceptTheKit(EvaluationEvent e)
        {
            if (e.Task != 1) Assert.AreEqual("1/0", Score(e), e.Id);
        }

        private static void CheckCorrected(EvaluationEvent e)
        {
            string expected = CorrectedEvents.FirstOrDefault(c => c.StartsWith(e.Id.Substring(4) + "="));
            Assert.AreEqual(expected?.Split('=')[1] ?? "1/0", Score(e), e.Id);
        }

        private IEnumerator Run(Plan plan, float timeScale, Action<EvaluationEvent> check, bool assisted = false, int reactions = 0, int supplies = 0)
        {
            XRGeneralSettings xr = XRGeneralSettings.Instance;
            if (xr != null && xr.Manager != null && xr.Manager.activeLoader != null) Assert.Ignore("Hay un visor activo: esta prueba se corre sin visor.");

            _environment = new AmbientalEnvironment(1);
            yield return _environment.LoadScene(assisted ? TurnAssistanceOn : null);
            var runner = Find<ModuleRunner>();
            TaskController[] tasks = Field<TaskController[]>(runner, "tasks");
            Time.timeScale = timeScale;
            yield return Until(() => runner.State == ModuleState.Mission, "misión");
            yield return ClickPanel<MissionPanel>();

            var walkthrough = new AmbientalWalkthrough(new HandDriver(), runner, plan);
            for (int i = 0; i < tasks.Length; i++)
            {
                int index = i;
                yield return Until(() => runner.State == ModuleState.Instruction && runner.TaskIndex == index, $"instrucción {index + 1}");
                yield return ClickPanel<DialogPanel>();
                yield return Until(() => runner.State == ModuleState.TaskActive, $"tarea {index + 1} activa");
                float started = Time.time;
                yield return walkthrough.RunTask(tasks[index]);
                yield return Until(() => !tasks[index].IsRunning, $"fin de la tarea {index + 1}", 180f);
                Debug.Log($"M01 {plan} tarea {index + 1} ({Time.time - started:0.0} s): {string.Join(" ", runner.Events.Where(e => e.Task == index + 1).Select(e => $"{e.Id.Substring(4)}={Score(e)}"))}");
            }
            yield return Until(() => runner.State == ModuleState.Completed && PanelButton<ResultPanel>() != null, "resultado");

            CollectionAssert.IsEmpty(_errors, "El módulo registró errores durante el recorrido.");
            Assert.IsTrue(runner.Events.All(e => e.Resolved), "Quedaron eventos sin resolver.");
            // El evento de tiempo se numera por la posición de la tarea: debe coincidir con el número de la tarea en el anexo.
            foreach (EvaluationEvent item in runner.Events) StringAssert.StartsWith($"MON.T{item.Task}.", item.Id);
            foreach (EvaluationEvent item in runner.Events) check(item);
            Debug.Log($"M01 {plan}: índice {runner.Report.Index:0.00}, {runner.Report.Level}");

            int events = runner.Events.Count;
            double score = runner.Report.Index;
            yield return _environment.UnloadScene();
            AssertFiles(events, score, assisted ? tasks.Length : 0, reactions, supplies);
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

        private void AssertFiles(int events, double index, int assistedTasks, int reactions, int supplies)
        {
            string[] files = _environment.OwnFiles();
            Assert.AreEqual(2, files.Length, "La sesión debe dejar un .jsonl y un .csv: " + string.Join(", ", files));
            StringAssert.Contains("_MON_", Path.GetFileName(files[0]));
            string[] lines = File.ReadAllLines(files.Single(f => f.EndsWith(".jsonl")));
            Assert.AreEqual(events, lines.Count(l => l.Contains("\"type\":\"evento\"")), "Una resolución por evento");
            Assert.AreEqual(assistedTasks, lines.Count(l => l.Contains("\"type\":\"asistencia\"")), "Una marca de asistencia por tarea, solo si se usó");
            Assert.AreEqual(reactions, lines.Count(l => l.Contains("\"type\":\"dato\"") && l.Contains("MON.T4.I0")), "Un tiempo de reacción por interferencia pausada");
            string[] pauses = lines.Where(l => l.Contains("\"type\":\"pausa\"") && l.Contains("reposición")).ToArray();
            Assert.AreEqual(supplies, pauses.Count(l => l.Contains("inicio")), "El reloj se detiene una vez por reposición");
            Assert.AreEqual(supplies, pauses.Count(l => l.Contains("fin · reposición\"")), "y sigue al tomar lo repuesto");
            string[] csv = File.ReadAllLines(files.Single(f => f.EndsWith(".csv")));
            Assert.AreEqual(assistedTasks > 0 ? 1 : 0, csv.Count(l => l.Contains(";Ajuste razonable;")));
            StringAssert.Contains($";ICO;{ResultText.Number(index, "0.00")};", csv.Last());
        }
    }
}
#endif
