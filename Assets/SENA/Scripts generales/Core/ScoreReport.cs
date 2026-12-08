using System.Collections.Generic;

namespace Sena.Core
{
    /// <summary>Resultado de un módulo. Todos los porcentajes van de 0 a 100 sin redondear.</summary>
    public sealed class ScoreReport
    {
        public ScoreReport(IReadOnlyDictionary<EvaluationVariable, double> variables,
            double basic, double cognitive, double learning, double index, AffinityLevel level)
        {
            Variables = variables;
            Basic = basic;
            Cognitive = cognitive;
            Learning = learning;
            Index = index;
            Level = level;
        }

        public IReadOnlyDictionary<EvaluationVariable, double> Variables { get; }
        public double Basic { get; }
        public double Cognitive { get; }
        public double Learning { get; }
        public double Index { get; }
        public AffinityLevel Level { get; }
    }
}
