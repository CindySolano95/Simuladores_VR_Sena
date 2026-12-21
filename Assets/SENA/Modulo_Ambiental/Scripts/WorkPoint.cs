using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>Cómo se usa un punto de trabajo; de esto depende dónde puede quedar.</summary>
    public enum WorkArea
    {
        /// <summary>Lo que se hace con las manos y mirando al frente.</summary>
        Main,
        /// <summary>Lo que se alcanza con la mano girando la cabeza.</summary>
        Support,
        /// <summary>Lo que se elige con el rayo, sin tocarlo.</summary>
        Pointed
    }

    /// <summary>Lugar reservado para un objeto o un gesto de la tarea. Las pruebas comprueban que se alcance de pie y sentado.</summary>
    public sealed class WorkPoint : MonoBehaviour
    {
        [SerializeField] private WorkArea area;

        public WorkArea Area => area;
    }
}
