using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Sena.Core;

namespace Sena.Runtime
{
    /// <summary>Redacta el resultado en lenguaje positivo.</summary>
    public static class ResultText
    {
        private static readonly Dictionary<EvaluationVariable, string> Names = new Dictionary<EvaluationVariable, string>
        {
            { EvaluationVariable.Preparation, "preparar tus herramientas" },
            { EvaluationVariable.Protocol, "seguir los pasos con seguridad" },
            { EvaluationVariable.Recording, "registrar la información" },
            { EvaluationVariable.Interpretation, "interpretar lo que observas" },
            { EvaluationVariable.Anomalies, "detectar y resolver fallas" },
            { EvaluationVariable.Pressure, "organizar tu tiempo" },
            { EvaluationVariable.Correction, "ajustar lo que haces en el momento" },
            { EvaluationVariable.Transfer, "aplicar lo aprendido en otra tarea" },
            { EvaluationVariable.Closure, "dejar todo limpio y en orden" }
        };

        /// <summary>Número con coma decimal, sin depender del idioma instalado en el visor.</summary>
        public static string Number(double value, string format = "0.0") =>
            value.ToString(format, CultureInfo.InvariantCulture).Replace('.', ',');

        public static string LevelName(AffinityLevel level)
        {
            switch (level)
            {
                case AffinityLevel.High: return "Afinidad alta";
                case AffinityLevel.Medium: return "Afinidad media";
                default: return "Requiere fortalecimiento";
            }
        }

        public static string Strength(ScoreReport report) =>
            $"Te destacas en {Names[report.Variables.OrderByDescending(v => v.Value).First().Key]}.";

        /// <summary>Hasta dos oportunidades, empezando por la que más puede crecer.</summary>
        public static string Growth(ScoreReport report)
        {
            string[] items = report.Variables.Where(v => v.Value < 100.0).OrderBy(v => v.Value).Take(2)
                .Select(v => "· " + char.ToUpperInvariant(Names[v.Key][0]) + Names[v.Key].Substring(1)).ToArray();
            return items.Length > 0 ? string.Join("\n", items) : "· Sigue practicando con nuevos retos";
        }
    }
}
