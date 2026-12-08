using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sena.Runtime
{
    /// <summary>Botón que ignora la doble pulsación involuntaria.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class SafeButton : MonoBehaviour, IPointerEnterHandler
    {
        private const float CooldownSeconds = 0.25f;

        private Button _button;
        private float _readyAt;

        /// <summary>El rayo acaba de apuntar a algún botón disponible.</summary>
        public static event Action Hovered;
        public event Action Clicked;

        public bool Interactable
        {
            get => Button.interactable;
            set => Button.interactable = value;
        }

        private Button Button => _button != null ? _button : _button = GetComponent<Button>();

        private void OnEnable() => Button.onClick.AddListener(Press);
        private void OnDisable() => Button.onClick.RemoveListener(Press);

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Interactable) Hovered?.Invoke();
        }

        public void Press()
        {
            if (!Interactable || Time.unscaledTime < _readyAt) return;
            _readyAt = Time.unscaledTime + CooldownSeconds;
            Clicked?.Invoke();
        }
    }
}
