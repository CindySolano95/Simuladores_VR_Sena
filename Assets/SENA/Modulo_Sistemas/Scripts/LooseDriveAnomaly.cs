using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Sistemas
{
    /// <summary>Unidad SSD floja: retirarla, revisarla y volver a conectarla.</summary>
    public sealed class LooseDriveAnomaly : HardwareAnomaly
    {
        [SerializeField] private ToolItem drive;
        [SerializeField] private DropZone socket;

        private void Start() => drive.SetGrabbable(false);

        protected override void OnRepair()
        {
            // El equipo se movió desde que empezó la escena: su lugar actual es el nuevo punto de regreso.
            drive.SetHome(drive.transform);
            drive.SetGrabbable(true);
            socket.Placed += OnPlaced;
        }

        private void OnPlaced(DropZone zone, ToolItem item) => MarkSolved();
    }
}
