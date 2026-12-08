using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sena.Runtime
{
    /// <summary>Tarjeta del entrenamiento: qué hacer, qué botón usar y cuántas prácticas van.</summary>
    public sealed class PracticePanel : FloatingPanel
    {
        [SerializeField] private UiTheme theme;
        [SerializeField] private TextMeshProUGUI kicker;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI instruction;
        [SerializeField] private TextMeshProUGUI button;
        [SerializeField] private TextMeshProUGUI buttonUse;
        [SerializeField] private RectTransform drawing;
        [SerializeField] private RectTransform highlight;
        [SerializeField] private Image[] marks;
        [SerializeField] private AudioSource audioSource;

        public void Show(int index, PracticeDefinition practice)
        {
            kicker.text = $"Entrenamiento cero · práctica {index + 1} de {marks.Length}";
            title.text = practice.title;
            SetInstruction(practice.instruction);
            button.text = practice.button;
            buttonUse.text = practice.buttonUse;
            // El dibujo se mide desde su esquina superior izquierda.
            highlight.anchoredPosition = drawing.anchoredPosition +
                new Vector2(practice.highlight.x - drawing.sizeDelta.x / 2f, drawing.sizeDelta.y / 2f - practice.highlight.y);
            for (int i = 0; i < marks.Length; i++) marks[i].sprite = i < index ? theme.stepDone : theme.stepPending;
            Reveal();
        }

        public void SetInstruction(string text) => instruction.text = text;

        public void Check(int index)
        {
            marks[index].sprite = theme.stepDone;
            audioSource.Play();
        }

        public void Restore() => Reveal();
    }
}
