using System;

namespace Sena.Core
{
    /// <summary>
    /// Azar reproducible a partir de una semilla. No usa <c>UnityEngine.Random</c> ni <c>System.Random</c>:
    /// el algoritmo (SplitMix64) es propio y fijo, para que una semilla registrada reproduzca la misma
    /// sesión en el Editor, en el visor y después de actualizar Unity.
    /// Cada instancia tiene su propio estado; no se comparte entre hilos.
    /// </summary>
    public sealed class SeededRandom
    {
        private ulong _state;

        public SeededRandom(int seed)
        {
            Seed = seed;
            _state = unchecked((uint)seed);
        }

        /// <summary>Semilla con la que se creó; es lo que se registra para reproducir la sesión.</summary>
        public int Seed { get; }

        /// <summary>Siguiente valor de 64 bits de la secuencia.</summary>
        public ulong NextUInt64()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                ulong z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        /// <summary>Entero en [0, <paramref name="maxExclusive"/>), sin sesgo hacia ningún valor.</summary>
        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0) throw new ArgumentOutOfRangeException(nameof(maxExclusive), "Debe ser mayor que cero.");
            return (int)Below((ulong)maxExclusive);
        }

        /// <summary>Entero en [<paramref name="minInclusive"/>, <paramref name="maxExclusive"/>).</summary>
        public int Next(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "Debe ser mayor que el mínimo.");
            ulong span = (ulong)((long)maxExclusive - minInclusive);
            return (int)(minInclusive + (long)Below(span));
        }

        /// <summary>Real en [0, 1).</summary>
        public double NextDouble() => (NextUInt64() >> 11) * (1.0 / (1UL << 53));

        /// <summary>
        /// Semilla propia de un flujo (por ejemplo, una tarea) a partir de la semilla de la sesión.
        /// Así, cambiar el catálogo de una tarea no altera lo que se elige en las demás.
        /// </summary>
        public static int Derive(int seed, string stream)
        {
            if (string.IsNullOrWhiteSpace(stream)) throw new ArgumentException("El flujo necesita un nombre.", nameof(stream));
            unchecked
            {
                // FNV-1a de 64 bits: estable entre ejecuciones, a diferencia de string.GetHashCode.
                ulong hash = 14695981039346656037UL;
                foreach (char c in stream)
                {
                    hash ^= c;
                    hash *= 1099511628211UL;
                }
                var mixer = new SeededRandom(seed);
                mixer._state ^= hash;
                return (int)mixer.NextUInt64();
            }
        }

        /// <summary>Entero uniforme en [0, bound): descarta los valores que sesgarían el módulo.</summary>
        private ulong Below(ulong bound)
        {
            ulong threshold = unchecked(0UL - bound) % bound;
            ulong value;
            do value = NextUInt64(); while (value < threshold);
            return value % bound;
        }

        /// <summary>Semilla nueva para cada ejecución, de modo que dos ejecuciones no coincidan.</summary>
        public static int NewSeed() => BitConverter.ToInt32(Guid.NewGuid().ToByteArray(), 0);
    }
}
