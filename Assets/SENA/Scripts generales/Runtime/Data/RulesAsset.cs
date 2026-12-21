using Sena.Core;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Rúbrica y tiempos de ayuda comunes a los cinco módulos.</summary>
    [CreateAssetMenu(menuName = "SENA/Reglas comunes", fileName = "Reglas")]
    public sealed class RulesAsset : ScriptableObject
    {
        public EvaluationRules evaluation = new EvaluationRules();
        [Min(1)] public float hintAfterSeconds = 30f;
        [Min(1)] public float repeatHintAfterSeconds = 45f;
        [Tooltip("Cuánto puede esperar el reloj, sumando toda la tarea, a que se tomen los elementos de reposición. Después vuelve a correr solo.")]
        [Min(1)] public float supplyWaitSeconds = 60f;
    }
}
