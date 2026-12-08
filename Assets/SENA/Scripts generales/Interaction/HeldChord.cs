using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sena.Interaction
{
    /// <summary>Gesto de dos botones sostenidos a la vez durante un tiempo. No revisa nada mientras no se pulsen.</summary>
    public sealed class HeldChord : IDisposable
    {
        private readonly MonoBehaviour _host;
        private readonly float _seconds;
        private readonly InputAction _first;
        private readonly InputAction _second;
        private Coroutine _hold;

        /// <summary>Los dos botones acaban de quedar pulsados.</summary>
        public event Action Started;
        public event Action Completed;

        public HeldChord(MonoBehaviour host, float seconds, string firstBinding, string secondBinding)
        {
            _host = host;
            _seconds = seconds;
            _first = Listen(firstBinding);
            _second = Listen(secondBinding);
        }

        private InputAction Listen(string binding)
        {
            var action = new InputAction(binding, InputActionType.Button, binding);
            action.performed += OnPressed;
            action.Enable();
            return action;
        }

        private void OnPressed(InputAction.CallbackContext context)
        {
            if (_hold == null && BothPressed()) _hold = _host.StartCoroutine(Hold());
        }

        private bool BothPressed() => _first.IsPressed() && _second.IsPressed();

        private IEnumerator Hold()
        {
            Started?.Invoke();
            float end = Time.unscaledTime + _seconds;
            while (BothPressed() && Time.unscaledTime < end) yield return null;
            if (BothPressed()) Completed?.Invoke();
            _hold = null;
        }

        public void Dispose()
        {
            if (_hold != null) _host.StopCoroutine(_hold);
            _first.Dispose();
            _second.Dispose();
        }
    }
}
