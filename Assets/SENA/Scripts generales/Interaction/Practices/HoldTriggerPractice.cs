using System.Collections;
using Sena.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sena.Interaction
{
    /// <summary>Sostener el gatillo de cualquier control hasta llenar una barra. Si se suelta, empieza de nuevo.</summary>
    public sealed class HoldTriggerPractice : Practice
    {
        [SerializeField, Min(0.5f)] private float seconds = 5f;
        [SerializeField] private Image bar;
        [Tooltip("Botón de la mesa que se hunde mientras se sostiene el gatillo.")]
        [SerializeField] private Transform cap;
        [SerializeField] private float travel = 0.018f;

        private InputAction _trigger;
        private Coroutine _holding;
        private Vector3 _capRest;

        private void Awake() => _capRest = cap.localPosition;

        protected override void OnBegin()
        {
            bar.fillAmount = 0f;
            _trigger = new InputAction("Sostener", InputActionType.Button);
            _trigger.AddBinding("<XRController>{LeftHand}/trigger");
            _trigger.AddBinding("<XRController>{RightHand}/trigger");
            _trigger.performed += OnPressed;
            _trigger.Enable();
        }

        protected override void OnEnd()
        {
            _trigger?.Dispose();
            _trigger = null;
        }

        private void OnDestroy() => OnEnd();

        private void OnPressed(InputAction.CallbackContext context) => _holding ??= StartCoroutine(Hold());

        private IEnumerator Hold()
        {
            cap.localPosition = _capRest + Vector3.down * travel;
            float held = 0f;
            while (!IsDone && _trigger != null && _trigger.IsPressed())
            {
                held += Time.deltaTime;
                bar.fillAmount = held / seconds;
                if (held >= seconds) Complete();
                yield return null;
            }
            if (!IsDone) bar.fillAmount = 0f;
            cap.localPosition = _capRest;
            _holding = null;
        }
    }
}
