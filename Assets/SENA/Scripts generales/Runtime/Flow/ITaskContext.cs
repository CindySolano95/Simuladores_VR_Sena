using Sena.Core;

namespace Sena.Runtime
{
    /// <summary>Servicios que el flujo ofrece a una tarea mientras está activa.</summary>
    public interface ITaskContext
    {
        /// <summary>Registra un intento incorrecto y muestra el aviso.</summary>
        FailOutcome Fail(string eventId, string warning);
        void Complete(string eventId);
        bool IsResolved(string eventId);
        bool HasEvent(string eventId);
        /// <summary>Agrega un evento que solo existe si ocurre, como elegir un elemento incorrecto.</summary>
        void AddEvent(string eventId, EvaluationVariable variable, ErrorType errorType);
        void Notify(string message);
        /// <summary>Reinicia la espera de la pista.</summary>
        void ReportProgress();
    }
}
