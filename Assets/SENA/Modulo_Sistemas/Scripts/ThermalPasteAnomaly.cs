using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Sistemas
{
    /// <summary>Pasta térmica mal aplicada: limpiar con el paño y aplicar pasta nueva.</summary>
    public sealed class ThermalPasteAnomaly : HardwareAnomaly
    {
        [SerializeField] private RubSurface oldPaste;
        [SerializeField] private HoldTarget newPaste;
        [Tooltip("Se retira solo durante la reparación.")]
        [SerializeField] private GameObject cooler;

        protected override void OnRepair()
        {
            cooler.SetActive(false);
            newPaste.gameObject.SetActive(false);
            oldPaste.Cleaned += OnCleaned;
            newPaste.Completed += OnApplied;
        }

        private void OnCleaned(RubSurface surface) => newPaste.gameObject.SetActive(true);
        private void OnApplied(HoldTarget target)
        {
            cooler.SetActive(true);
            MarkSolved();
        }
    }
}
