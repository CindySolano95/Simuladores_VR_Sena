using System;
using Autohand;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>Punto que responde cuando una mano libre cierra el agarre cerca. Sirve para lo que no se puede tomar como un objeto suelto.</summary>
    public sealed class GripPoint : MonoBehaviour
    {
        [SerializeField] private Hand[] hands = Array.Empty<Hand>();
        [SerializeField, Min(0.02f)] private float radius = 0.1f;

        private TaskController _task;
        private Hand _holder;

        public event Action<Hand> Gripped;
        public event Action Released;

        private void Awake() => _task = GetComponentInParent<TaskController>(true);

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
            Let();
        }

        private void OnGrip(Hand hand, Grabbable _)
        {
            if (_holder != null || hand.GetHeld() != null || (_task != null && !_task.IsRunning)) return;
            if (Vector3.Distance(hand.palmTransform.position, transform.position) > radius) return;
            _holder = hand;
            Gripped?.Invoke(hand);
        }

        private void OnRelease(Hand hand, Grabbable _)
        {
            if (hand == _holder) Let();
        }

        private void Let()
        {
            if (_holder == null) return;
            _holder = null;
            Released?.Invoke();
        }
    }
}
