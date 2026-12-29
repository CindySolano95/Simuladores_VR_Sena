using System;
using Sena.Core;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>
    /// Cierre: botar cada residuo en su caneca, limpiar los equipos sucios y dejarlos en su silueta, en el orden que se quiera.
    /// La caneca equivocada no se avisa, porque es lo que se evalúa: el residuo queda adentro y su evento, cerrado.
    /// El primer «Finalizar jornada» con pendientes pide revisar, sin decir qué; el segundo es definitivo. Un módulo puede
    /// sumarle trabajo propio antes del cierre: lo agrega a lo pendiente y a la conclusión.
    /// </summary>
    public class WasteClosingTask : TaskController
    {
        [SerializeField] private WasteEntry[] residues = Array.Empty<WasteEntry>();
        [Tooltip("Las tres canecas. Reciben cualquier residuo, para no revelar cuál es la correcta.")]
        [SerializeField] private DropZone[] bins = Array.Empty<DropZone>();
        [SerializeField] private ShelfEntry[] equipment = Array.Empty<ShelfEntry>();
        [SerializeField] private string cleanEventId;
        [SerializeField] private string shelfEventId;
        [SerializeField] private string finishEventId;
        [SerializeField] private SafeButton finishButton;
        [SerializeField] private HintLights hints;
        [Tooltip("Primer «Finalizar» con pendientes. No dice cuáles.")]
        [SerializeField, TextArea] private string pendingWarning;

        private bool _reviewed;
        private bool _storedDirty;

        private bool AllStored => Array.TrueForAll(equipment, e => e.place.Contains(e.item));
        private bool AllClean => Array.TrueForAll(equipment, e => e.IsClean);
        private bool AllDiscarded => Array.TrueForAll(residues, r => IsDiscarded(r.item));
        protected virtual bool IsDone => AllDiscarded && AllStored && AllClean;

        private bool IsDiscarded(ToolItem item) => Array.Exists(bins, b => b.Contains(item));

        protected override void OnBegin()
        {
            foreach (DropZone bin in bins) bin.Placed += OnDiscarded;
            foreach (ShelfEntry entry in equipment)
            {
                entry.place.Placed += OnStored;
                if (entry.dirt != null) entry.dirt.Cleaned += OnCleaned;
            }
            finishButton.Clicked += OnFinishPressed;
        }

        protected override void OnEnd(bool timeUp)
        {
            foreach (DropZone bin in bins) bin.Placed -= OnDiscarded;
            foreach (ShelfEntry entry in equipment)
            {
                entry.place.Placed -= OnStored;
                if (entry.dirt != null) entry.dirt.Cleaned -= OnCleaned;
            }
            finishButton.Clicked -= OnFinishPressed;
            if (timeUp) Conclude();
        }

        public override void ShowHint(string eventId) => hints.Show(eventId);

        protected void Advance()
        {
            hints.Hide();
            Context.ReportProgress();
        }

        /// <summary>Un residuo en la caneca equivocada queda registrado sin aviso: ya no se puede sacar.</summary>
        private void OnDiscarded(DropZone bin, ToolItem item)
        {
            Advance();
            WasteEntry entry = Array.Find(residues, r => r.item == item);
            if (entry == null || Context.IsResolved(entry.eventId)) return;
            if (bin == entry.bin) Context.Complete(entry.eventId);
            else Miss(entry.eventId, final: true);
        }

        private void OnCleaned(RubSurface surface)
        {
            Advance();
            ShelfEntry entry = Array.Find(equipment, e => e.dirt == surface);
            if (entry.cleanBorder != null) entry.cleanBorder.SetActive(true);
            Refresh();
        }

        /// <summary>Guardar un equipo sucio no se avisa: el borde naranja ya lo muestra. Si se limpia después, se corrige.</summary>
        private void OnStored(DropZone zone, ToolItem item)
        {
            Advance();
            ShelfEntry entry = Array.Find(equipment, e => e.place == zone);
            if (!entry.IsClean && !_storedDirty)
            {
                _storedDirty = true;
                Context.Fail(cleanEventId, null);
            }
            Refresh();
        }

        private void Refresh()
        {
            if (!AllStored) return;
            CompleteOnce(shelfEventId);
            if (AllClean) CompleteOnce(cleanEventId);
        }

        private void OnFinishPressed()
        {
            if (!IsDone && !_reviewed)
            {
                _reviewed = true;
                MarkPending();
                Context.Notify(pendingWarning);
                return;
            }
            Conclude();
            Finish();
        }

        /// <summary>Primera revisión: lo pendiente queda con un intento fallido y aún se puede corregir.</summary>
        protected virtual void MarkPending()
        {
            foreach (WasteEntry entry in residues)
                if (!IsDiscarded(entry.item)) Context.Fail(entry.eventId, null);
            if (!AllStored) Context.Fail(shelfEventId, null);
            if (!AllClean) Context.Fail(finishEventId, null);
        }

        /// <summary>Cierre: finalizar con un equipo sucio es error, y lo que quedó pendiente pasa a definitivo.</summary>
        protected virtual void Conclude()
        {
            if (AllClean) CompleteOnce(finishEventId);
            else Miss(finishEventId, final: true);
            foreach (string eventId in new[] { shelfEventId, cleanEventId })
                if (!Context.IsResolved(eventId)) Miss(eventId, final: true);
            foreach (WasteEntry entry in residues)
                if (!Context.IsResolved(entry.eventId)) Miss(entry.eventId, final: true);
        }

        protected void CompleteOnce(string eventId)
        {
            if (!Context.IsResolved(eventId)) Context.Complete(eventId);
        }

        protected void Miss(string eventId, bool final)
        {
            FailOutcome outcome = Context.Fail(eventId, null);
            if (final && outcome == FailOutcome.Warned) Context.Fail(eventId, null);
        }
    }

    /// <summary>Residuo de la jornada y la caneca que le corresponde.</summary>
    [Serializable]
    public sealed class WasteEntry
    {
        public ToolItem item;
        public DropZone bin;
        public string eventId;
    }

    /// <summary>Equipo que vuelve a su silueta del estante. Si está sucio, se limpia antes.</summary>
    [Serializable]
    public sealed class ShelfEntry
    {
        public ToolItem item;
        public DropZone place;
        [Tooltip("Opcional: la suciedad del equipo. Vacío si llega limpio.")]
        public RubSurface dirt;
        [Tooltip("Borde verde que aparece al quedar limpio.")]
        public GameObject cleanBorder;

        public bool IsClean => dirt == null || dirt.IsClean;
    }
}
