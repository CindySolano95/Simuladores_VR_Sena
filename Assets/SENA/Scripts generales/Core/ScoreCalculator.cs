using System;
using System.Collections.Generic;
using System.Linq;

namespace Sena.Core
{
    /// <summary>Calcula las nueve variables, las tres dimensiones y el índice de compatibilidad (ICO).</summary>
    public static class ScoreCalculator
    {
        public static ScoreReport Calculate(IReadOnlyList<EvaluationEvent> events, EvaluationRules rules)
        {
            var variables = new Dictionary<EvaluationVariable, double>();
            foreach (EvaluationVariable variable in Enum.GetValues(typeof(EvaluationVariable)))
                variables[variable] = AverageOf(events, variable);

            variables[EvaluationVariable.Correction] = Correction(events);
            variables[EvaluationVariable.Transfer] = Transfer(events);

            double basic = Mean(variables, EvaluationVariable.Preparation, EvaluationVariable.Protocol, EvaluationVariable.Recording);
            double cognitive = Mean(variables, EvaluationVariable.Interpretation, EvaluationVariable.Anomalies, EvaluationVariable.Pressure);
            double learning = Mean(variables, EvaluationVariable.Correction, EvaluationVariable.Transfer, EvaluationVariable.Closure);
            double index = IndexOf(basic, cognitive, learning, rules);
            return new ScoreReport(variables, basic, cognitive, learning, index, rules.LevelFor(index));
        }

        public static double IndexOf(double basic, double cognitive, double learning, EvaluationRules rules)
        {
            double index = basic * rules.basicWeight + cognitive * rules.cognitiveWeight + learning * rules.learningWeight;
            // Elimina el residuo binario para que 80 exacto no quede en 79,999…
            return Math.Round(index, 9);
        }

        private static double AverageOf(IReadOnlyList<EvaluationEvent> events, EvaluationVariable variable)
        {
            List<EvaluationEvent> items = events.Where(e => e.Variable == variable).ToList();
            return items.Count == 0 ? 0.0 : items.Average(e => e.Value) * 100.0;
        }

        private static double Correction(IReadOnlyList<EvaluationEvent> events)
        {
            List<double> errors = events.Where(e => e.IsError)
                .GroupBy(e => e.ActionKey)
                .Select(action => action.Min(e => e.Value))
                .ToList();
            return errors.Count == 0 ? 100.0 : errors.Average() * 100.0;
        }

        /// <summary>1 − tipos repetidos / tipos que alguna tarea posterior permitía repetir.</summary>
        private static double Transfer(IReadOnlyList<EvaluationEvent> events)
        {
            int susceptible = 0;
            int repeated = 0;
            foreach (IGrouping<ErrorType, EvaluationEvent> type in events.Where(e => e.IsError).GroupBy(e => e.ErrorType))
            {
                int firstTask = type.Min(e => e.Task);
                if (!events.Any(e => e.ErrorType == type.Key && e.Task > firstTask)) continue;
                susceptible++;
                if (type.Any(e => e.Task > firstTask)) repeated++;
            }
            return susceptible == 0 ? 100.0 : (1.0 - (double)repeated / susceptible) * 100.0;
        }

        private static double Mean(IReadOnlyDictionary<EvaluationVariable, double> values, params EvaluationVariable[] keys) =>
            keys.Average(key => values[key]);
    }
}
