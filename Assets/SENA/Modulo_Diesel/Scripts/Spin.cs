using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>Giro continuo, como el de una polea con el motor encendido.</summary>
    public sealed class Spin : MonoBehaviour
    {
        [SerializeField] private Vector3 axis = Vector3.up;
        [SerializeField] private float degreesPerSecond = 360f;

        private void Update() => transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
