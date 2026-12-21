namespace Sena.Runtime
{
    /// <summary>Cuándo se pueden completar los gestos de un módulo con el rayo y el gatillo.</summary>
    public enum AssistanceMode
    {
        /// <summary>El módulo no lo ofrece, aunque el facilitador lo pida.</summary>
        Disabled,
        /// <summary>Solo si el facilitador lo pidió para esta persona.</summary>
        OnRequest,
        /// <summary>Siempre encendido. Sirve para revisar los gestos asistidos sin la tableta.</summary>
        Always
    }
}
