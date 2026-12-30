using System;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>
    /// Sostener sin agarrar: con la asistencia, mientras se sostiene el gatillo sobre el destino, cuenta como apretar lo que
    /// a mano se aprieta (el gatillo de la lanza, el bulto inclinado). Solo revisa los cuadros mientras se sostiene.
    /// El destino debe durar más que cualquier sostenida: el rayo pide soltar al completar un gesto.
    /// </summary>
    public sealed class AssistedHold : MonoBehaviour
    {
        [SerializeField] private AssistTarget target;

        private readonly HoldTracker _tracker = new HoldTracker();

        public AssistTarget Target => target;
        public bool IsHeld => _tracker.IsHeld;

        public event Action<AssistedHold> Pressed;
        /// <summary>Segundos sostenidos en este cuadro.</summary>
        public event Action<AssistedHold, float> Held;
        public event Action<AssistedHold> Released;

        private void Awake()
        {
            _tracker.Pressed += OnPressed;
            _tracker.Held += OnHeld;
            _tracker.Released += OnReleased;
            target.Worked += OnWorked;
            target.Completed += OnCompleted;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (target == null) return;
            target.Worked -= OnWorked;
            target.Completed -= OnCompleted;
        }

        private void OnWorked(AssistTarget _, float portion) => _tracker.Work(portion * target.Seconds, Time.frameCount);

        // Sostener no se completa: se sostiene lo que haga falta.
        private static void OnCompleted(AssistTarget completed) => completed.Restart();

        private void LateUpdate() => _tracker.EndFrame(Time.frameCount);

        private void OnDisable() => _tracker.Release();

        /// <summary>Lo da por soltado, como si la persona soltara el gatillo.</summary>
        public void Release() => _tracker.Release();

        private void OnPressed()
        {
            enabled = true;
            Pressed?.Invoke(this);
        }

        private void OnHeld(float seconds) => Held?.Invoke(this, seconds);

        private void OnReleased()
        {
            enabled = false;
            Released?.Invoke(this);
        }
    }
}
