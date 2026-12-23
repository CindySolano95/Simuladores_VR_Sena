using System;
using System.Collections;
using System.Linq;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>
    /// Tarea 1: elegir entre diez elementos lo que va en la maleta, primero la protección y después los equipos.
    /// Nada revela qué elementos son correctos: el primer cierre con la maleta mal armada pide revisarla, sin decir qué
    /// falta, y el segundo es definitivo. A los segundos indicados suena el pito del vehículo.
    /// </summary>
    public sealed class FieldKitTask : TaskController
    {
        [SerializeField] private AmbientalParameters parameters;
        [Tooltip("Los diez elementos de la mesa. Los que no se piden solo crean su evento si se guardan.")]
        [SerializeField] private KitEntry[] entries = Array.Empty<KitEntry>();
        [Tooltip("Protección personal de la mesa, la correcta y las otras: lo primero que debe entrar a la maleta.")]
        [SerializeField] private ToolItem[] protection = Array.Empty<ToolItem>();
        [SerializeField] private string sequenceEventId;
        [SerializeField] private DropZone suitcase;
        [SerializeField] private SafeButton closeButton;
        [SerializeField] private HintLights hints;
        [Tooltip("Opcional: el pito. Sin sonido, el aviso igual se ve en el tablero.")]
        [SerializeField] private AudioSource horn;
        [Tooltip("Donde queda lo que entró a la maleta, para reponer en el río lo que faltó.")]
        [SerializeField] private FieldKitRecord record;
        [Tooltip("Qué elemento del río cubre cada objeto de la mesa. Los que no cubren ninguno no van aquí.")]
        [SerializeField] private KitSupply[] supplies = Array.Empty<KitSupply>();

        [Header("Avisos")]
        [SerializeField, TextArea] private string sequenceWarning;
        [Tooltip("Primer cierre con la maleta mal armada. No dice qué sobra ni qué falta.")]
        [SerializeField, TextArea] private string reviewWarning;
        [SerializeField, TextArea] private string hornNotice;

        private bool _reviewed;
        private bool _sequenceWarned;

        private bool IsProtection(ToolItem item) => Array.IndexOf(protection, item) >= 0;

        protected override void OnBegin()
        {
            suitcase.Placed += OnPacked;
            closeButton.Clicked += Close;
            StartCoroutine(SoundHorn());
        }

        protected override void OnEnd(bool timeUp)
        {
            suitcase.Placed -= OnPacked;
            closeButton.Clicked -= Close;
            if (timeUp) Evaluate(final: true);
            if (record != null)
                record.Kit.Record(supplies.Where(s => suitcase.Contains(s.item)).Select(s => (s.element, s.usable)));
        }

        public override void ShowHint(string eventId) => hints.Show(eventId);

        /// <summary>Lo que entra primero decide el orden. Un equipo antes que la protección se avisa una vez.</summary>
        private void OnPacked(DropZone zone, ToolItem item)
        {
            hints.Hide();
            Context.ReportProgress();
            if (Context.IsResolved(sequenceEventId)) return;
            if (IsProtection(item)) Context.Complete(sequenceEventId);
            else if (!_sequenceWarned)
            {
                _sequenceWarned = true;
                Context.Fail(sequenceEventId, sequenceWarning);
            }
        }

        private IEnumerator SoundHorn()
        {
            yield return Wait(parameters.kit.hornSeconds);
            if (horn != null && horn.clip != null) horn.Play();
            Context.Notify(hornNotice);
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

        /// <summary>Compara la maleta con lo requerido. En la revisión final los pendientes quedan definitivos.</summary>
        private bool Evaluate(bool final)
        {
            if (final && !Context.IsResolved(sequenceEventId)) Miss(sequenceEventId, true);

            bool ready = true;
            foreach (KitEntry entry in entries)
            {
                bool packed = suitcase.Contains(entry.item);
                if (!entry.required && packed) Context.AddEvent(entry.eventId, EvaluationVariable.Preparation, entry.errorType);
                if (packed != entry.required) ready = Miss(entry.eventId, final);
            }
            if (!ready && !final) return false;

            foreach (KitEntry entry in entries)
                if (suitcase.Contains(entry.item) == entry.required && Context.HasEvent(entry.eventId)) Context.Complete(entry.eventId);
            return ready;
        }

        /// <summary>Registra un pendiente. Devuelve siempre falso: la maleta no está lista.</summary>
        private bool Miss(string eventId, bool final)
        {
            FailOutcome outcome = Context.Fail(eventId, null);
            if (final && outcome == FailOutcome.Warned) Context.Fail(eventId, null);
            return false;
        }
    }
}
