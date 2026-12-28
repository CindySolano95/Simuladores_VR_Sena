using System;
using UnityEngine;

namespace SenaAmbiental
{
    /// <summary>
    /// Pasada de un vehículo por una vía recta, medida desde donde el diseñador lo dejó en la escena:
    /// entra por un extremo lejano, avanza hacia donde mira su cabina, sale por el otro y vuelve tras una pausa.
    /// </summary>
    [Serializable]
    public sealed class TruckRoute
    {
        [Tooltip("Hacia dónde avanza, en el mundo. Debe ser hacia donde mira la cabina.")]
        public Vector3 direction = Vector3.right;
        [Tooltip("Dónde entra, en metros desde la posición del vehículo en la escena (negativo: detrás).")]
        public float startOffset = -195f;
        [Tooltip("Metros recorridos: que entre y salga lejos de todos los puestos.")]
        public float length = 320f;
        [Min(0.1f)] public float speed = 9f;
        [Tooltip("Segundos entre el comienzo de una pasada y el de la siguiente.")]
        public float period = 50f;

        private Vector3 Heading => direction.sqrMagnitude > 0f ? direction.normalized : Vector3.right;
        private float Duration => length / Mathf.Max(speed, 0.1f);

        public Vector3 Start(Vector3 origin) => origin + Heading * startOffset;
        public Vector3 End(Vector3 origin) => Start(origin) + Heading * length;

        /// <summary>Dónde va el vehículo en ese momento; falso si está fuera de la vía (entre pasadas).</summary>
        public bool TryPosition(Vector3 origin, float clock, out Vector3 position)
        {
            float t = Mathf.Repeat(clock, Mathf.Max(period, Duration));
            position = Vector3.Lerp(Start(origin), End(origin), t / Duration);
            return t <= Duration;
        }
    }
}
