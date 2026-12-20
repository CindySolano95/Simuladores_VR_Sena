using System;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>
    /// Guantes puestos: las manos de la persona toman el material del guante, así los dedos siguen moviéndose.
    /// Al terminar la tarea vuelven a verse sin guantes.
    /// </summary>
    public sealed class GlovedHands : MonoBehaviour
    {
        [Tooltip("El material sin guante se guarda aquí: leerlo de la mano falla si otra estación ya le puso el suyo.")]
        [SerializeField] private HandSkin[] skins = Array.Empty<HandSkin>();
        [SerializeField] private Material glove;

        private void OnEnable()
        {
            foreach (HandSkin skin in skins) skin.renderer.sharedMaterial = glove;
        }

        private void OnDisable()
        {
            // Al cerrar la escena, la mano puede haberse destruido antes.
            foreach (HandSkin skin in skins)
                if (skin.renderer != null) skin.renderer.sharedMaterial = skin.bare;
        }
    }
}
