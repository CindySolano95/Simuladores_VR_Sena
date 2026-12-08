using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sena.Runtime
{
    /// <summary>Un renglón de la lista de pasos.</summary>
    public sealed class StepView : MonoBehaviour
    {
        private const float DoneOpacity = 0.65f;

        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI label;

        public void Show(string text, Sprite sprite)
        {
            label.text = text;
            label.alpha = 1f;
            icon.sprite = sprite;
        }

        public void Check(Sprite sprite)
        {
            label.alpha = DoneOpacity;
            icon.sprite = sprite;
        }
    }
}
