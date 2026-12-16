using System;
using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>Zona del motor que se elige acercando la mano.</summary>
    [RequireComponent(typeof(TouchTarget))]
    public sealed class WorkZone : MonoBehaviour
    {
        // La mano tiene varios colisionadores: sin esta pausa, un solo toque contaría varias veces.
        private const float CooldownSeconds = 1.5f;
        // Si la mano ya estaba ahí cuando apareció la zona, no es una elección.
        private const float AppearSeconds = 0.5f;

        [SerializeField] private bool safe;
        [Tooltip("Por qué no se puede trabajar aquí. Vacío en la zona segura.")]
        [SerializeField, TextArea] private string warning;
        [Tooltip("Solo en la zona segura: la ilumina como zona de trabajo.")]
        [SerializeField] private Highlighter highlight;

        private TouchTarget _touch;
        private float _readyAt;

        public event Action<WorkZone> Reached;

        public bool IsSafe => safe;
        public string Warning => warning;

        private void Awake()
        {
            _touch = GetComponent<TouchTarget>();
            _touch.Touched += OnTouched;
        }

        private void OnEnable() => _readyAt = Time.time + AppearSeconds;

        private void OnDestroy() => _touch.Touched -= OnTouched;

        public void ShowGlow(bool visible)
        {
            if (highlight != null) highlight.Show(visible);
        }

        private void OnTouched()
        {
            if (Time.time < _readyAt) return;
            _readyAt = Time.time + CooldownSeconds;
            Reached?.Invoke(this);
        }
    }
}
