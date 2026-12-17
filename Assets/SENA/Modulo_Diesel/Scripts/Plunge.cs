using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>Bajada que se repite, para mostrar que la herramienta encaja llegando desde arriba.</summary>
    public sealed class Plunge : MonoBehaviour
    {
        [SerializeField, Min(0.001f)] private float height = 0.05f;
        [SerializeField, Min(0.1f)] private float lowerSeconds = 0.8f;
        [Tooltip("Tiempo abajo, encajada, antes de volver a mostrar la bajada.")]
        [SerializeField, Min(0f)] private float restSeconds = 1.2f;

        private float _start;

        private void OnEnable() => _start = Time.time;

        private void Update()
        {
            float lowered = Mathf.Repeat(Time.time - _start, lowerSeconds + restSeconds) / lowerSeconds;
            transform.localPosition = Vector3.up * (height * (1f - Mathf.SmoothStep(0f, 1f, lowered)));
        }
    }
}
