using TMPro;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>Pantalla del multiparámetro. Cambia solo cuando cambia la fase de la lectura.</summary>
    public sealed class ProbeScreen : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI status;
        [SerializeField] private TextMeshProUGUI value;
        [Tooltip("Giro que se ve mientras la lectura se estabiliza.")]
        [SerializeField] private GameObject spinner;

        private ProbePhase? _shown;

        public void Show(ProbePhase phase, float temperature)
        {
            if (_shown == phase) return;
            _shown = phase;
            spinner.SetActive(phase == ProbePhase.Stabilizing);
            switch (phase)
            {
                case ProbePhase.Out:
                    status.text = "Mete la sonda";
                    value.text = "-- °C";
                    break;
                case ProbePhase.Stabilizing:
                    status.text = "Estabilizando…";
                    value.text = "-- °C";
                    break;
                default:
                    status.text = "Fijo";
                    value.text = Format(temperature);
                    break;
            }
        }

        public static string Format(float temperature) => temperature.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("es-CO")) + " °C";
    }
}
