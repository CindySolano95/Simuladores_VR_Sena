using Autohand;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>Disparador sobre la boca del frasco: avisa qué mano lo tocó.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class CapTouch : MonoBehaviour
    {
        [SerializeField] private SampleBottle bottle;

        private void OnTriggerEnter(Collider other) => bottle.Touch(other.GetComponentInParent<Hand>());
    }
}
