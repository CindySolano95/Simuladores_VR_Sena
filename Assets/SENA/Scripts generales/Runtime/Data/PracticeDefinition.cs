using System;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Textos de una práctica y botón del control que se resalta.</summary>
    [Serializable]
    public sealed class PracticeDefinition
    {
        public string title;
        [TextArea(2, 4)] public string instruction;
        public string button;
        public string buttonUse;
        [Tooltip("Punto del dibujo del control, en milímetros desde su esquina superior izquierda.")]
        public Vector2 highlight;
    }
}
