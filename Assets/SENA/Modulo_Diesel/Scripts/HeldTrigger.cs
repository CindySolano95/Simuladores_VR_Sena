using Autohand;
using Sena.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sena.Modulo.Diesel
{
    /// <summary>Gatillo de la mano que sostiene un objeto.</summary>
    public sealed class HeldTrigger : MonoBehaviour
    {
        [SerializeField] private ToolItem item;

        private InputAction _left;
        private InputAction _right;

        public bool IsPressed
        {
            get
            {
                Hand hand = item.HoldingHand;
                return hand != null && (hand.left ? _left : _right).IsPressed();
            }
        }

        private void Awake()
        {
            _left = new InputAction("Gatillo izquierdo", InputActionType.Button, "<XRController>{LeftHand}/trigger");
            _right = new InputAction("Gatillo derecho", InputActionType.Button, "<XRController>{RightHand}/trigger");
        }

        private void OnEnable()
        {
            _left.Enable();
            _right.Enable();
        }

        private void OnDisable()
        {
            _left.Disable();
            _right.Disable();
        }

        private void OnDestroy()
        {
            _left.Dispose();
            _right.Dispose();
        }
    }
}
