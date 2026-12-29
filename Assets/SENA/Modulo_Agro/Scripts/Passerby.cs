using System;
using Sena.Interaction;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Sena.Modulo.Agro
{
    /// <summary>
    /// Alguien entra al surco por el costado mientras se aplica: una persona o el perro, al azar. Camina hasta quedar
    /// frente a la boquilla, se detiene y vuelve por donde llegó. Fuera del evento no se ve.
    /// </summary>
    public sealed class Passerby : TimedInterference
    {
        /// <summary>Parte del evento que tarda en llegar; lo mismo tarda en irse.</summary>
        private const float WalkShare = 0.35f;

        [Serializable]
        public sealed class Walker
        {
            [Tooltip("Copia que se mueve.")]
            public Transform body;
            [Tooltip("Grados que hay que girar el modelo para que su cara quede hacia su eje Z.")]
            public float yawOffset;
            public Animator animator;
            [Tooltip("Parámetro booleano de caminar; vacío si la animación de caminar va siempre y se detiene con la velocidad.")]
            public string walkFlag;
        }

        [SerializeField] private Walker[] walkers = Array.Empty<Walker>();
        [Tooltip("Por donde entra, al costado del surco.")]
        [SerializeField] private Transform from;
        [Tooltip("Donde se detiene, frente a la boquilla.")]
        [SerializeField] private Transform to;

        private Walker _walker;
        private bool _walking;

        protected override void OnIdle()
        {
            foreach (Walker walker in walkers) walker.body.gameObject.SetActive(false);
            _walker = null;
        }

        protected override void OnPlay()
        {
            OnIdle();
            _walker = walkers[Random.Range(0, walkers.Length)];
            _walker.body.gameObject.SetActive(true);
            _walking = false;
        }

        protected override void Animate(float progress)
        {
            if (_walker == null) return;
            bool arriving = progress < WalkShare;
            bool leaving = progress > 1f - WalkShare;
            float along = arriving ? progress / WalkShare : leaving ? (1f - progress) / WalkShare : 1f;
            _walker.body.position = Vector3.Lerp(from.position, to.position, Mathf.SmoothStep(0f, 1f, along));
            Vector3 heading = (leaving ? from.position - to.position : to.position - from.position);
            heading.y = 0f;
            if (heading.sqrMagnitude > 1e-4f)
            {
                _walker.body.rotation = Quaternion.LookRotation(heading, Vector3.up) * Quaternion.Euler(0f, _walker.yawOffset, 0f);
            }
            SetWalking(arriving || leaving);
        }

        protected override void OnPaused(bool paused)
        {
            if (_walker?.animator == null) return;
            bool moving = _walking || !string.IsNullOrEmpty(_walker.walkFlag);
            _walker.animator.speed = !paused && moving ? 1f : 0f;
        }

        private void SetWalking(bool walking)
        {
            if (walking == _walking || _walker.animator == null) return;
            _walking = walking;
            if (string.IsNullOrEmpty(_walker.walkFlag)) _walker.animator.speed = walking ? 1f : 0f;
            else _walker.animator.SetBool(_walker.walkFlag, walking);
        }
    }
}
