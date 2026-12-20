using System;
using System.Collections.Generic;
using System.Linq;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>
    /// Tarea 1: overol y botas puestos, joyas a la bandeja, limpiador lejos de las chispas, y gafas, guantes y herramientas al carro.
    /// Las gafas y los guantes se guardan aquí y se ponen al trabajar en el motor.
    /// Nada revela qué herramientas son correctas. El primer cierre con pendientes avisa y el segundo es definitivo;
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
        [Tooltip("Protección que se guarda para usarla en el motor.")]
        [SerializeField] private KitEntry[] packedProtection = Array.Empty<KitEntry>();
        [SerializeField] private KitEntry[] entries = Array.Empty<KitEntry>();
        [SerializeField] private DropZone cart;
        [SerializeField] private SafeButton closeButton;
        [SerializeField] private HintLights hints;

        [Header("Avisos")]
        [SerializeField, TextArea] private string sequenceWarning;
        [Tooltip("Primer cierre con protección pendiente. {0}: lo que falta.")]
        [SerializeField, TextArea] private string missingWarning;
        [Tooltip("Primer cierre con las herramientas mal elegidas. No dice cuáles.")]
        [SerializeField, TextArea] private string toolsWarning;

        private bool _reviewed;

        private bool IsProtected => Array.TrueForAll(protection, p => p.wearable.IsWorn);
        private bool AreAccessoriesStored => Array.TrueForAll(accessories, a => personalTray.Contains(a.Item));
        private bool AreToolsRight => Array.TrueForAll(entries, e => cart.Contains(e.item) == e.required);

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

        public override void ShowHint(string eventId) => hints.Show(eventId);

        private void Advance()
        {
            hints.Hide();
            Context.ReportProgress();
        }

        private void OnWorn()
        {
            Advance();
            foreach (ProtectionEntry entry in protection)
                if (entry.wearable.IsWorn) Context.Complete(entry.eventId);
            if (IsProtected) Context.Complete(sequenceEventId);
        }

        private void OnAccessoryStored(DropZone zone, ToolItem item)
        {
            Advance();
            if (AreAccessoriesStored) Context.Complete(accessoriesEventId);
        }

        private void OnCleanerStored(DropZone zone, ToolItem item)
        {
            Advance();
            Context.Complete(flammablesEventId);
        }

        private void OnPacked(DropZone zone, ToolItem item)
        {
            Advance();
            KitEntry gear = Array.Find(packedProtection, e => e.item == item);
            if (gear != null) Context.Complete(gear.eventId);
            else if (!IsProtected) Context.Fail(sequenceEventId, sequenceWarning);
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
            Context.Notify(PendingWarning());
        }

        /// <summary>Nombra la protección que falta. De las herramientas solo pide revisarlas: elegirlas es parte de la prueba.</summary>
        private string PendingWarning()
        {
            IEnumerable<string> missing = protection.Where(e => !e.wearable.IsWorn).Select(e => e.wearable.GetComponent<ToolItem>())
                .Concat(accessories.Select(a => a.Item).Where(i => !personalTray.Contains(i)))
                .Concat(packedProtection.Select(e => e.item).Where(i => !cart.Contains(i)))
                .Select(i => i.DisplayName.ToLowerInvariant());
            string names = string.Join(", ", missing);
            if (names.Length == 0) return toolsWarning;
            string warning = string.Format(missingWarning, names);
            return AreToolsRight ? warning : $"{warning} {toolsWarning}";
        }

        /// <summary>Compara el alistamiento con lo requerido. En la revisión final los pendientes quedan definitivos.</summary>
        private bool Evaluate(bool final)
        {
            EvaluateCleaner();

            bool ready = true;
            foreach (ProtectionEntry entry in protection)
                if (!entry.wearable.IsWorn) ready = Miss(entry.eventId, final);
            if (!AreAccessoriesStored) ready = Miss(accessoriesEventId, final);
            foreach (KitEntry entry in packedProtection)
                if (!cart.Contains(entry.item)) ready = Miss(entry.eventId, final);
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
