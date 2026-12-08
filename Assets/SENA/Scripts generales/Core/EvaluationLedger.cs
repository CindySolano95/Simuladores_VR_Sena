using System;
using System.Collections.Generic;

namespace Sena.Core
{
    /// <summary>
    /// Registro de los eventos de un módulo. Aplica la misma regla a todos: primer intento 1,0;
    /// corregido o con pista 0,7; definitivo u omitido 0,0.
    /// </summary>
    public sealed class EvaluationLedger
    {
        private readonly EvaluationRules _rules;
        private readonly List<EvaluationEvent> _events = new List<EvaluationEvent>();
        private readonly Dictionary<string, EvaluationEvent> _byId = new Dictionary<string, EvaluationEvent>();

        public EvaluationLedger(EvaluationRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        public event Action<EvaluationEvent> EventResolved;
        public event Action<EvaluationEvent> EventFailed;

        public IReadOnlyList<EvaluationEvent> Events => _events;

        public void Add(EvaluationEvent item)
        {
            _byId.Add(item.Id, item);
            _events.Add(item);
        }

        public bool Contains(string id) => _byId.ContainsKey(id);

        public EvaluationEvent Get(string id) =>
            _byId.TryGetValue(id, out EvaluationEvent item) ? item : throw new KeyNotFoundException($"Evento no definido: {id}");

        public bool IsResolved(string id) => Get(id).Resolved;

        public FailOutcome Fail(string id)
        {
            EvaluationEvent item = Get(id);
            if (item.Resolved) return FailOutcome.Ignored;

            item.Failures++;
            EventFailed?.Invoke(item);
            if (item.Blocking) return FailOutcome.Blocked;
            if (item.Failures == 1) return FailOutcome.Warned;

            Resolve(item, 0.0);
            return FailOutcome.Definitive;
        }

        public void UseHint(string id)
        {
            EvaluationEvent item = Get(id);
            if (!item.Resolved) item.HintUsed = true;
        }

        public void Complete(string id)
        {
            EvaluationEvent item = Get(id);
            if (item.Resolved) return;
            bool assisted = item.Failures > 0 || item.HintUsed;
            Resolve(item, assisted ? _rules.correctedValue : _rules.correctValue);
        }

        /// <summary>Asigna un valor ya calculado, como el del tiempo.</summary>
        public void CompleteWithValue(string id, double value)
        {
            EvaluationEvent item = Get(id);
            if (!item.Resolved) Resolve(item, value);
        }

        /// <summary>Cierra la tarea: lo que no se realizó queda como omisión.</summary>
        public void CloseTask(int task)
        {
            foreach (EvaluationEvent item in _events)
            {
                if (item.Task != task || item.Resolved) continue;
                item.Omitted = true;
                Resolve(item, 0.0);
            }
        }

        private void Resolve(EvaluationEvent item, double value)
        {
            item.Value = value;
            item.Resolved = true;
            EventResolved?.Invoke(item);
        }
    }
}
