using System;
using Sena.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Sena.Modulo.Diesel
{
    /// <summary>Avisa cuando se intenta pulsar un botón que todavía está inactivo.</summary>
    [RequireComponent(typeof(SafeButton))]
    public sealed class InactivePress : MonoBehaviour, IPointerClickHandler
    {
        public event Action Pressed;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!GetComponent<SafeButton>().Interactable) Pressed?.Invoke();
        }
    }
}
