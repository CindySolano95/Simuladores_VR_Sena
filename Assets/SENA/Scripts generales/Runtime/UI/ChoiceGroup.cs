using System;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Grupo de opciones del que se elige una sola.</summary>
    public sealed class ChoiceGroup : MonoBehaviour
    {
        [SerializeField] private ChoiceButton[] options = Array.Empty<ChoiceButton>();
        [SerializeField] private int expected;

        private ChoiceButton _selected;

        public event Action Changed;

        public bool HasSelection => _selected != null;
        public bool IsCorrect => _selected == options[expected];

        private void Awake()
        {
            foreach (ChoiceButton option in options)
            {
                option.Chosen += Select;
                option.SetSelected(false);
            }
        }

        private void OnDestroy()
        {
            foreach (ChoiceButton option in options) option.Chosen -= Select;
        }

        private void Select(ChoiceButton choice)
        {
            _selected = choice;
            foreach (ChoiceButton option in options) option.SetSelected(option == choice);
            Changed?.Invoke();
        }
    }
}
