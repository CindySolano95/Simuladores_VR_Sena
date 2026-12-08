using Sena.Runtime;
using UnityEngine;

namespace Sena.Modulo.Sistemas
{
    /// <summary>Condensador abombado: no se repara en preventivo, se reporta como correctivo.</summary>
    public sealed class CapacitorAnomaly : HardwareAnomaly
    {
        [SerializeField] private SafeButton reportButton;

        protected override void OnRepair() => reportButton.Clicked += OnReported;

        private void OnReported()
        {
            reportButton.Clicked -= OnReported;
            MarkSolved();
        }
    }
}
