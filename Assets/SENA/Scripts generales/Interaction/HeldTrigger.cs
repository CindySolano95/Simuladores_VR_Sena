using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sena.Interaction
{
    /// <summary>
    /// Gatillo del objeto que se tiene en la mano, como la lanza de una bomba: solo cuenta el de la mano que lo sostiene.
    /// Escucha el control únicamente mientras el objeto está en la mano y no revisa nada cada cuadro.
    /// </summary>
    [RequireComponent(typeof(ToolItem))]
    public sealed class HeldTrigger : MonoBehaviour
    {
        private const string LeftBinding = "<XRController>{LeftHand}/trigger";
        private const string RightBinding = "<XRController>{RightHand}/trigger";

        private ToolItem _item;
        private InputAction _left;
        private InputAction _right;

        public event Action Pressed;
        public event Action Released;

        public bool IsPressed { get; private set; }

        private void Awake()
        {
            _item = GetComponent<ToolItem>();
            _left = Listen(LeftBinding);
            _right = Listen(RightBinding);
            _item.Grabbed += OnGrabbed;
            _item.Released += OnDropped;
        }

        private void OnDestroy()
        {
            _item.Grabbed -= OnGrabbed;
            _item.Released -= OnDropped;
            _left.Dispose();
            _right.Dispose();
        }

        private InputAction Listen(string binding)
        {
            var action = new InputAction(binding, InputActionType.Button, binding);
            action.performed += OnDown;
            action.canceled += OnUp;
            return action;
        }

        /// <summary>Lo mismo que apretar el gatillo; también sirve a la asistencia y a las pruebas.</summary>
        public void Press()
        {
            if (IsPressed) return;
            IsPressed = true;
            Pressed?.Invoke();
        }

        public void Release()
        {
            if (!IsPressed) return;
            IsPressed = false;
            Released?.Invoke();
        }

        private void OnGrabbed(ToolItem item)
        {
            _left.Enable();
            _right.Enable();
            // Si ya venía apretado al tomarlo, cuenta desde ahora.
            InputAction holding = HoldingAction();
            if (holding != null && holding.IsPressed()) Press();
        }

        private void OnDropped(ToolItem item)
        {
            _left.Disable();
            _right.Disable();
            Release();
        }

        private void OnDown(InputAction.CallbackContext context)
        {
            if (context.action == HoldingAction()) Press();
        }

        private void OnUp(InputAction.CallbackContext context)
        {
            if (context.action == HoldingAction()) Release();
        }

        private InputAction HoldingAction()
        {
            Autohand.Hand hand = _item.HoldingHand;
            if (hand == null) return null;
            return hand.left ? _left : _right;
        }
    }
}
