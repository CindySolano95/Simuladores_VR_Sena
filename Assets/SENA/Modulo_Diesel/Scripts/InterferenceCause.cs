using System;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>Cómo se muestra en el monitor cada interferencia del catálogo.</summary>
    [Serializable]
    public sealed class InterferenceCause
    {
        [Tooltip("Identificador de la variante en Parametros_Diesel.")]
        public string id;
        public Sprite icon;
        public string text;
    }
}
