using System;
using Sena.Core;

namespace Sena.Interaction
{
    /// <summary>Elemento de la mesa de alistamiento.</summary>
    [Serializable]
    public sealed class KitEntry
    {
        public ToolItem item;
        /// <summary>Evento de selección. Si es un elemento incorrecto, se crea solo cuando lo eligen.</summary>
        public string eventId;
        public bool required = true;
        public ErrorType errorType = ErrorType.EquipmentUse;
    }
}
