using System;
using Sena.Core;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Acción evaluada de una tarea, editable desde el Inspector.</summary>
    [Serializable]
    public sealed class EventDefinition
    {
        public string id;
        [Tooltip("Descripción interna para el reporte. El aspirante no la ve.")]
        public string label;
        [Tooltip("Posición en la lista visible de la tarea. -1 si no se muestra.")]
        public int step = -1;
        public EvaluationVariable variable;
        public ErrorType errorType;
        [Tooltip("No permite avanzar hasta corregir.")]
        public bool blocking;
        [Tooltip("Los eventos con la misma clave son una sola acción y cuentan como un único error.")]
        public string actionKey;
        [TextArea] public string hint;

        public EvaluationEvent ToEvent(int task) =>
            new EvaluationEvent(id, task, variable, errorType, blocking, actionKey);
    }
}
