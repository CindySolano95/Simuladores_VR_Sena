using System.Collections.Generic;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Lo que se recuerda de la persona mientras cambia de escena. No contiene datos personales.</summary>
    public static class VisitSession
    {
        private static readonly HashSet<string> Completed = new HashSet<string>();
        private static string _code;

        /// <summary>Código interno del aspirante. Es de prueba mientras no llegue desde la tableta.</summary>
        public static string Code => _code ??= $"A-{Random.Range(0, 10000):0000}";

        public static bool InductionDone { get; set; }

        /// <summary>Ajuste de altura calibrado por la persona; vacío si no ha calibrado.</summary>
        public static float? HeightOffset { get; set; }

        /// <summary>
        /// Hacia qué lado del cuarto trabaja la persona, en grados desde el frente del visor; vacío si aún no se sabe.
        /// </summary>
        public static float? RealFront { get; set; }

        /// <summary>
        /// Esta persona necesita completar los gestos con el rayo y el gatillo. Cada módulo decide si lo ofrece.
        /// </summary>
        public static bool AssistanceRequested { get; set; }

        public static bool HasCompletedModules => Completed.Count > 0;
        public static void Complete(string moduleCode) => Completed.Add(moduleCode);
        public static bool IsCompleted(string moduleCode) => Completed.Contains(moduleCode);

        /// <summary>Deja todo listo para la siguiente persona.</summary>
        public static void Reset()
        {
            Completed.Clear();
            _code = null;
            InductionDone = false;
            HeightOffset = null;
            RealFront = null;
            AssistanceRequested = false;
        }
    }
}
