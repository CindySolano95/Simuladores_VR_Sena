using System;
using UnityEngine;
using UnityEngine.UI;

namespace Sena.Runtime
{
    /// <summary>Botón que ignora la doble pulsación involuntaria.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class SafeButton : MonoBehaviour
    {
        private const float CooldownSeconds = 0.25f;

        private Button _button;
        private float _readyAt;

        public event Action Clicked;

        public bool Interactable
        {
            get => Button.interactable;
            set => Button.interactable = value;
        }

        private Button Button => _button != null ? _button : _button = GetComponent<Button>();

        private void OnEnable() => Button.onClick.AddListener(Press);
        private void OnDisable() => Button.onClick.RemoveListener(Press);

        public void Press()
        {
            if (!Interactable || Time.unscaledTime < _readyAt) return;
            _readyAt = Time.unscaledTime + CooldownSeconds;
            Clicked?.Invoke();
        }
    }
}
