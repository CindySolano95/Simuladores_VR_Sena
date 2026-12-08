using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Señalar un botón con el rayo y confirmarlo.</summary>
    public sealed class ButtonPractice : Practice
    {
        [SerializeField] private SafeButton button;

        protected override void OnBegin() => button.Clicked += Complete;
        protected override void OnEnd() => button.Clicked -= Complete;
    }
}
