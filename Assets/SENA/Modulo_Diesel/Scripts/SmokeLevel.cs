using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>
    /// Cuánto hollín lleva el humo del escape: 0 es el humo normal y 1, el negro denso.
    /// Sube rápido cuando aparece el hollín y baja despacio al despejarse.
    /// </summary>
    public sealed class SmokeLevel
    {
        private readonly float _riseSeconds;
        private readonly float _clearSeconds;
        private float _target;

        public SmokeLevel(float riseSeconds, float clearSeconds)
        {
            _riseSeconds = Mathf.Max(0f, riseSeconds);
            _clearSeconds = Mathf.Max(0f, clearSeconds);
        }

        public float Value { get; private set; }

        /// <summary>Verdadero cuando ya llegó a su nivel y no hay nada que avanzar.</summary>
        public bool IsSettled => Mathf.Approximately(Value, _target);

        public void Thicken() => _target = 1f;

        public void Clear() => _target = 0f;

        public void Reset() => Value = _target = 0f;

        public void Tick(float deltaSeconds)
        {
            float seconds = _target > Value ? _riseSeconds : _clearSeconds;
            Value = seconds <= 0f ? _target : Mathf.MoveTowards(Value, _target, deltaSeconds / seconds);
        }
    }
}
