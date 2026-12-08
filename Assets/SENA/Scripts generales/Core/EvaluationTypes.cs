namespace Sena.Core
{
    /// <summary>Las nueve variables de la matriz de valoración, en el orden de sus dimensiones.</summary>
    public enum EvaluationVariable
    {
        Preparation,     // Alistamiento
        Protocol,        // Protocolo
        Recording,       // Registro
        Interpretation,  // Interpretación
        Anomalies,       // Anomalías
        Pressure,        // Priorización y respuesta bajo presión
        Correction,      // Corrección de errores
        Transfer,        // Transferencia del aprendizaje
        Closure          // Orden y cierre
    }

    /// <summary>Tipos de error que se comparan entre tareas para calcular la transferencia.</summary>
    public enum ErrorType
    {
        None,
        Safety,
        EquipmentUse,
        Sequence,
        AnomalyOrDecision,
        Recording,
        OrderAndCleaning
    }

    public enum AffinityLevel { NeedsStrengthening, Medium, High }

    /// <summary>Respuesta del registro ante un intento incorrecto.</summary>
    public enum FailOutcome
    {
        /// <summary>Primer intento: se avisa y se permite corregir.</summary>
        Warned,
        /// <summary>Bloqueo: no se avanza hasta corregir.</summary>
        Blocked,
        /// <summary>Segundo intento: queda en cero y la tarea continúa.</summary>
        Definitive,
        /// <summary>El evento ya estaba resuelto.</summary>
        Ignored
    }
}
