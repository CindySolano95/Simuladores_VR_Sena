using System;
using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>Objeto que se guarda o se desecha al cerrar el servicio, con su lugar.</summary>
    [Serializable]
    public sealed class StorageEntry
    {
        public ToolItem item;
        public DropZone place;
        [Tooltip("Brilla mientras la persona sostiene el objeto.")]
        public Highlighter placeHighlight;
        public string eventId;
        [Tooltip("Aviso si se intenta finalizar sin guardarlo.")]
        public string missingWarning;
    }
}
