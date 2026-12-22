using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>
    /// Limpiar sin frotar: con la asistencia, se escoge un paño con <see cref="AssistedCarry"/>, se señala la superficie
    /// y se sostiene el gatillo. Cada porción del gesto avanza la misma distancia que frotar a mano,
    /// así que tarda lo mismo. Sin un paño escogido, la superficie no responde al rayo.
    /// </summary>
    public sealed class AssistedRub : MonoBehaviour
    {
        [SerializeField] private AssistedCarry carry;
        [SerializeField] private RubSurface surface;
        [SerializeField] private AssistTarget target;

        private void OnEnable()
        {
            carry.ChosenChanged += Refresh;
            target.Worked += OnWorked;
            target.Completed += OnCompleted;
            surface.Cleaned += OnCleaned;
            Refresh(carry.Chosen);
        }

        private void OnDisable()
        {
            carry.ChosenChanged -= Refresh;
            target.Worked -= OnWorked;
            target.Completed -= OnCompleted;
            surface.Cleaned -= OnCleaned;
        }

        private void Refresh(ToolItem chosen) => target.enabled = !surface.IsClean && chosen != null && surface.Accepts(chosen);

        private void OnWorked(AssistTarget _, float portion) => surface.Rub(portion * surface.RequiredDistance);

        // Las porciones suman un gesto completo, pero el redondeo podría dejarla a un pelo de terminar.
        private void OnCompleted(AssistTarget _)
        {
            if (!surface.IsClean) surface.Rub(surface.RequiredDistance);
        }

        private void OnCleaned(RubSurface _) => target.enabled = false;
    }
}
