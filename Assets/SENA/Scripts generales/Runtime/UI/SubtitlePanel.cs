using TMPro;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Lo que dice el presentador, escrito. Queda visible hasta cambiar de momento.</summary>
    public sealed class SubtitlePanel : FloatingPanel
    {
        [SerializeField] private TextMeshProUGUI label;

        public void Show(string text)
        {
            label.text = text;
            Reveal();
        }
    }
}
