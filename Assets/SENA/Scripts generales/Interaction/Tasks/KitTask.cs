using System;
using Sena.Core;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>
    /// Alistamiento: ponerse la protección y guardar lo correcto. Nada revela la respuesta;
    /// el primer cierre con pendientes avisa y el segundo es definitivo.
    /// </summary>
    public sealed class KitTask : TaskController
    {
        [SerializeField] private WearableItem protection;
        [SerializeField] private string protectionEventId;
        [SerializeField] private string sequenceEventId;
        [SerializeField] private KitEntry[] entries = Array.Empty<KitEntry>();
        [SerializeField] private DropZone kit;
        [SerializeField] private SafeButton closeButton;
        [SerializeField] private Highlighter kitHighlight;
        [SerializeField, TextArea] private string sequenceWarning;
        [SerializeField, TextArea] private string reviewWarning;

        private bool _reviewed;

        protected override void OnBegin()
        {
            kit.Placed += OnPlaced;
            protection.Worn += OnWorn;
            closeButton.Clicked += Close;
            if (protection.IsWorn) OnWorn();
        }

        protected override void OnEnd(bool timeUp)
        {
            kit.Placed -= OnPlaced;
            protection.Worn -= OnWorn;
            closeButton.Clicked -= Close;
            if (timeUp) Evaluate(final: true);
        }

        public override void ShowHint(string eventId) => kitHighlight.Show(true);

        private void OnWorn()
        {
            Context.Complete(protectionEventId);
            Context.Complete(sequenceEventId);
        }

        private void OnPlaced(DropZone zone, ToolItem item)
        {
            Context.ReportProgress();
            if (!protection.IsWorn) Context.Fail(sequenceEventId, sequenceWarning);
        }

        private void Close()
        {
            bool ready = Evaluate(_reviewed);
            if (ready || _reviewed)
            {
                Finish();
                return;
            }
            _reviewed = true;
            Context.Notify(reviewWarning);
        }

        /// <summary>Compara el kit con lo requerido. En la revisión final los pendientes quedan definitivos.</summary>
        private bool Evaluate(bool final)
        {
            bool ready = protection.IsWorn;
            if (!ready) Miss(protectionEventId, final);

            foreach (KitEntry entry in entries)
            {
                bool packed = kit.Contains(entry.item);
                if (!entry.required && packed) Context.AddEvent(entry.eventId, EvaluationVariable.Preparation, entry.errorType);
                if (packed != entry.required)
                {
                    ready = false;
                    Miss(entry.eventId, final);
                }
            }
            if (!ready && !final) return false;

            foreach (KitEntry entry in entries)
                if (kit.Contains(entry.item) == entry.required && Context.HasEvent(entry.eventId)) Context.Complete(entry.eventId);
            return ready;
        }

        private void Miss(string eventId, bool final)
        {
            FailOutcome outcome = Context.Fail(eventId, null);
            if (final && outcome == FailOutcome.Warned) Context.Fail(eventId, null);
        }
    }
}
