using System;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    public enum BottlePhase { Closed, Open, Filled, Sealed }

    public enum CapResult { Ignored, Sealed, Bubbles }

    /// <summary>
    /// El frasco ámbar, sin Unity: se destapa, entra al agua boca abajo, se llena con la boca contra la corriente y se tapa
    /// bajo el agua. Tapado fuera del agua quedan burbujas: se vacía y hay que llenarlo otra vez.
    /// </summary>
    public sealed class BottleSampling
    {
        private readonly float _fillSeconds;
        private readonly float _facing;
        private bool _wasUnder;

        /// <param name="facing">Coseno mínimo entre la boca y la dirección pedida: 0,5 deja 60° de margen.</param>
        public BottleSampling(float fillSeconds, float facing = 0.5f)
        {
            _fillSeconds = Mathf.Max(0.01f, fillSeconds);
            _facing = facing;
        }

        public BottlePhase Phase { get; private set; } = BottlePhase.Closed;
        /// <summary>Cuánto lleva llenándose, de 0 a 1.</summary>
        public float Progress { get; private set; }

        /// <summary>Entró al agua con la boca hacia arriba: recoge la película de la superficie.</summary>
        public event Action WrongEntry;
        public event Action Filled;

        public bool Uncap()
        {
            if (Phase != BottlePhase.Closed) return false;
            Phase = BottlePhase.Open;
            return true;
        }

        /// <param name="mouth">Hacia dónde mira la boca, en el mundo.</param>
        /// <param name="upstream">De dónde viene el agua, en el mundo.</param>
        public void Tick(float deltaTime, bool underwater, Vector3 mouth, Vector3 upstream)
        {
            bool entered = underwater && !_wasUnder;
            _wasUnder = underwater;
            if (Phase != BottlePhase.Open) return;

            if (!underwater)
            {
                Progress = 0f;
                return;
            }
            if (entered && Vector3.Dot(mouth.normalized, Vector3.down) < _facing) WrongEntry?.Invoke();
            if (Vector3.Dot(mouth.normalized, upstream.normalized) < _facing) return;

            Progress = Mathf.Min(1f, Progress + deltaTime / _fillSeconds);
            if (Progress < 1f) return;
            Phase = BottlePhase.Filled;
            Filled?.Invoke();
        }

        public CapResult Cap(bool underwater)
        {
            if (Phase != BottlePhase.Filled) return CapResult.Ignored;
            if (underwater)
            {
                Phase = BottlePhase.Sealed;
                return CapResult.Sealed;
            }
            Phase = BottlePhase.Open;
            Progress = 0f;
            return CapResult.Bubbles;
        }
    }
}
