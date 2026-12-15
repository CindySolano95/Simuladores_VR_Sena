using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Sena.Core
{
    /// <summary>
    /// Anomalías autorizadas de una tarea, tal como las define el guion. Se configura en datos.
    /// Reglas del SENA (respuesta 6 de Desarrollo; anexo técnico, §8): solo variantes aprobadas, el mismo número
    /// por ejecución y, en las tareas de gestión de presión, al menos una garantizada.
    /// </summary>
    [Serializable]
    public sealed class AnomalyCatalog
    {
        /// <summary>Identificadores estables de las variantes aprobadas para la tarea.</summary>
        public string[] variants = Array.Empty<string>();

        /// <summary>Cuántas variantes distintas se presentan en cada ejecución. Cero desactiva las anomalías de la tarea.</summary>
        public int perRun;

        /// <summary>La tarea exige al menos una anomalía (gestión de presión); impide desactivarla por configuración.</summary>
        public bool required;

        /// <summary>Motivos por los que la configuración no se puede usar; vacío si es válida.</summary>
        public IReadOnlyList<string> Problems()
        {
            var problems = new List<string>();
            if (variants == null)
            {
                problems.Add("El catálogo no tiene lista de variantes.");
                return problems;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < variants.Length; i++)
            {
                string id = variants[i];
                if (string.IsNullOrWhiteSpace(id)) problems.Add($"La variante {i + 1} no tiene identificador.");
                else if (!seen.Add(id)) problems.Add($"La variante «{id}» está repetida.");
            }

            if (perRun < 0) problems.Add($"La cantidad por ejecución ({perRun}) no puede ser negativa.");
            if (perRun > variants.Length)
                problems.Add($"Se piden {perRun} anomalías por ejecución, pero el catálogo solo tiene {variants.Length}.");
            if (required && perRun < 1) problems.Add("La tarea exige al menos una anomalía por ejecución.");
            return problems;
        }
    }

    /// <summary>Anomalías elegidas para una ejecución, con lo necesario para registrarlas y reproducirlas.</summary>
    public sealed class AnomalyDraw
    {
        internal AnomalyDraw(int seed, IList<string> variants, bool repeatsPrevious)
        {
            Seed = seed;
            Variants = new ReadOnlyCollection<string>(variants);
            RepeatsPrevious = repeatsPrevious;
        }

        /// <summary>
        /// Semilla con la que se eligió. La misma semilla, el mismo catálogo y la misma selección anterior dan la misma
        /// selección; para reproducir una ejecución hay que registrar también la anterior que se pasó a <c>Draw</c>.
        /// </summary>
        public int Seed { get; }

        /// <summary>Variantes en el orden en que se presentan.</summary>
        public IReadOnlyList<string> Variants { get; }

        /// <summary>Repite la ejecución anterior porque el catálogo no deja otra combinación.</summary>
        public bool RepeatsPrevious { get; }
    }

    /// <summary>
    /// Elige las anomalías de cada ejecución: al azar con semilla, sin ponderaciones, sin repetir variantes
    /// dentro de la ejecución y sin repetir la combinación de la ejecución anterior cuando existe otra posible.
    /// </summary>
    public sealed class AnomalyDeck
    {
        private readonly string[] _variants;
        private readonly int _perRun;

        public AnomalyDeck(AnomalyCatalog catalog)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            IReadOnlyList<string> problems = catalog.Problems();
            if (problems.Count > 0)
                throw new ArgumentException("Catálogo de anomalías inválido: " + string.Join(" ", problems), nameof(catalog));

            _variants = (string[])catalog.variants.Clone();
            _perRun = catalog.perRun;
        }

        /// <param name="seed">Semilla de la tarea en esta ejecución; se registra junto con la selección.</param>
        /// <param name="previous">Variantes de la ejecución anterior del mismo aspirante o del visor, si se conocen.</param>
        public AnomalyDraw Draw(int seed, IReadOnlyList<string> previous = null)
        {
            var random = new SeededRandom(seed);
            bool hasAlternative = _perRun > 0 && _variants.Length > 1;
            string[] chosen = Pick(random);
            while (hasAlternative && SameAs(chosen, previous)) chosen = Pick(random);
            return new AnomalyDraw(seed, chosen, SameAs(chosen, previous));
        }

        /// <summary>Fisher-Yates parcial: cada combinación ordenada es igual de probable.</summary>
        private string[] Pick(SeededRandom random)
        {
            var pool = (string[])_variants.Clone();
            for (int i = 0; i < _perRun; i++)
            {
                int j = random.Next(i, pool.Length);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            var chosen = new string[_perRun];
            Array.Copy(pool, chosen, _perRun);
            return chosen;
        }

        private static bool SameAs(string[] chosen, IReadOnlyList<string> previous)
        {
            if (previous == null || chosen.Length == 0 || previous.Count != chosen.Length) return false;
            for (int i = 0; i < chosen.Length; i++)
                if (!string.Equals(chosen[i], previous[i], StringComparison.Ordinal)) return false;
            return true;
        }
    }
}
