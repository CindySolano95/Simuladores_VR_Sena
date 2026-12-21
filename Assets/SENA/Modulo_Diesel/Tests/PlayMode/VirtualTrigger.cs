#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Sena.Modulo.Diesel.PlayTests
{
    /// <summary>Control virtual con el gatillo y el botón de menú: entra por el mismo Input System que usa el visor.</summary>
    internal sealed class VirtualTrigger : IDisposable
    {
        private const string LayoutName = "M04ControlVirtual";
        // Sin visor la ventana no tiene foco: el dispositivo debe seguir activo en segundo plano.
        private const string Layout = "{\"name\":\"" + LayoutName + "\",\"extend\":\"XRController\",\"runInBackground\":\"enabled\"," +
                                      "\"controls\":[{\"name\":\"trigger\",\"layout\":\"Axis\"},{\"name\":\"menuButton\",\"layout\":\"Axis\"}]}";

        private readonly InputDevice _device;

        public VirtualTrigger(bool left = false)
        {
            // Registrarlo otra vez recrearía el control de la otra mano.
            if (!InputSystem.ListLayouts().Contains(LayoutName)) InputSystem.RegisterLayout(Layout);
            _device = InputSystem.AddDevice(LayoutName);
            InputSystem.SetDeviceUsage(_device, left ? CommonUsages.LeftHand : CommonUsages.RightHand);
        }

        public bool IsPressed => _device.GetChildControl<AxisControl>("trigger").ReadValue() > 0f;

        public void Set(bool pressed) => Set(pressed ? 1f : 0f);

        /// <summary>Cuánto se aprieta, de 0 a 1: en un control real nunca queda exactamente igual.</summary>
        public void Set(float amount) => Queue("trigger", amount);

        /// <summary>Pulsa y suelta el botón de menú, como la persona.</summary>
        public IEnumerator PressMenu()
        {
            Queue("menuButton", 1f);
            yield return null;
            yield return null;
            Queue("menuButton", 0f);
            yield return null;
            yield return null;
        }

        private void Queue(string control, float value) =>
            InputSystem.QueueDeltaStateEvent(_device.GetChildControl<AxisControl>(control), value);

        public void Dispose()
        {
            InputSystem.RemoveDevice(_device);
            // Puede haber otro control virtual, el de la otra mano.
            if (InputSystem.devices.All(d => d.layout != LayoutName)) InputSystem.RemoveLayout(LayoutName);
        }
    }
}
#endif
