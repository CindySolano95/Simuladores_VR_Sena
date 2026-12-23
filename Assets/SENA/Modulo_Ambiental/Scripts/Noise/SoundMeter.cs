using Sena.Runtime;
using TMPro;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>
    /// Pantalla del sonómetro y su letrero: decibeles, segundos de la captura y capturas guardadas. Nunca dice si una
    /// captura fue válida. Cada texto se escribe solo cuando cambia.
    /// </summary>
    public sealed class SoundMeter : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI level;
        [SerializeField] private TextMeshProUGUI status;
        [SerializeField] private TextMeshProUGUI saved;

        public string Level => level.text;
        public string Status => status.text;
        public string SavedText => saved.text;

        public void ShowLevel(float decibels) => Write(level, ResultText.Number(decibels) + " dB");

        public void ShowStatus(NoisePhase phase, bool starting, double seconds)
        {
            switch (phase)
            {
                case NoisePhase.Measuring:
                case NoisePhase.Measured:
                    Write(status, $"captura {(int)(seconds + 1e-4):00} s");
                    break;
                case NoisePhase.Done:
                    Write(status, "Medición completa");
                    break;
                default:
                    Write(status, starting ? "Iniciando…" : "Listo");
                    break;
            }
        }

        public void ShowSaved(int count, int of) => Write(saved, $"Capturas guardadas: {count} de {of}");

        private static void Write(TMP_Text label, string text)
        {
            if (label.text != text) label.text = text;
        }
    }
}
