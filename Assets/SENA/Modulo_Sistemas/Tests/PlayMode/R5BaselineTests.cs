#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Management;
using static Sena.Modulo.Sistemas.PlayTests.R5Driver;

namespace Sena.Modulo.Sistemas.PlayTests
{
    /// <summary>
    /// R5: línea base de M05 antes de tocar su ejecución. Recorre la escena real con manos de Auto Hand
    /// y clics de puntero, y compara estados, eventos, variables, índice, nivel y archivos guardados
    /// contra valores fijos registrados el 2026-12-14. Si M05 cambia su resultado, estas pruebas fallan.
    /// </summary>
    [Category("R5")]
    public sealed class R5BaselineTests
    {
        private const int TaskCount = 5;

        // Semillas que eligen cada falla de la tarea 3 (comprobado: la elección es la misma en cada corrida).
        private const int LooseDriveSeed = 1;
        private const int ThermalPasteSeed = 4;
        private const int CapacitorSeed = 7;

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        // ---------- Valores de referencia ----------

        /// <summary>Los 39 eventos de M05 en el orden del registro.</summary>
        private static readonly string[] EventIds =
        {
            "T1.E01", "T1.E02", "T1.E03", "T1.E04", "T1.E05", "T1.E06", "T1.E07", "T1.TIEMPO",
            "T2.E01", "T2.E02", "T2.E03", "T2.E04", "T2.E05", "T2.E06", "T2.E07", "T2.E08", "T2.E09", "T2.TIEMPO",
            "T3.E01", "T3.E02", "T3.E03", "T3.E04", "T3.E05", "T3.E06", "T3.E07", "T3.E08", "T3.TIEMPO",
            "T4.E01", "T4.E02", "T4.E03", "T4.TIEMPO",
            "T5.E01", "T5.E02", "T5.E03", "T5.E04", "T5.E05", "T5.E06", "T5.E07", "T5.TIEMPO"
        };

        /// <summary>Resultado esperado de un recorrido. Cada evento se escribe "valor/fallas", con "o" si quedó omitido y "p" si usó pista.</summary>
        private sealed class Golden
        {
            public Golden(string defaultEvent, string[] eventOverrides, string variables, double index, AffinityLevel level)
            {
                Dictionary<string, string> overrides = eventOverrides.Select(o => o.Split('=')).ToDictionary(p => p[0], p => p[1]);
                Assert.IsTrue(overrides.Keys.All(EventIds.Contains), "Referencia con un evento desconocido.");
                Events = EventIds.Select(id => $"{id}={(overrides.TryGetValue(id, out string v) ? v : defaultEvent)}").ToArray();
                Variables = variables.Split(' ');
                Index = index;
                Level = level;
            }

            public string[] Events { get; }
            public string[] Variables { get; }
            public double Index { get; }
            public AffinityLevel Level { get; }
        }

        private static readonly Golden AllCorrect = new Golden("1/0", Array.Empty<string>(),
            "Preparation=100.00 Protocol=100.00 Recording=100.00 Interpretation=100.00 Anomalies=100.00 " +
            "Pressure=100.00 Correction=100.00 Transfer=100.00 Closure=100.00",
            100.00, AffinityLevel.High);

        /// <summary>Cada error inyectado se corrige al segundo intento: vale 0,7 con una falla.</summary>
        private static readonly Golden CorrectedErrors = new Golden("1/0", new[]
            {
                "T1.E06=0.7/1", "T1.E07=0.7/1",
                "T2.E01=0.7/1", "T2.E02=0.7/1", "T2.E03=0.7/1", "T2.E04=0.7/1", "T2.E06=0.7/1", "T2.E07=0.7/1", "T2.E08=0.7/1", "T2.E09=0.7/1",
                "T3.E01=0.7/1", "T3.E02=0.7/1", "T3.E03=0.7/1", "T3.E04=0.7/1", "T3.E05=0.7/1", "T3.E07=0.7/1", "T3.E08=0.7/1",
                "T4.E01=0.7/1",
                "T5.E03=0.7/1", "T5.E04=0.7/1", "T5.E05=0.7/1", "T5.E06=0.7/1", "T5.E07=0.7/1"
            },
            "Preparation=95.00 Protocol=75.45 Recording=70.00 Interpretation=85.00 Anomalies=70.00 " +
            "Pressure=100.00 Correction=70.00 Transfer=0.00 Closure=77.50",
            75.65, AffinityLevel.Medium);

        /// <summary>
        /// Sin interacción: lo pendiente queda omitido y el tiempo vale 0. En el alistamiento, la revisión final
        /// cuenta dos fallas en la protección y en cada elemento requerido. Las pistas salen a los 30 s sin progreso.
        /// </summary>
        private static readonly Golden TimedOut = new Golden("0/0o", new[]
            {
                "T1.E01=0/2p", "T1.E02=0/2", "T1.E03=0/2", "T1.E04=0/2", "T1.E05=0/2", "T1.E06=0/2",
                "T1.TIEMPO=0/0", "T2.TIEMPO=0/0", "T3.TIEMPO=0/0", "T4.TIEMPO=0/0", "T5.TIEMPO=0/0",
                "T2.E01=0/0op", "T2.E02=0/0op", "T3.E01=0/0op", "T4.E02=0/0op", "T5.E01=0/0op"
            },
            "Preparation=0.00 Protocol=0.00 Recording=0.00 Interpretation=0.00 Anomalies=0.00 " +
            "Pressure=0.00 Correction=0.00 Transfer=0.00 Closure=0.00",
            0.00, AffinityLevel.NeedsStrengthening);

        private R5Environment _environment;
        private readonly List<string> _errors = new List<string>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Los errores se recogen aparte para informarlos todos juntos al final del recorrido.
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
            if (_environment == null) yield break;
            R5Environment environment = _environment;
            _environment = null;
            // Si la prueba falló antes de revisar los archivos, igual salen de Sesiones (nunca se borran).
            yield return environment.Close();
        }

        private void Collect(string condition, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                _errors.Add($"{type}: {condition}");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator SinErrores_ConDiscoSuelto() =>
            Run(Plan.Ideal, LooseDriveSeed, typeof(LooseDriveAnomaly), 1f, AllCorrect);

        [UnityTest, Timeout(600000)]
        public IEnumerator SinErrores_ConPastaTermica() =>
            Run(Plan.Ideal, ThermalPasteSeed, typeof(ThermalPasteAnomaly), 1f, AllCorrect);

        [UnityTest, Timeout(600000)]
        public IEnumerator SinErrores_ConCondensador() =>
            Run(Plan.Ideal, CapacitorSeed, typeof(CapacitorAnomaly), 1f, AllCorrect);

        [UnityTest, Timeout(600000)]
        public IEnumerator ErroresCorregidos_ValoranLaCorreccion() =>
            Run(Plan.Corrected, ThermalPasteSeed, typeof(ThermalPasteAnomaly), 1f, CorrectedErrors);

        /// <summary>El reloj del módulo usa tiempo escalado; los fundidos y la espera entre clics, tiempo real.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator TiemposAgotados_CierranCadaTarea() =>
            Run(Plan.Idle, LooseDriveSeed, typeof(LooseDriveAnomaly), 8f, TimedOut);

        // ---------- Recorrido común ----------

        private IEnumerator Run(Plan plan, int seed, Type anomaly, float timeScale, Golden golden)
        {
            XRGeneralSettings xr = XRGeneralSettings.Instance;
            if (xr != null && xr.Manager != null && xr.Manager.activeLoader != null)
                Assert.Ignore("Hay un visor XR activo: R5 se corre sin visor (modo por lotes) para no depender del casco.");

            _environment = new R5Environment(seed);
            yield return _environment.LoadScene();
            Assert.AreEqual(_environment.Marker, VisitSession.Code, "La sesión no usa el código de la prueba; sus archivos no se podrían aislar.");
            var runner = Find<ModuleRunner>();
            var states = new List<ModuleState>();
            runner.StateChanged += states.Add;
            Time.timeScale = timeScale;

            yield return Until(() => states.Contains(ModuleState.Mission), "misión");
            Assert.AreEqual(anomaly, Find<PreventiveMaintenanceTask>().ActiveAnomaly.GetType(),
                $"La semilla {seed} ya no elige {anomaly.Name}; la elección al azar cambió y hay que revisar las semillas.");
            yield return ClickPanel<MissionPanel>();

            var walkthrough = new M05Walkthrough(new R5Driver(), runner, plan);
            for (int i = 0; i < TaskCount; i++)
            {
                int index = i;
                yield return Until(() => states.Count(s => s == ModuleState.Instruction) == index + 1 && PanelButton<DialogPanel>() != null, $"instrucción {index + 1}");
                yield return ClickPanel<DialogPanel>();
                yield return Until(() => runner.State == ModuleState.TaskActive && runner.TaskIndex == index, $"tarea {index + 1} activa");
                float started = Time.time;
                yield return walkthrough.RunTask(index);
                string time = $"SIS.T{index + 1}.TIEMPO";
                yield return Until(() => runner.Events.First(e => e.Id == time).Resolved, $"fin de la tarea {index + 1}", 180f);
                Debug.Log($"R5 tarea {index + 1} ({Time.time - started:0.0} s de juego): {string.Join(" ", runner.Events.Where(e => e.Task == index + 1).Select(Describe))}");
            }
            yield return Until(() => runner.State == ModuleState.Completed && PanelButton<ResultPanel>() != null, "resultado");

            List<EvaluationEvent> events = runner.Events.ToList();
            ScoreReport report = runner.Report;
            Debug.Log($"R5 {plan}: ICO {report.Index:0.00} {report.Level} · básico {report.Basic:0.00} cognitivo {report.Cognitive:0.00} aprendizaje {report.Learning:0.00}");

            AssertStates(states);
            Assert.IsTrue(events.All(e => e.Resolved), "Quedaron eventos sin resolver.");
            CollectionAssert.AreEqual(golden.Events, events.Select(Describe).ToArray(), "Eventos distintos a la línea base.");
            CollectionAssert.AreEqual(golden.Variables,
                report.Variables.Select(v => $"{v.Key}={v.Value.ToString("0.00", Invariant)}").ToArray(), "Variables distintas a la línea base.");
            Assert.AreEqual(golden.Index, report.Index, 0.005, "Índice de competencia");
            Assert.AreEqual(golden.Level, report.Level, "Nivel de afinidad");
            CollectionAssert.IsEmpty(_errors, "El módulo registró errores durante el recorrido.");

            yield return _environment.UnloadScene();
            AssertFiles(events, report);
        }

        private static void AssertStates(List<ModuleState> states)
        {
            var expected = new List<ModuleState> { ModuleState.Mission, ModuleState.Instruction, ModuleState.TaskActive };
            for (int i = 1; i < TaskCount; i++) expected.AddRange(new[] { ModuleState.Transition, ModuleState.Instruction, ModuleState.TaskActive });
            expected.Add(ModuleState.Completed);
            CollectionAssert.AreEqual(expected, states, "Secuencia de estados del módulo.");
        }

        /// <summary>"T3.E02=0.7/1", con "o" si quedó omitido y "p" si usó pista.</summary>
        private static string Describe(EvaluationEvent e) =>
            $"{e.Id.Substring(4)}={e.Value.ToString("0.##", Invariant)}/{e.Failures}{(e.Omitted ? "o" : "")}{(e.HintUsed ? "p" : "")}";

        // ---------- Persistencia ----------

        [Serializable]
        private sealed class Line
        {
            public string time;
            public string session;
            public string type;
            public int task;
            public string id;
            public string value;
            public int failures;
            public bool hint;
            public bool omitted;
            public string detail;
        }

        private void AssertFiles(IReadOnlyList<EvaluationEvent> events, ScoreReport report)
        {
            string[] files = _environment.OwnFiles();
            Assert.AreEqual(2, files.Length, "La sesión debe dejar un .jsonl y un .csv: " + string.Join(", ", files));
            string jsonl = files.Single(f => f.EndsWith(".jsonl"));
            string csv = files.Single(f => f.EndsWith(".csv"));
            StringAssert.Contains("_SIS_" + _environment.Marker + "_", Path.GetFileName(csv));

            Line[] lines = File.ReadAllLines(jsonl, Encoding.UTF8).Select(JsonUtility.FromJson<Line>).ToArray();
            string session = lines[0].session;
            Assert.IsTrue(lines.All(l => l.session == session), "Todas las líneas son de la misma sesión.");
            Assert.AreEqual(TaskCount, lines.Count(l => l.type == "inicio"), "Inicios de tarea");
            Assert.AreEqual(TaskCount, lines.Count(l => l.type == "fin"), "Finales de tarea");
            Assert.AreEqual(events.Count, lines.Count(l => l.type == "evento"), "Una resolución por evento");
            Assert.AreEqual(events.Sum(e => e.Failures), lines.Count(l => l.type == "intento"), "Un intento por falla");
            foreach (EvaluationEvent item in events)
            {
                Line resolved = lines.Single(l => l.type == "evento" && l.id == item.Id);
                Assert.AreEqual(item.Failures, resolved.failures, item.Id);
                Assert.AreEqual(item.Omitted, resolved.omitted, item.Id);
                Assert.AreEqual(item.HintUsed, resolved.hint, item.Id);
                Assert.AreEqual(item.Value, double.Parse(resolved.value, Invariant), 1e-4, item.Id);
            }
            Line result = lines.Single(l => l.type == "resultado");
            Assert.AreEqual(report.Index, double.Parse(result.value, Invariant), 1e-4, "ICO en el registro");
            Assert.AreEqual(ResultText.LevelName(report.Level), result.detail);

            string[] rows = File.ReadAllLines(csv, Encoding.UTF8);
            Assert.AreEqual("Sesión;Tarea;Evento;Variable;Valor;Intentos fallidos;Pista;Omitido", rows[0].TrimStart('﻿'));
            var expectedRows = new List<string>();
            foreach (EvaluationEvent item in events)
                expectedRows.Add($"{session};{item.Task};{item.Id};{item.Variable};{ResultText.Number(item.Value, "0.00")};{item.Failures};{(item.HintUsed ? "Sí" : "No")};{(item.Omitted ? "Sí" : "No")}");
            foreach (KeyValuePair<EvaluationVariable, double> variable in report.Variables)
                expectedRows.Add($"{session};;;{variable.Key};{ResultText.Number(variable.Value, "0.00")};;;");
            expectedRows.Add($"{session};;;ICO;{ResultText.Number(report.Index, "0.00")};;;");
            CollectionAssert.AreEqual(expectedRows, rows.Skip(1).ToArray(), "Contenido del CSV");

            string[] moved = _environment.MoveOwnFilesToEvidence();
            Debug.Log("R5 evidencias: " + string.Join(" | ", moved));
        }
    }
}
#endif
