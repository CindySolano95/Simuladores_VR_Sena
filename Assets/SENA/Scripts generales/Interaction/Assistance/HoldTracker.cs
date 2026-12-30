using System;

namespace Sena.Interaction
{
    /// <summary>
    /// Lo que se sostiene con el rayo, sin Unity: el primer cuadro con trabajo es apretar, cada cuadro entrega lo sostenido
    /// y el primer cuadro sin trabajo es soltar. El rayo no avisa al soltar el gatillo; deja de trabajar.
    /// </summary>
    public sealed class HoldTracker
    {
        private int _lastFrame = -1;

        public bool IsHeld { get; private set; }

        public event Action Pressed;
        /// <summary>Segundos sostenidos en este cuadro.</summary>
        public event Action<float> Held;
        public event Action Released;

        public void Work(float seconds, int frame)
        {
            _lastFrame = frame;
            if (!IsHeld)
            {
                IsHeld = true;
                Pressed?.Invoke();
            }
            Held?.Invoke(seconds);
        }

        /// <summary>Al cerrar un cuadro: si en él no se trabajó, se soltó.</summary>
        public void EndFrame(int frame)
        {
            if (IsHeld && frame != _lastFrame) Release();
        }

        public void Release()
        {
            if (!IsHeld) return;
            IsHeld = false;
            Released?.Invoke();
        }
    }
}
