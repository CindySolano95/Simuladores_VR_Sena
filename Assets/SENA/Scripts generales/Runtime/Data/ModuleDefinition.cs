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
        [Tooltip("Completar los gestos con el rayo y el gatillo. Apagado mientras el módulo no tenga sus gestos asistidos.")]
        public AssistanceMode assistance;

        /// <summary>Lo que dice la voz en la pantalla de la misión.</summary>
        public string SpokenMission => $"{mission} {controls}".Trim();

        /// <param name="requested">El facilitador lo pidió para esta persona.</param>
        public bool UsesAssistance(bool requested) =>
            assistance == AssistanceMode.Always || (assistance == AssistanceMode.OnRequest && requested);
    }
}
