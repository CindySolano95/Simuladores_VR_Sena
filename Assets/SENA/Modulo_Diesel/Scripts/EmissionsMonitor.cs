using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sena.Modulo.Diesel
{
    /// <summary>Monitor de la prueba: una barra por captura, los segundos que faltan, la indicación y la causa de una interferencia.</summary>
    public sealed class EmissionsMonitor : MonoBehaviour
    {
        [SerializeField] private Image[] bars = Array.Empty<Image>();
        [SerializeField] private Sprite valid;
        [SerializeField] private Sprite invalid;
        [SerializeField] private TextMeshProUGUI timer;
        [SerializeField] private TextMeshProUGUI message;
        [SerializeField] private GameObject causeRoot;
        [SerializeField] private Image causeIcon;
        [SerializeField] private TextMeshProUGUI causeText;
        [SerializeField] private InterferenceCause[] causes = Array.Empty<InterferenceCause>();

        private InterferenceCause _shown;

        /// <param name="completed">Capturas válidas ya guardadas: sus barras quedan llenas.</param>
        /// <param name="progress">Avance de la captura en curso, de 0 a 1.</param>
        public void ShowProgress(int completed, float progress, float secondsLeft)
        {
            for (int i = 0; i < bars.Length; i++)
            {
                bars[i].sprite = i == completed && _shown != null ? invalid : valid;
                // En rojo la barra se llena completa: la señal no depende de cuánto había avanzado.
                bars[i].fillAmount = i < completed ? 1f : i > completed ? 0f : _shown != null ? 1f : progress;
            }
            timer.SetText("{0} s", Mathf.CeilToInt(secondsLeft));
        }

        public void ShowMessage(string text) => message.text = text;

        /// <summary>Muestra la causa de la interferencia, o la quita si no se indica ninguna.</summary>
        public void ShowCause(string id)
        {
            _shown = Array.Find(causes, c => c.id == id);
            causeRoot.SetActive(_shown != null);
            if (_shown == null) return;
            causeIcon.sprite = _shown.icon;
            causeText.text = _shown.text;
        }
    }
}
