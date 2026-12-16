using System;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>
    /// Punto donde se sostiene la punta de una herramienta durante unos segundos. Puede exigir que esté vertical.
    /// El giro de la pieza se anima solo.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class HoldTarget : MonoBehaviour
    {
        private const float TiltGraceSeconds = 0.8f;

        [SerializeField] private ToolItem tool;
        [SerializeField, Min(0.1f)] private float seconds = 1.5f;
        [SerializeField, Min(0.01f)] private float tipRadius = 0.06f;
        [Tooltip("Contacto seguido antes de juzgarlo, para que rozar el punto de paso no cuente.")]
        [SerializeField, Min(0f)] private float settleSeconds;
        [SerializeField] private bool requireVertical;
        [SerializeField, Range(5f, 60f)] private float maxTilt = 25f;
        [Tooltip("Su eje Y es la dirección que debe seguir la herramienta, hacia cualquiera de los dos lados. Vacío: la vertical.")]
        [SerializeField] private Transform axis;
        [SerializeField] private Transform spinner;
        [SerializeField] private float spinDegreesPerSecond = -540f;

        private float _lastStep;
        private float _contactStart;
        private float _held;
        private float _tilted;
        private bool _judged;
        private bool _allowed;

        /// <summary>Primer contacto de la herramienta. Si devuelve falso, el punto no avanza.</summary>
        public Func<HoldTarget, bool> Gate;
        public event Action<HoldTarget> Completed;
        public event Action<HoldTarget> Tilted;

        public bool IsComplete { get; private set; }
        public bool RequireVertical { get => requireVertical; set => requireVertical = value; }

        private void OnTriggerStay(Collider other)
        {
            if (IsComplete || Mathf.Approximately(_lastStep, Time.fixedTime)) return;
            if (other.attachedRigidbody == null || !other.attachedRigidbody.TryGetComponent(out ToolItem item)) return;
            if (item != tool || !item.IsHeld || Vector3.Distance(item.Tip.position, transform.position) > tipRadius) return;

            if (Time.fixedTime - _lastStep > 0.5f)
            {
                _contactStart = Time.fixedTime;
                _judged = false;
            }
            _lastStep = Time.fixedTime;
            if (!_judged)
            {
                if (Time.fixedTime - _contactStart < settleSeconds) return;
                _judged = true;
                _allowed = Gate == null || Gate(this);
            }
            if (!_allowed) return;
            Work(Time.fixedDeltaTime, TiltOf(item.Tip.up));
        }

        private float TiltOf(Vector3 toolUp)
        {
            if (axis == null) return Vector3.Angle(toolUp, Vector3.up);
            float angle = Vector3.Angle(toolUp, axis.up);
            return Mathf.Min(angle, 180f - angle);
        }

        public void Work(float deltaSeconds, float tilt)
        {
            if (IsComplete) return;
            if (requireVertical && tilt > maxTilt)
            {
                _tilted += deltaSeconds;
                if (_tilted < TiltGraceSeconds) return;
                // Tras avisar se da más tiempo para acomodar la mano.
                _tilted = -1.5f;
                Tilted?.Invoke(this);
                return;
            }

            _held += deltaSeconds;
            if (spinner != null) spinner.Rotate(0f, spinDegreesPerSecond * deltaSeconds, 0f, Space.Self);
            if (_held < seconds) return;
            IsComplete = true;
            Completed?.Invoke(this);
        }
    }
}
