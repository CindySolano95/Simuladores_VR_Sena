using System.Collections.Generic;
using UnityEngine;

namespace Sena.Runtime
{
    [CreateAssetMenu(menuName = "SENA/Tarea", fileName = "Tarea")]
    public sealed class TaskDefinition : ScriptableObject
    {
        public string title;
        [Tooltip("Momento de la jornada, por ejemplo Alistamiento.")]
        public string moment;
        [Tooltip("Estación y acción que se muestran en el recorrido del módulo.")]
        public string place;
        public string placeDetail;
        [TextArea(3, 8)] public string instruction;
        [Min(1)] public int goalSeconds = 60;
        [Tooltip("Lista que se va marcando durante la tarea.")]
        public List<string> steps = new List<string>();
        public List<EventDefinition> events = new List<EventDefinition>();
    }
}
