using System;
using System.Collections;
using System.Collections.Generic;
using Autohand;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>
    /// Mango en T del barreno clavado en el suelo. Se toma con una o con las dos manos libres cerrando el agarre cerca de él,
    /// y avisa cuánto giró la muñeca alrededor de la vertical y cuánto se corrieron las manos a un lado desde que lo tomaron.
    /// Solo mira las manos cuadro a cuadro mientras alguna lo sostiene, y solo encendido.
    /// </summary>
    public sealed class AugerHandle : MonoBehaviour
    {
        [SerializeField] private Hand[] hands = Array.Empty<Hand>();
        [Tooltip("Hasta dónde se puede cerrar la mano desde el centro del mango. El travesaño mide 45 cm.")]
        [SerializeField, Min(0.05f)] private float radius = 0.25f;

        private readonly List<Grip> _grips = new List<Grip>();
        private Coroutine _following;

        /// <summary>
        /// Grados que giró la muñeca que más giró en este cuadro (positivo en el sentido del reloj, visto desde arriba) y el
        /// corrimiento horizontal promedio de las manos desde que lo tomaron.
        /// </summary>
        public event Action<float, Vector3> Turned;

        public bool IsHeld => _grips.Count > 0;

        private void OnEnable()
        {
            foreach (Hand hand in hands)
            {
                hand.OnTriggerGrab += OnGrip;
                hand.OnTriggerRelease += OnRelease;
            }
        }

        private void OnDisable()
        {
            foreach (Hand hand in hands)
            {
                if (hand == null) continue;
                hand.OnTriggerGrab -= OnGrip;
                hand.OnTriggerRelease -= OnRelease;
            }
            _grips.Clear();
            // Apagar el componente no detiene sus corrutinas.
            if (_following != null) StopCoroutine(_following);
            _following = null;
        }

        private void OnGrip(Hand hand, Grabbable _)
        {
            if (hand.GetHeld() != null || _grips.Exists(g => g.Hand == hand)) return;
            if (Vector3.Distance(hand.palmTransform.position, transform.position) > radius) return;
            _grips.Add(new Grip(hand, transform.position));
            _following ??= StartCoroutine(Follow());
        }

        private void OnRelease(Hand hand, Grabbable _) => _grips.RemoveAll(g => g.Hand == hand);

        private IEnumerator Follow()
        {
            while (_grips.Count > 0)
            {
                yield return null;
                float twist = 0f;
                Vector3 lean = Vector3.zero;
                for (int i = 0; i < _grips.Count; i++)
                {
                    float turned = _grips[i].Advance();
                    if (Mathf.Abs(turned) > Mathf.Abs(twist)) twist = turned;
                    lean += _grips[i].Lean;
                }
                if (_grips.Count > 0) Turned?.Invoke(twist, lean / _grips.Count);
            }
            _following = null;
        }

        /// <summary>
        /// Cuánto se corrió la palma a un lado, sin contar lo que la lleva el giro: tomado por una punta del travesaño, girar
        /// la hace dar la vuelta alrededor de la varilla, y eso no es ladear el barreno.
        /// </summary>
        /// <param name="start">Dónde estaba la palma al tomar el mango.</param>
        /// <param name="shaft">Un punto de la varilla al tomarlo.</param>
        /// <param name="turned">Grados girados desde que lo tomó (positivo en el sentido del reloj, visto desde arriba).</param>
        public static Vector3 LeanOf(Vector3 start, Vector3 shaft, float turned, Vector3 palm)
        {
            Vector3 expected = shaft + Quaternion.AngleAxis(turned, Vector3.up) * (start - shaft);
            return Vector3.ProjectOnPlane(palm - expected, Vector3.up);
        }

        /// <summary>Una mano que sostiene el mango: dónde lo tomó, cuánto lo giró y cómo estaba girada en el cuadro anterior.</summary>
        private sealed class Grip
        {
            private readonly Vector3 _start;
            private readonly Vector3 _shaft;
            private Quaternion _last;
            private float _turned;

            public Grip(Hand hand, Vector3 shaft)
            {
                Hand = hand;
                _start = hand.palmTransform.position;
                _shaft = shaft;
                _last = hand.transform.rotation;
            }

            public Hand Hand { get; }
            public Vector3 Lean => LeanOf(_start, _shaft, _turned, Hand.palmTransform.position);

            public float Advance()
            {
                Quaternion now = Hand.transform.rotation;
                (now * Quaternion.Inverse(_last)).ToAngleAxis(out float angle, out Vector3 around);
                _last = now;
                if (angle > 180f) angle -= 360f;
                float turned = Mathf.Approximately(angle, 0f) ? 0f : angle * Vector3.Dot(around, Vector3.up);
                _turned += turned;
                return turned;
            }
        }
    }
}
