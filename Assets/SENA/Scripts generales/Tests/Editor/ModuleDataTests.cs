using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Sena.Core;
using Sena.Runtime;
using UnityEditor;

namespace Sena.Tests.Editor
{
    /// <summary>
    /// Valida los datos de todos los módulos en Assets/SENA/DATA. Un módulo nuevo queda cubierto
    /// al crear sus tareas, sin escribir pruebas adicionales.
    /// </summary>
    public sealed class ModuleDataTests
    {
        private const string DataFolder = "Assets/SENA/DATA";

        /// <summary>Variables que deben tener eventos configurados. Presión la agrega el flujo; Corrección y Transferencia se derivan de los errores.</summary>
        private static readonly EvaluationVariable[] Configured =
        {
            EvaluationVariable.Preparation, EvaluationVariable.Protocol, EvaluationVariable.Recording,
            EvaluationVariable.Interpretation, EvaluationVariable.Anomalies, EvaluationVariable.Closure
        };

        private static List<(string path, TaskDefinition task)> Tasks() =>
            AssetDatabase.FindAssets("t:TaskDefinition", new[] { DataFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(path => (path, AssetDatabase.LoadAssetAtPath<TaskDefinition>(path)))
                .ToList();

        private static RulesAsset LoadRules()
        {
            RulesAsset rules = AssetDatabase.LoadAssetAtPath<RulesAsset>(DataFolder + "/Comun/Reglas.asset");
            Assert.IsNotNull(rules, "Falta Reglas.asset");
            return rules;
        }

        [Test]
        public void HayTareasConfiguradas() => Assert.IsNotEmpty(Tasks(), "No se encontraron tareas en " + DataFolder);

        // Falla si dos eventos comparten id: EvaluationLedger.Add lanzaría una excepción al iniciar el módulo.
        [Test]
        public void IdsDeEventos_SonUnicosYValidos()
        {
            var problems = new List<string>();
            var seen = new Dictionary<string, string>();
            foreach ((string path, TaskDefinition task) in Tasks())
            foreach (EventDefinition item in task.events)
            {
                if (string.IsNullOrEmpty(item.id) || !SceneAudit.EventId.IsMatch(item.id))
                    problems.Add($"{path}: id inválido «{item.id}»");
                else if (seen.TryGetValue(item.id, out string other))
                    problems.Add($"{item.id} repetido en {path} y {other}");
                else
                    seen[item.id] = path;
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        // Falla si un evento apunta a un renglón que no existe: ese paso nunca se marcaría en el tablero.
        [Test]
        public void PasosDeEventos_ExistenEnLaLista()
        {
            var problems = new List<string>();
            foreach ((string path, TaskDefinition task) in Tasks())
            foreach (EventDefinition item in task.events)
                if (item.step < -1 || item.step >= task.steps.Count)
                    problems.Add($"{path}: {item.id} usa el paso {item.step} y la lista tiene {task.steps.Count}");
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        // Falla si a un módulo le falta una variable: ScoreCalculator la calcularía como 0 sin avisar (defecto D4).
        [Test]
        public void CadaModulo_TieneEventosEnLasVariablesConfigurables()
        {
            var problems = new List<string>();
            foreach (IGrouping<string, TaskDefinition> module in Tasks().GroupBy(t => Path.GetDirectoryName(t.path), t => t.task))
            {
                var used = new HashSet<EvaluationVariable>(module.SelectMany(t => t.events).Select(e => e.variable));
                foreach (EvaluationVariable variable in Configured)
                    if (!used.Contains(variable)) problems.Add($"{module.Key}: sin eventos de {variable}");
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        // Falla si la rúbrica común pierde coherencia: pesos que no suman 1 o niveles invertidos.
        [Test]
        public void ReglasComunes_SonCoherentes()
        {
            RulesAsset rules = LoadRules();
            EvaluationRules r = rules.evaluation;
            Assert.AreEqual(1.0, r.basicWeight + r.cognitiveWeight + r.learningWeight, 1e-9, "Los pesos deben sumar 1");
            Assert.Less(r.correctedValue, r.correctValue);
            Assert.Less(r.mediumFrom, r.highFrom);
            Assert.Less(rules.hintAfterSeconds, rules.repeatHintAfterSeconds);
        }

        // Línea base aprobada por el SENA (Desarrollo 3, 4 y 5) y pistas a 30 y 45 s. Cambiarla exige aprobación.
        [Test]
        public void ReglasComunes_ValoresAprobados()
        {
            RulesAsset rules = LoadRules();
            EvaluationRules r = rules.evaluation;
            Assert.AreEqual(1.0, r.correctValue, 1e-9);
            Assert.AreEqual(0.7, r.correctedValue, 1e-9);
            Assert.AreEqual(0.05, r.penaltyPerSecond, 1e-9);
            Assert.AreEqual(20, r.overtimeLimitSeconds);
            Assert.AreEqual(0.45, r.basicWeight, 1e-9);
            Assert.AreEqual(0.35, r.cognitiveWeight, 1e-9);
            Assert.AreEqual(0.20, r.learningWeight, 1e-9);
            Assert.AreEqual(80.0, r.highFrom, 1e-9);
            Assert.AreEqual(60.0, r.mediumFrom, 1e-9);
            Assert.AreEqual(30f, rules.hintAfterSeconds, "Primera pista");
            Assert.AreEqual(45f, rules.repeatHintAfterSeconds, "Segunda pista");
        }
    }
}
