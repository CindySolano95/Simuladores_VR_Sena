using System;
using System.Collections;
using Autohand;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>
    /// Objeto que se toma con la mano. Al soltarlo entra en la zona más cercana que lo acepte;
    /// si no hay ninguna, vuelve solo a su lugar. Así nada se pierde ni queda fuera de alcance.
    /// </summary>
    [RequireComponent(typeof(Grabbable), typeof(Rigidbody))]
    public sealed class ToolItem : MonoBehaviour
    {
        private const float ReturnSeconds = 2f;
        private const float SearchRadius = 0.07f;

        private static readonly Collider[] Hits = new Collider[16];

        [SerializeField] private string displayName;
        [Tooltip("Extremo de trabajo. Su eje Y sigue el cuerpo de la herramienta.")]
        [SerializeField] private Transform tip;
        [Tooltip("Rótulo que aparece al tomarlo.")]
        [SerializeField] private GameObject caption;
        [SerializeField] private LayerMask zoneLayers;

        private Grabbable _grabbable;
        private Rigidbody _body;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private Coroutine _returning;
        private TaskController _task;
        private bool _allowed = true;

        public event Action<ToolItem> Grabbed;
        public event Action<ToolItem> Released;

        public string DisplayName => displayName;
        public Transform Tip => tip != null ? tip : transform;
        public DropZone Zone { get; private set; }
        public bool IsHeld => _grabbable != null && _grabbable.HeldCount() > 0;
        public Hand HoldingHand => IsHeld ? _grabbable.GetHeldBy()[0] : null;
        /// <summary>Falso cuando una zona lo dejó fijo, como una caneca.</summary>
        public bool CanBeTaken => _allowed;

        private void Awake()
        {
            _grabbable = GetComponent<Grabbable>();
            _body = GetComponent<Rigidbody>();
            _homePosition = transform.position;
            _homeRotation = transform.rotation;
            _body.isKinematic = true;
            _task = GetComponentInParent<TaskController>(true);
            if (_task != null) _task.RunningChanged += RefreshGrabbable;
            RefreshGrabbable();
            _grabbable.OnBeforeGrabEvent += OnBeforeGrab;
            _grabbable.OnGrabEvent += OnGrab;
            _grabbable.OnReleaseEvent += OnRelease;
            SetCaption(false);
        }

        private void OnDestroy()
        {
            if (_task != null) _task.RunningChanged -= RefreshGrabbable;
            _grabbable.OnBeforeGrabEvent -= OnBeforeGrab;
            _grabbable.OnGrabEvent -= OnGrab;
            _grabbable.OnReleaseEvent -= OnRelease;
        }

        public void SetGrabbable(bool value)
        {
            _allowed = value;
            RefreshGrabbable();
        }

        /// <summary>Solo se puede tomar mientras su tarea está en curso. Al cerrarla, lo que siga en la mano se suelta.</summary>
        private void RefreshGrabbable()
        {
            bool running = _task == null || _task.IsRunning;
            _grabbable.isGrabbable = _allowed && running;
            if (!running) Drop();
        }

        public void Drop()
        {
            if (IsHeld) _grabbable.ForceHandsRelease();
        }

        /// <summary>Define el lugar al que vuelve cuando se suelta fuera de una zona.</summary>
        public void SetHome(Transform target)
        {
            _homePosition = target.position;
            _homeRotation = target.rotation;
        }

        public void GoHome()
        {
            CancelReturn();
            LeaveZone();
            Rest(_homePosition, _homeRotation);
        }

        /// <summary>Intenta dejarlo en una zona, igual que al soltarlo encima.</summary>
        public bool TryPlace(DropZone zone)
        {
            if (zone == null || !zone.TryTake(this, out Transform slot)) return false;
            CancelReturn();
            Zone = zone;
            Rest(slot.position, slot.rotation);
            zone.ConfirmPlaced(this);
            return true;
        }

        private void OnBeforeGrab(Hand hand, Grabbable grabbable)
        {
            CancelReturn();
            _body.isKinematic = false;
        }

        private void OnGrab(Hand hand, Grabbable grabbable)
        {
            CancelReturn();
            _body.isKinematic = false;
            LeaveZone();
            SetCaption(true);
            Grabbed?.Invoke(this);
        }

        private void OnRelease(Hand hand, Grabbable grabbable)
        {
            if (IsHeld) return;
            SetCaption(false);
            Released?.Invoke(this);
            if (!gameObject.activeInHierarchy || Zone != null || TryPlace(FindZone())) return;
            CancelReturn();
            _returning = StartCoroutine(ReturnLater());
        }

        private DropZone FindZone()
        {
            Vector3 center = _body.worldCenterOfMass;
            int count = Physics.OverlapSphereNonAlloc(center, SearchRadius, Hits, zoneLayers, QueryTriggerInteraction.Collide);
            DropZone best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (!Hits[i].TryGetComponent(out DropZone zone) || !zone.CanTake(this)) continue;
                float distance = (Hits[i].bounds.center - center).sqrMagnitude;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = zone;
            }
            return best;
        }

        private IEnumerator ReturnLater()
        {
            yield return new WaitForSeconds(ReturnSeconds);
            _returning = null;
            Rest(_homePosition, _homeRotation);
        }

        private void CancelReturn()
        {
            if (_returning != null) StopCoroutine(_returning);
            _returning = null;
        }

        private void LeaveZone()
        {
            DropZone zone = Zone;
            Zone = null;
            if (zone != null) zone.Remove(this);
        }

        private void Rest(Vector3 position, Quaternion rotation)
        {
            if (!_body.isKinematic)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
                _body.isKinematic = true;
            }
            transform.SetPositionAndRotation(position, rotation);
        }

        private void SetCaption(bool visible)
        {
            if (caption != null) caption.SetActive(visible);
        }
    }
}
