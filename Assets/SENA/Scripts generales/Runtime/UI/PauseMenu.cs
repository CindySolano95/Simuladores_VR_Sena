using System;
using TMPro;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Menú de pausa: reanudar, repetir la instrucción o pedir ayuda.</summary>
    public sealed class PauseMenu : FloatingPanel
    {
        private const string Title = "El tiempo está detenido";

        [SerializeField] private TextMeshProUGUI message;
        [SerializeField] private SafeButton resumeButton;
        [SerializeField] private SafeButton repeatButton;
        [SerializeField] private SafeButton helpButton;

        public event Action Resumed;
        public event Action RepeatRequested;
        public event Action HelpRequested;

        private void Awake()
        {
            resumeButton.Clicked += Resume;
            repeatButton.Clicked += Repeat;
            helpButton.Clicked += Help;
        }

        private void OnDestroy()
        {
            resumeButton.Clicked -= Resume;
            repeatButton.Clicked -= Repeat;
            helpButton.Clicked -= Help;
        }

        public void Show()
        {
            message.text = Title;
            Reveal();
        }

        private void Resume() => Resumed?.Invoke();
        private void Repeat() => RepeatRequested?.Invoke();

        private void Help()
        {
            message.text = "Levanta la mano: tu facilitador vendrá a ayudarte.";
            HelpRequested?.Invoke();
        }
    }
}
