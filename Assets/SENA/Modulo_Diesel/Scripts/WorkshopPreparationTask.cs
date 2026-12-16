using System;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>
    /// Tarea 1: protección personal, joyas a la bandeja, limpiador lejos de las chispas y herramientas al carro.
    /// Nada revela la respuesta al elegir. El primer cierre con pendientes avisa y el segundo es definitivo;
    /// el limpiador junto a las chispas se registra sin aviso, porque es criterio de seguridad.
    /// </summary>
    public sealed class WorkshopPreparationTask : TaskController
    {
        [Header("Protección personal")]
        [SerializeField] private ProtectionEntry[] protection = Array.Empty<ProtectionEntry>();
        [SerializeField] private string sequenceEventId;
        [SerializeField] private HandAccessory[] accessories = Array.Empty<HandAccessory>();
        [SerializeField] private DropZone personalTray;
        [SerializeField] private string accessoriesEventId;

        [Header("Área segura")]
        [SerializeField] private ToolItem cleaner;
        [SerializeField] private DropZone flammablesShelf;
        [SerializeField] private string flammablesEventId;

        [Header("Carro")]
        [SerializeField] private KitEntry[] entries = Array.Empty<KitEntry>();
        [SerializeField] private DropZone cart;
        [SerializeField] private SafeButton closeButton;
        [SerializeField] private Highlighter cartHighlight;
        [SerializeField] private Highlighter trayHighlight;

        [Header("Avisos")]
        [SerializeField, TextArea] private string sequenceWarning;
        [SerializeField, TextArea] private string reviewWarning;

        private bool _reviewed;

        private bool IsProtected => Array.TrueForAll(protection, p => p.wearable.IsWorn);
        private bool AreAccessoriesStored => Array.TrueForAll(accessories, a => personalTray.Contains(a.Item));

        protected override void OnBegin()
        {
            foreach (ProtectionEntry entry in protection) entry.wearable.Worn += OnWorn;
            personalTray.Placed += OnAccessoryStored;
            flammablesShelf.Placed += OnCleanerStored;
            cart.Placed += OnPacked;
            closeButton.Clicked += Close;
        }

        protected override void OnEnd(bool timeUp)
        {
            foreach (ProtectionEntry entry in protection) entry.wearable.Worn -= OnWorn;
            personalTray.Placed -= OnAccessoryStored;
            flammablesShelf.Placed -= OnCleanerStored;
            cart.Placed -= OnPacked;
            closeButton.Clicked -= Close;
            if (timeUp) Evaluate(final: true);
        }

        public override void ShowHint(string eventId) =>
            (eventId == accessoriesEventId ? trayHighlight : cartHighlight).Show(true);

        private void OnWorn()
        {
            Context.ReportProgress();
            foreach (ProtectionEntry entry in protection)
                if (entry.wearable.IsWorn) Context.Complete(entry.eventId);
            if (IsProtected) Context.Complete(sequenceEventId);
        }

        private void OnAccessoryStored(DropZone zone, ToolItem item)
        {
            Context.ReportProgress();
            trayHighlight.Show(false);
            if (AreAccessoriesStored) Context.Complete(accessoriesEventId);
        }

        private void OnCleanerStored(DropZone zone, ToolItem item) => Context.ReportProgress();

        private void OnPacked(DropZone zone, ToolItem item)
        {
            Context.ReportProgress();
            cartHighlight.Show(false);
            if (!IsProtected) Context.Fail(sequenceEventId, sequenceWarning);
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

        /// <summary>Compara el alistamiento con lo requerido. En la revisión final los pendientes quedan definitivos.</summary>
        private bool Evaluate(bool final)
        {
            EvaluateCleaner();

            bool ready = true;
            foreach (ProtectionEntry entry in protection)
                if (!entry.wearable.IsWorn) ready = Miss(entry.eventId, final);
            if (!AreAccessoriesStored) ready = Miss(accessoriesEventId, final);
            foreach (KitEntry entry in entries)
            {
                bool packed = cart.Contains(entry.item);
                if (!entry.required && packed) Context.AddEvent(entry.eventId, EvaluationVariable.Preparation, entry.errorType);
                if (packed != entry.required) ready = Miss(entry.eventId, final);
            }
            if (!ready && !final) return false;

            foreach (KitEntry entry in entries)
                if (cart.Contains(entry.item) == entry.required && Context.HasEvent(entry.eventId)) Context.Complete(entry.eventId);
            return ready;
        }

        private void EvaluateCleaner()
        {
            if (flammablesShelf.Contains(cleaner)) Context.Complete(flammablesEventId);
            else Miss(flammablesEventId, final: true);
        }

        /// <summary>Registra un pendiente. Devuelve siempre falso: el carro no está listo.</summary>
        private bool Miss(string eventId, bool final)
        {
            FailOutcome outcome = Context.Fail(eventId, null);
            if (final && outcome == FailOutcome.Warned) Context.Fail(eventId, null);
            return false;
        }
    }
}
