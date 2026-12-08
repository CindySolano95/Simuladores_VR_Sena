using System;

namespace Sena.Core
{
    /// <summary>Valores de la rúbrica. Se leen desde los datos; aquí solo están los aprobados por defecto.</summary>
    [Serializable]
    public sealed class EvaluationRules
    {
        public double correctValue = 1.0;
        public double correctedValue = 0.7;
        public double penaltyPerSecond = 0.05;
        public int overtimeLimitSeconds = 20;
        public double basicWeight = 0.45;
        public double cognitiveWeight = 0.35;
        public double learningWeight = 0.20;
        public double highFrom = 80.0;
        public double mediumFrom = 60.0;

        /// <summary>1,0 dentro de la meta; pierde un valor fijo por cada segundo completo adicional.</summary>
        public double TimeValue(double elapsedSeconds, double goalSeconds)
        {
            double late = Math.Floor(Math.Max(0.0, elapsedSeconds - goalSeconds));
            return late >= overtimeLimitSeconds ? 0.0 : Math.Max(0.0, correctValue - late * penaltyPerSecond);
        }

        public AffinityLevel LevelFor(double index)
        {
            if (index >= highFrom) return AffinityLevel.High;
            return index >= mediumFrom ? AffinityLevel.Medium : AffinityLevel.NeedsStrengthening;
        }
    }
}
