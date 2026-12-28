using TMPro;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>Pantalla del multiparámetro. Dice el paso que falta y cambia solo cuando cambia ese paso.</summary>
    public sealed class ProbeScreen : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI status;
        [SerializeField] private TextMeshProUGUI value;
        [Tooltip("Giro que se ve mientras la lectura se estabiliza.")]
        [SerializeField] private GameObject spinner;

        private ProbeGuide? _shown;

        public void Show(ProbeGuide guide, float temperature)
        {
            if (_shown == guide) return;
            _shown = guide;
            spinner.SetActive(guide == ProbeGuide.HoldStill);
            status.text = Say(guide);
            value.text = guide == ProbeGuide.Done ? Format(temperature) : "-- °C";
        }

        private static string Say(ProbeGuide guide) => guide switch
        {
            ProbeGuide.PlaceBottle => "Pon el frasco en el soporte",
            ProbeGuide.TakeProbe => "Toma la sonda",
            ProbeGuide.InsertProbe => "Mete la sonda en el frasco",
            ProbeGuide.HoldStill => "Midiendo… no la muevas",
            ProbeGuide.Done => "Fijo",
            _ => "Listo para medir"
        };

        public static string Format(float temperature) => temperature.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("es-CO")) + " °C";
    }
}
