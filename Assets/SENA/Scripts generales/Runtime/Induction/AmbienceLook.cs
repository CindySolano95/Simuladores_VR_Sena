using System;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Colores del domo y del piso en un momento del recorrido.</summary>
    [Serializable]
    public struct AmbienceLook
    {
        public Color top;
        [Tooltip("Color del horizonte; también es el borde del piso.")]
        public Color horizon;
        public Color floorCenter;
        public Color rings;
        [Tooltip("Franja del domo. Transparente: sin franja.")]
        public Color band;
    }
}
