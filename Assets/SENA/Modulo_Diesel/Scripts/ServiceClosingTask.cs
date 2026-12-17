using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>
    /// Tarea 5: desechar los pernos, limpiar y guardar los equipos, retirar la herramienta olvidada y completar
    /// la orden de trabajo. Se puede hacer en cualquier orden.
    /// </summary>
    public sealed class ServiceClosingTask : TaskController
    {
        private const string ClearEngine = "MOT.T5.E07";
        private const string WorkOrder = "MOT.T5.E08";
        private const string DirtyWarning = "¡Atención! La suciedad puede dañar la calibración de los equipos de precisión.";

        [SerializeField] private HintLights hints;
        [SerializeField] private StorageEntry[] entries = Array.Empty<StorageEntry>();
        [SerializeField] private CleaningEntry[] cleanings = Array.Empty<CleaningEntry>();

        [Header("Cajón")]
        [SerializeField] private ToolItem manual;
        [SerializeField] private Transform drawer;
        [Tooltip("Posición local del cajón cerrado. En la escena empieza abierto.")]
        [SerializeField] private Vector3 drawerClosed;

        [Header("Herramienta olvidada en el motor")]
        [SerializeField] private ToolItem forgotten;
        [SerializeField] private Highlighter forgottenHighlight;
        [SerializeField] private DropZone forgottenPlace;

        [Header("Cierre")]
        [SerializeField] private RecordForm workOrder;
        [SerializeField] private SafeButton finishButton;
        [SerializeField] private InactivePress finishAttempt;

        private bool EngineIsClear => forgottenPlace.Contains(forgotten) || Context.IsResolved(ClearEngine);

        private void Start() => forgottenPlace.IsOpen = false;

        protected override void OnBegin()
        {
            foreach (StorageEntry entry in entries)
            {
                entry.item.Grabbed += OnGrabbed;
                entry.item.Released += OnReleased;
                entry.place.Placed += OnStored;
            }
            foreach (CleaningEntry cleaning in cleanings) cleaning.dirt.Cleaned += OnCleaned;
            forgotten.Grabbed += OnForgottenGrabbed;
            forgottenPlace.Placed += OnForgottenStored;
            workOrder.Changed += OnOrderChanged;
            finishButton.Clicked += OnFinishPressed;
            finishAttempt.Pressed += OnFinishAttempted;
            Refresh();
        }

        protected override void OnEnd(bool timeUp)
        {
            foreach (StorageEntry entry in entries)
            {
                entry.item.Grabbed -= OnGrabbed;
                entry.item.Released -= OnReleased;
                entry.place.Placed -= OnStored;
                entry.placeHighlight.Show(false);
            }
            foreach (CleaningEntry cleaning in cleanings) cleaning.dirt.Cleaned -= OnCleaned;
            forgotten.Grabbed -= OnForgottenGrabbed;
            forgottenPlace.Placed -= OnForgottenStored;
            workOrder.Changed -= OnOrderChanged;
            finishButton.Clicked -= OnFinishPressed;
            finishAttempt.Pressed -= OnFinishAttempted;
        }

        public override void ShowHint(string eventId) => hints.Show(eventId);

        private void Advance()
        {
            hints.Hide();
            Context.ReportProgress();
            Refresh();
        }

        /// <summary>«Finalizar» espera el motor despejado y la orden llena. Con la orden llena, lo olvidado en el motor brilla.</summary>
        private void Refresh()
        {
            finishButton.Interactable = EngineIsClear && workOrder.IsComplete;
            forgottenHighlight.Show(!EngineIsClear && workOrder.IsComplete);
        }

        private StorageEntry EntryOf(ToolItem item) => Array.Find(entries, e => e.item == item);

        private bool IsPending(CleaningEntry cleaning) => !cleaning.dirt.IsClean && !Context.IsResolved(cleaning.eventId);

        // ---------- Limpieza y guardado ----------

        private void OnGrabbed(ToolItem item) => EntryOf(item).placeHighlight.Show(true);

        private void OnReleased(ToolItem item) => EntryOf(item).placeHighlight.Show(false);

        private void OnCleaned(RubSurface surface)
        {
            Context.Complete(Array.Find(cleanings, c => c.dirt == surface).eventId);
            Advance();
        }

        /// <summary>El primer intento de guardar un equipo sucio lo devuelve a la mesa para limpiarlo.</summary>
        private void OnStored(DropZone zone, ToolItem item)
        {
            StorageEntry entry = EntryOf(item);
            CleaningEntry cleaning = Array.Find(cleanings, c => c.item == item);
            if (cleaning != null && IsPending(cleaning) && Context.Fail(cleaning.eventId, DirtyWarning) == FailOutcome.Warned)
            {
                StartCoroutine(TakeBack(item));
                return;
            }
            item.SetGrabbable(false);
            Context.Complete(entry.eventId);
            if (item == manual) StartCoroutine(CloseDrawer());
            Advance();
        }

        private static IEnumerator TakeBack(ToolItem item)
        {
            yield return null;
            item.GoHome();
        }

        private IEnumerator CloseDrawer()
        {
            manual.transform.SetParent(drawer, true);
            Vector3 open = drawer.localPosition;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
            {
                drawer.localPosition = Vector3.Lerp(open, drawerClosed, t);
                yield return null;
            }
            drawer.localPosition = drawerClosed;
        }

        // ---------- Inspección final del motor ----------

        private void OnForgottenGrabbed(ToolItem item) => forgottenPlace.IsOpen = true;

        private void OnForgottenStored(DropZone zone, ToolItem item)
        {
            item.SetGrabbable(false);
            Context.Complete(ClearEngine);
            Advance();
        }

        // ---------- Orden de trabajo y cierre ----------

        private void OnOrderChanged() => Advance();

        private void OnFinishAttempted()
        {
            if (EngineIsClear)
            {
                Context.Notify("Completa los cuatro campos de la orden de trabajo.");
                return;
            }
            Context.Fail(ClearEngine, "Quedó una herramienta sobre el motor. Retírala antes de finalizar.");
            Refresh();
            forgottenHighlight.Show(!EngineIsClear);
        }

        private void OnFinishPressed()
        {
            if (workOrder.IsCorrect) Context.Complete(WorkOrder);
            // Todo lo pendiente se avisa a la vez: la persona lo corrige y vuelve a pulsar.
            bool canCorrect = false;
            foreach ((string eventId, string warning) in Pending().ToArray())
                canCorrect |= Context.Fail(eventId, canCorrect ? null : warning) == FailOutcome.Warned;
            if (!canCorrect) Finish();
        }

        private IEnumerable<(string eventId, string warning)> Pending()
        {
            foreach (CleaningEntry cleaning in cleanings)
                if (IsPending(cleaning)) yield return (cleaning.eventId, DirtyWarning);
            foreach (StorageEntry entry in entries)
                if (!Context.IsResolved(entry.eventId)) yield return (entry.eventId, entry.missingWarning);
            if (!Context.IsResolved(WorkOrder)) yield return (WorkOrder, "Revisa la orden de trabajo: compara cada campo con lo que hiciste en el servicio.");
        }
    }
}
