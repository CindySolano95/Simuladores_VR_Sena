using System;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Lo único que el flujo necesita del jugador, sin depender de la librería de manos.</summary>
    public abstract class PlayerRig : MonoBehaviour
    {
        /// <summary>Botón de menú del control izquierdo.</summary>
        public abstract event Action MenuPressed;

        /// <summary>La persona acaba de calibrar su posición y su altura.</summary>
        public abstract event Action Calibrated;

        /// <summary>Altura de los ojos sobre el piso; cambia si la persona está sentada o de pie.</summary>
        public abstract float EyeHeight { get; }
        public abstract void MoveTo(Transform target);
        public abstract void Vibrate(float seconds = 0.15f, float amplitude = 0.6f);
    }
}
