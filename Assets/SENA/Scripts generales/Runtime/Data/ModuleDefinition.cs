using UnityEngine;

namespace Sena.Runtime
{
    [CreateAssetMenu(menuName = "SENA/Módulo", fileName = "Modulo")]
    public sealed class ModuleDefinition : ScriptableObject
    {
        [Tooltip("Código corto que encabeza los identificadores, por ejemplo SIS.")]
        public string code;
        public string title;
        public string role;
        [TextArea(2, 4)] public string mission;
        [TextArea(1, 3)] public string controls;
        public string startLabel = "Comenzar jornada";
        [Tooltip("Nota que acompaña el resultado.")]
        [TextArea(2, 6)] public string closing;
        [Tooltip("Mensaje de descanso después del resultado.")]
        public string restTitle;
        [TextArea(2, 4)] public string restMessage;
    }
}
