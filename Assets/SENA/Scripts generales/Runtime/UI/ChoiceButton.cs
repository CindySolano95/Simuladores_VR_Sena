using System;
using UnityEngine;
using UnityEngine.UI;

namespace Sena.Runtime
{
    /// <summary>Una opción de planilla que queda marcada al elegirla.</summary>
    public sealed class ChoiceButton : MonoBehaviour
    {
        [SerializeField] private SafeButton button;
        [SerializeField] private Image frame;
        [SerializeField] private Sprite normal;
        [SerializeField] private Sprite selected;
        [SerializeField] private GameObject mark;

        public event Action<ChoiceButton> Chosen;

        private void Awake() => button.Clicked += Choose;
        private void OnDestroy() => button.Clicked -= Choose;

        public void Choose() => Chosen?.Invoke(this);

        public void SetSelected(bool value)
        {
            frame.sprite = value ? selected : normal;
            mark.SetActive(value);
        }
    }
}
