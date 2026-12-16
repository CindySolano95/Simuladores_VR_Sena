using Sena.Runtime;
using TMPro;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>Pantalla del escáner: espera la conexión, estabiliza y deja un valor fijo en PSI y bar.</summary>
    public sealed class ScannerScreen : MonoBehaviour
    {
        private const float BarPerPsi = 0.0689476f;

        [SerializeField] private TextMeshProUGUI message;
        [SerializeField] private GameObject spinner;

        public void ShowWaiting() => Show("Conecta al puerto\nOBD-II", false);
        public void ShowStabilizing() => Show("Estabilizando…", true);
        public void ShowReading(float psi) => Show(Format(psi), false);

        private static string Format(float psi) =>
            $"{ResultText.Number(psi, "0")} PSI\n{ResultText.Number(psi * BarPerPsi)} bar";

        private void Show(string text, bool busy)
        {
            message.text = text;
            spinner.SetActive(busy);
        }
    }
}
