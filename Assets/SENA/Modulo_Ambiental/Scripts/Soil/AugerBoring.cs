using System;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>
    /// Perforación con el barreno, sin Unity: baja solo al girarlo derecho en el sentido del reloj, y solo cuenta el avance
    /// neto (lo que se desenrosca hay que recuperarlo). Inclinado no avanza y avisa una vez por cada vez que se inclina; para
    /// contar como derecho otra vez hay que bajar unos grados del límite, así el temblor de la mano no cuenta dos veces.
    /// </summary>
    public sealed class AugerBoring
    {
        /// <summary>Grados por debajo del límite que hay que enderezarlo para que vuelva a contar como derecho.</summary>
        public const float StraightenMargin = 3f;

        private readonly float _depth;
        private readonly float _turnDegrees;
        private readonly float _maxTilt;
        private float _net;
        private float _best;

        /// <param name="depth">Metros hasta la marca roja.</param>
        /// <param name="turnDegrees">Grados de giro que hacen falta para llegar a la marca.</param>
        /// <param name="maxTilt">Grados de inclinación desde la vertical que todavía cuentan como derecho.</param>
        public AugerBoring(float depth, float turnDegrees, float maxTilt)
        {
            _depth = Mathf.Max(0.01f, depth);
            _turnDegrees = Mathf.Max(1f, turnDegrees);
            _maxTilt = Mathf.Max(0f, maxTilt);
        }

        public float Progress { get; private set; }
        public float Depth => Progress * _depth;
        /// <summary>Lo girado que ya cuenta: sirve para mostrar el giro del barreno.</summary>
        public float TurnedDegrees => Progress * _turnDegrees;
        public bool IsTilted { get; private set; }
        public bool IsReached { get; private set; }

        public event Action Tilted;
        public event Action Reached;

        /// <summary>Un giro de la mano, en grados (positivo en el sentido del reloj, visto desde arriba). Devuelve si avanzó.</summary>
        public bool Turn(float degrees, float tilt)
        {
            if (IsReached) return false;
            if (IsTilted)
            {
                if (tilt > _maxTilt - StraightenMargin) return false;
                IsTilted = false;
            }
            else if (tilt > _maxTilt)
            {
                IsTilted = true;
                Tilted?.Invoke();
                return false;
            }
            _net += degrees;
            if (_net <= _best) return false;
            _best = _net;
            Progress = Mathf.Min(1f, _best / _turnDegrees);
            if (Progress >= 1f) Reach();
            return true;
        }

        /// <summary>Con la asistencia: el gesto vale como girarlo derecho hasta la marca.</summary>
        public void Finish()
        {
            if (IsReached) return;
            Progress = 1f;
            Reach();
        }

        /// <summary>
        /// Grados que se inclina el barreno cuando las manos se corren <paramref name="lean"/> metros a un lado. El margen es
        /// lo que la mano se mueve sin querer al girar la muñeca; la palanca, la distancia del mango a la punta.
        /// </summary>
        public static float TiltOf(float lean, float deadZone, float lever) =>
            Mathf.Atan2(Mathf.Max(0f, lean - deadZone), Mathf.Max(0.1f, lever)) * Mathf.Rad2Deg;

        private void Reach()
        {
            IsReached = true;
            IsTilted = false;
            Reached?.Invoke();
        }
    }
}
