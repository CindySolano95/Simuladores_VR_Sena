using System;
using System.Collections;
using Autohand;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>
    /// Rosca que se aprieta girando la muñeca en el sentido del reloj. Se puede soltar y volver a tomar:
    /// el avance se conserva. Su eje Y sale de la rosca.
    /// </summary>
    [RequireComponent(typeof(GripPoint))]
    public sealed class TwistRing : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [Tooltip("Rótulo y estela que muestran qué girar y hacia dónde. Se ocultan al terminar.")]
        [SerializeField] private GameObject guide;

        private GripPoint _grip;
        private float _turned;

        public event Action Completed;

        public float RequiredDegrees { get; set; } = 60f;
        public bool IsComplete { get; private set; }

        private void Awake()
        {
            _grip = GetComponent<GripPoint>();
            _grip.Gripped += OnGripped;
            _grip.Released += StopAllCoroutines;
        }

        private void OnDestroy()
        {
            _grip.Gripped -= OnGripped;
            _grip.Released -= StopAllCoroutines;
        }

        private void OnGripped(Hand hand) => StartCoroutine(Follow(hand.transform));

        private IEnumerator Follow(Transform hand)
        {
            Quaternion last = hand.rotation;
            float net = 0f, best = 0f;
            while (!IsComplete)
            {
                yield return null;
                net += Twist(last, hand.rotation, transform.up);
                last = hand.rotation;
                // Solo cuenta el avance neto: el temblor de la mano no aprieta la rosca.
                if (net <= best) continue;
                Turn(net - best);
                best = net;
            }
        }

        private void Turn(float degrees)
        {
            _turned += degrees;
            visual.Rotate(0f, degrees, 0f, Space.Self);
            if (_turned < RequiredDegrees) return;
            IsComplete = true;
            guide.SetActive(false);
            Completed?.Invoke();
        }

        /// <summary>Grados girados alrededor del eje; positivo en el sentido del reloj al mirar la rosca de frente.</summary>
        private static float Twist(Quaternion from, Quaternion to, Vector3 axis)
        {
            (to * Quaternion.Inverse(from)).ToAngleAxis(out float angle, out Vector3 around);
            if (angle > 180f) angle -= 360f;
            return Mathf.Approximately(angle, 0f) ? 0f : angle * Vector3.Dot(around, axis);
        }
    }
}
