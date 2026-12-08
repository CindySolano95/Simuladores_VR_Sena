using System;
using Autohand;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Marca que se activa al tocarla con la mano.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class TouchTarget : MonoBehaviour
    {
        public event Action Touched;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<Hand>() != null) Touch();
        }

        public void Touch() => Touched?.Invoke();
    }
}
