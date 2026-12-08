using Autohand;
using Autohand.Demo;
using Sena.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sena.Interaction
{
    /// <summary>Desplazarse: empujar la palanca derecha, apuntar al anillo del piso y soltar.</summary>
    public sealed class MovePractice : Practice
    {
        private const float PushedAt = 0.6f;
        private const float ReleasedAt = 0.3f;

        [SerializeField] private PlayerRig player;
        [SerializeField] private Teleporter teleporter;
        [SerializeField] private TeleportPoint ring;

        private InputAction _stick;
        private bool _aiming;

        protected override void OnBegin()
        {
            teleporter.gameObject.SetActive(true);
            ring.OnTeleport.AddListener(OnArrived);
            _stick = new InputAction("Palanca", InputActionType.Value, "<XRController>{RightHand}/thumbstick");
            _stick.performed += OnStick;
            _stick.canceled += OnStick;
            _stick.Enable();
        }

        protected override void OnEnd()
        {
            StopListening();
            ring.OnTeleport.RemoveListener(OnArrived);
            teleporter.gameObject.SetActive(false);
        }

        private void OnDestroy() => StopListening();

        private void StopListening()
        {
            InputAction stick = _stick;
            _stick = null;
            _aiming = false;
            stick?.Dispose();
        }

        private void OnStick(InputAction.CallbackContext context)
        {
            float push = context.ReadValue<Vector2>().magnitude;
            if (!_aiming && !IsDone && push > PushedAt)
            {
                _aiming = true;
                teleporter.StartTeleport();
            }
            else if (_aiming && push < ReleasedAt)
            {
                _aiming = false;
                teleporter.Teleport();
            }
        }

        private void OnArrived(TeleportPoint point, Teleporter source)
        {
            // Conserva la altura calibrada y deja a la persona mirando al frente.
            player.MoveTo(ring.teleportPoint);
            Complete();
        }
    }
}
