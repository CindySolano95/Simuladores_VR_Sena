using System;
using Sena.Interaction;

namespace Sena.Modulo.Diesel
{
    /// <summary>Elemento de protección personal que la persona se pone, con su evento.</summary>
    [Serializable]
    public sealed class ProtectionEntry
    {
        public WearableItem wearable;
        public string eventId;
    }
}
