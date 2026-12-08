namespace Sena.Core
{
    /// <summary>Una acción evaluada: qué mide, en qué tarea ocurre y cómo se resolvió.</summary>
    public sealed class EvaluationEvent
    {
        public EvaluationEvent(string id, int task, EvaluationVariable variable, ErrorType errorType,
            bool blocking = false, string actionKey = null)
        {
            Id = id;
            Task = task;
            Variable = variable;
            ErrorType = errorType;
            Blocking = blocking;
            ActionKey = string.IsNullOrEmpty(actionKey) ? id : actionKey;
        }

        public string Id { get; }
        public int Task { get; }
        public EvaluationVariable Variable { get; }
        public ErrorType ErrorType { get; }
        public bool Blocking { get; }

        /// <summary>Dos eventos con la misma clave son una sola acción y cuentan como un único error.</summary>
        public string ActionKey { get; }

        public int Failures { get; internal set; }
        public bool HintUsed { get; internal set; }
        public bool Resolved { get; internal set; }
        public bool Omitted { get; internal set; }
        public double Value { get; internal set; }

        public bool IsError => ErrorType != ErrorType.None && (Failures > 0 || (Resolved && Value <= 0.0));
    }
}
