using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Fija el origen de seguimiento en el piso para que la altura del jugador sea la real.
/// Reintenta cada frame porque OpenXR puede no aceptar el cambio hasta que la sesión esté lista.
/// </summary>
public class OrigenPiso : MonoBehaviour
{
    private readonly List<XRInputSubsystem> _subsistemas = new List<XRInputSubsystem>();

    private void Update()
    {
        SubsystemManager.GetSubsystems(_subsistemas);

        foreach (XRInputSubsystem subsistema in _subsistemas)
        {
            if (subsistema.running && subsistema.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor))
            {
                enabled = false;
                return;
            }
        }
    }
}
