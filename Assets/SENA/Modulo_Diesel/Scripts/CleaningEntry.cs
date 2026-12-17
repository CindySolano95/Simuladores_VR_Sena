using System;
using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>Equipo que se limpia antes de guardarlo al cerrar el servicio.</summary>
    [Serializable]
    public sealed class CleaningEntry
    {
        public ToolItem item;
        [Tooltip("Suciedad del equipo.")]
        public RubSurface dirt;
        public string eventId;
    }
}
