#if UNITY_EDITOR
using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Sena.Modulo.Diesel.PlayTests
{
    /// <summary>Control derecho virtual con solo el gatillo: entra por el mismo Input System que usa el visor.</summary>
    internal sealed class VirtualTrigger : IDisposable
    {
        private const string LayoutName = "M04ControlVirtual";
        // Sin visor la ventana no tiene foco: el dispositivo debe seguir activo en segundo plano.
        private const string Layout = "{\"name\":\"" + LayoutName + "\",\"extend\":\"XRController\",\"runInBackground\":\"enabled\"," +
                                      "\"controls\":[{\"name\":\"trigger\",\"layout\":\"Axis\"}]}";

        private readonly InputDevice _device;

        public VirtualTrigger()
        {
            InputSystem.RegisterLayout(Layout);
            _device = InputSystem.AddDevice(LayoutName);
            InputSystem.SetDeviceUsage(_device, CommonUsages.RightHand);
        }

        public bool IsPressed => _device.GetChildControl<AxisControl>("trigger").ReadValue() > 0f;

        public void Set(bool pressed) =>
            InputSystem.QueueDeltaStateEvent(_device.GetChildControl<AxisControl>("trigger"), pressed ? 1f : 0f);

        public void Dispose()
        {
            InputSystem.RemoveDevice(_device);
            InputSystem.RemoveLayout(LayoutName);
        }
    }
}
#endif
