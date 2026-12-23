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
        /// <summary>Deja en el registro un dato medido, como un tiempo de reacción. No cambia la valoración.</summary>
        void Note(string eventId, string detail, float seconds);
        /// <summary>
        /// Marca un paso del tablero como hecho cuando la tarea lo decide, no al resolverse sus eventos. Sirve donde marcarlo
        /// por la valoración delataría si algo salió bien. No cambia la valoración.
        /// </summary>
        void CheckStep(int step);
        /// <summary>
        /// Lleva a la persona a otro sitio de la misma tarea, con un fundido corto, y mueve con ella los paneles y el tablero.
        /// <paramref name="arrived"/> se llama al aclararse la vista, solo si la tarea sigue en curso. No detiene el reloj.
        /// </summary>
        void MoveTo(TaskSpots spots, System.Action arrived);
        /// <summary>Reinicia la espera de la pista.</summary>
        void ReportProgress();
        /// <summary>Los gestos se pueden completar con el rayo y el gatillo. No cambia intentos, tiempos ni valoración.</summary>
        bool AssistanceOn { get; }
        /// <summary>Detiene el reloj mientras se toma un elemento de reposición. Tiene un límite por tarea: después vuelve solo.</summary>
        void WaitForSupply();
        /// <summary>El elemento ya se tomó: el reloj vuelve a correr.</summary>
        void SupplyTaken();
    }
}
