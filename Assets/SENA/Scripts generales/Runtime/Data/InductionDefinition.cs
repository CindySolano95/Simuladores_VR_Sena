using System.Collections.Generic;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Textos y tiempos de la bienvenida, el entrenamiento y el pasillo.</summary>
    [CreateAssetMenu(menuName = "SENA/Inducción", fileName = "Induccion")]
    public sealed class InductionDefinition : ScriptableObject
    {
        [Header("Bienvenida")]
        public string welcomeTitle;
        [TextArea(2, 4)] public string welcomeText;
        [TextArea(2, 5)] public string welcomeVoice;
        public string language = "Español";
        public string languageNote;

        [Header("Entrenamiento")]
        public List<PracticeDefinition> practices = new List<PracticeDefinition>();
        [Tooltip("Segundos sin lograrlo antes de repetir la silueta más despacio.")]
        [Min(5)] public float repeatAfterSeconds = 20f;
        [Min(1)] public int repeatsBeforeHelp = 2;
        [TextArea(1, 3)] public string helpText;
        public string menuTitle;
        [TextArea(3, 6)] public string menuText;

        [Header("Pausa de ajuste")]
        public string breakTitle;
        [TextArea(2, 4)] public string breakText;
        [TextArea(2, 4)] public string breakVoice;

        [Header("Pasillo")]
        [TextArea(2, 4)] public string hallwayVoice;
        [Tooltip("{0} es el nombre del módulo.")]
        public string nextVoice;
        public string finishedTitle;
        [TextArea(1, 3)] public string finishedText;
    }
}
