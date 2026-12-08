using Sena.Runtime;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Movimiento repetido: frotar una mancha hasta que desaparezca.</summary>
    public sealed class RubPractice : Practice
    {
        [SerializeField] private ToolItem sponge;
        [SerializeField] private Highlighter highlighter;
        [SerializeField] private RubSurface surface;

        protected override void SetUsable(bool usable)
        {
            sponge.SetGrabbable(usable);
            highlighter.Show(usable);
        }

        protected override void OnBegin()
        {
            sponge.Grabbed += OnGrabbed;
            surface.Cleaned += OnCleaned;
        }

        protected override void OnEnd()
        {
            sponge.Grabbed -= OnGrabbed;
            surface.Cleaned -= OnCleaned;
            sponge.Drop();
        }

        private void OnGrabbed(ToolItem _)
        {
            highlighter.Show(false);
            StopGuide();
        }

        private void OnCleaned(RubSurface _) => Complete();
    }
}
