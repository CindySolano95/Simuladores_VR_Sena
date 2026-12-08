using System;

namespace Sena.Interaction
{
    /// <summary>Acción de cierre: dejar un objeto en su zona o limpiar una superficie.</summary>
    [Serializable]
    public sealed class ClosingStep
    {
        public string eventId;
        public DropZone zone;
        public RubSurface surface;
        public Highlighter highlight;

        public bool IsDone => zone != null ? zone.Count > 0 : surface.IsClean;
    }
}
