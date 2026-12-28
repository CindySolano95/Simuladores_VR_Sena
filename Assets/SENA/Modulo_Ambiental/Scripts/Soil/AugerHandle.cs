using System;
using System.Collections;
using System.Collections.Generic;
using Autohand;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>
    /// Mango en T del barreno clavado en el suelo. Se toma con una o con las dos manos libres cerrando el agarre cerca de él,
    /// y avisa cuánto se giró (girando la muñeca o llevando la mano en círculo alrededor de la varilla, lo que sea mayor) y
    /// cuánto se alejaron las manos de la varilla desde que lo tomaron: solo eso lo ladea.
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
        /// Grados que giró la mano que más giró en este cuadro (positivo en el sentido del reloj, visto desde arriba) y
        /// lo que las manos se alejaron de la varilla, en promedio, desde que lo tomaron.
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

        /// <summary>Más cerca que esto de la varilla, rodearla no es un giro: el ángulo no se puede medir.</summary>
        public const float MinOrbitRadius = 0.03f;

        /// <summary>
        /// Cuánto se alejó la palma de la varilla en horizontal, hacia afuera. Llevarla en círculo alrededor de la varilla
        /// es girar el barreno, no ladearlo; tirar del mango hacia un lado sí lo ladea.
        /// </summary>
        /// <param name="start">Dónde estaba la palma al tomar el mango.</param>
        /// <param name="shaft">Un punto de la varilla.</param>
        public static Vector3 LeanOf(Vector3 start, Vector3 shaft, Vector3 palm)
        {
            Vector3 now = Vector3.ProjectOnPlane(palm - shaft, Vector3.up);
            float grown = now.magnitude - Vector3.ProjectOnPlane(start - shaft, Vector3.up).magnitude;
            return grown > 0f && now.sqrMagnitude > 1e-8f ? now.normalized * grown : Vector3.zero;
        }

        /// <summary>Grados que la palma rodeó la varilla entre dos cuadros (positivo en el sentido del reloj, visto desde arriba).</summary>
        public static float OrbitOf(Vector3 shaft, Vector3 before, Vector3 after)
        {
            Vector3 from = Vector3.ProjectOnPlane(before - shaft, Vector3.up), to = Vector3.ProjectOnPlane(after - shaft, Vector3.up);
            if (from.magnitude < MinOrbitRadius || to.magnitude < MinOrbitRadius) return 0f;
            return Vector3.SignedAngle(from, to, Vector3.up);
        }

        /// <summary>Al rodear la varilla la muñeca también gira: cuenta el mayor de los dos, no la suma.</summary>
        public static float TurnOf(float twist, float orbit) => Mathf.Abs(orbit) > Mathf.Abs(twist) ? orbit : twist;

        /// <summary>Una mano que sostiene el mango: dónde lo tomó y cómo estaba en el cuadro anterior.</summary>
        private sealed class Grip
        {
            private readonly Vector3 _start;
            private readonly Vector3 _shaft;
            private Quaternion _last;
            private Vector3 _lastPalm;

            public Grip(Hand hand, Vector3 shaft)
            {
                Hand = hand;
                _start = hand.palmTransform.position;
                _shaft = shaft;
                _last = hand.transform.rotation;
                _lastPalm = _start;
            }

            public Hand Hand { get; }
            public Vector3 Lean => LeanOf(_start, _shaft, Hand.palmTransform.position);

            public float Advance()
            {
                Quaternion now = Hand.transform.rotation;
                (now * Quaternion.Inverse(_last)).ToAngleAxis(out float angle, out Vector3 around);
                _last = now;
                if (angle > 180f) angle -= 360f;
                float twist = Mathf.Approximately(angle, 0f) ? 0f : angle * Vector3.Dot(around, Vector3.up);
                Vector3 palm = Hand.palmTransform.position;
                float orbit = OrbitOf(_shaft, _lastPalm, palm);
                _lastPalm = palm;
                return TurnOf(twist, orbit);
            }
        }
    }
}
