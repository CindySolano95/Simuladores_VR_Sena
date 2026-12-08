using Sena.Runtime;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Agarrar un objeto y soltarlo en su lugar.</summary>
    public sealed class PlacePractice : Practice
    {
        [SerializeField] private ToolItem item;
        [SerializeField] private Highlighter highlighter;
        [SerializeField] private DropZone zone;

        protected override void SetUsable(bool usable)
        {
            item.SetGrabbable(usable);
            highlighter.Show(usable);
        }

        protected override void OnBegin()
        {
            item.Grabbed += OnGrabbed;
            zone.Placed += OnPlaced;
        }

        protected override void OnEnd()
        {
            item.Grabbed -= OnGrabbed;
            zone.Placed -= OnPlaced;
            item.Drop();
        }

        private void OnGrabbed(ToolItem _)
        {
            highlighter.Show(false);
            StopGuide();
        }

        private void OnPlaced(DropZone _, ToolItem __) => Complete();
    }
}
