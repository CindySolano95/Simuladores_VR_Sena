using System;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Orden y cierre en cualquier orden. El primer «Finalizar» con pendientes los ilumina; el segundo cierra.</summary>
    public sealed class ClosingTask : TaskController
    {
        [SerializeField] private ClosingStep[] steps = Array.Empty<ClosingStep>();
        [SerializeField] private SafeButton finishButton;
        [SerializeField, TextArea] private string pendingWarning;

        private bool _reviewed;

        protected override void OnBegin()
        {
            finishButton.Clicked += TryFinish;
            foreach (ClosingStep step in steps)
            {
                if (step.zone != null) step.zone.Placed += OnPlaced;
                else step.surface.Cleaned += OnCleaned;
            }
        }

        protected override void OnEnd(bool timeUp)
        {
            finishButton.Clicked -= TryFinish;
            foreach (ClosingStep step in steps)
            {
                if (step.zone != null) step.zone.Placed -= OnPlaced;
                else step.surface.Cleaned -= OnCleaned;
            }
        }

        public override void ShowHint(string eventId) =>
            Array.Find(steps, s => s.eventId == eventId)?.highlight.Show(true);

        private void OnPlaced(DropZone zone, ToolItem item) => Complete(Array.Find(steps, s => s.zone == zone));
        private void OnCleaned(RubSurface surface) => Complete(Array.Find(steps, s => s.surface == surface));

        private void Complete(ClosingStep step)
        {
            step.highlight.Show(false);
            Context.Complete(step.eventId);
            if (Array.TrueForAll(steps, s => s.IsDone)) Finish();
        }

        private void TryFinish()
        {
            if (Array.TrueForAll(steps, s => s.IsDone)) return;
            if (_reviewed)
            {
                Finish();
                return;
            }
            _reviewed = true;
            Context.Notify(pendingWarning);
            foreach (ClosingStep step in steps)
            {
                if (step.IsDone) continue;
                Context.Fail(step.eventId, null);
                step.highlight.Show(true);
            }
        }
    }
}
