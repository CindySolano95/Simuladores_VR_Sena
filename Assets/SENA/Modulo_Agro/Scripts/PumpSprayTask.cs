using System;
using System.Collections.Generic;
using System.Linq;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using TMPro;
using UnityEngine;

namespace Sena.Modulo.Agro
{
    /// <summary>
    /// Tarea 4 en dos paradas. En la mesa se verifica la bomba: tapa, fugas y presión con la palanca. Con eso la persona se
    /// la pone y pasa al surco, donde hace la prueba fuera del surco y las dos aplicaciones con la lanza. Si la boquilla se
    /// obstruye, vuelve a la mesa a despresurizar, limpiarla con el cepillo y dar presión de nuevo. La lógica la lleva
    /// <see cref="SprayJob"/>; aquí solo se lee la mano y se muestra lo que pasa.
    /// </summary>
    public sealed class PumpSprayTask : TaskController
    {
        private enum Place { Table, Furrow, Service }

        /// <summary>Un bombeo por toque: la mano entra a la palanca con varios dedos a la vez.</summary>
        private const float StrokeSeconds = 0.35f;

        [SerializeField] private AgroParameters parameters;
        [SerializeField] private HintLights hints;

        [Header("Mesa")]
        [Tooltip("Copia de la bomba con su lanza: se ve en la mesa y no mientras se aplica, porque la persona la lleva puesta.")]
        [SerializeField] private GameObject pumpOnTable;
        [SerializeField] private TouchTarget lid;
        [SerializeField] private TouchTarget leaks;
        [SerializeField] private TouchTarget lever;
        [SerializeField] private TouchTarget reliefValve;
        [Tooltip("Boquilla de la bomba en la mesa: se limpia con el cepillo cuando se obstruye.")]
        [SerializeField] private RubSurface nozzleDirt;
        [Tooltip("Muestra la presión y el estado de la verificación.")]
        [SerializeField] private TMP_Text gauge;

        [Header("Surco")]
        [SerializeField] private TaskSpots furrowSpots;
        [Tooltip("La lanza con su soporte y las marcas del surco: solo se ven en el surco.")]
        [SerializeField] private GameObject furrowKit;
        [SerializeField] private ToolItem lance;
        [SerializeField] private HeldTrigger trigger;
        [SerializeField] private ParticleSystem spray;
        [SerializeField] private Collider furrow;
        [SerializeField] private Collider testArea;
        [SerializeField] private TimedInterference[] interferences = Array.Empty<TimedInterference>();
        [Tooltip("Con la asistencia: sostener el gatillo sobre la marca de prueba o sobre el surco vale como apretar la lanza ahí.")]
        [SerializeField] private AssistedHold testHold;
        [SerializeField] private AssistedHold furrowHold;

        [Header("Eventos")]
        [SerializeField] private string verifyEventId;
        [Tooltip("Uno por condición adversa, en el orden en que aparecen.")]
        [SerializeField] private string[] adverseEventIds = Array.Empty<string>();
        [SerializeField] private string cleanEventId;
        [SerializeField] private string faceEventId;
        [SerializeField] private string appliedEventId;

        [Header("Avisos")]
        [SerializeField, TextArea] private string tooEarlyWarning;
        [SerializeField, TextArea] private string faceWarning;
        [SerializeField, TextArea] private string calibratedNotice;
        [SerializeField, TextArea] private string nextNotice;
        [SerializeField, TextArea] private string blockedNotice;

        private SprayJob _job;
        /// <summary>La mesa es la parada propia de la tarea: se vuelve a ella si la boquilla se tapa.</summary>
        private TaskSpots _tableSpots;
        private Place _place;
        private Transform _head;
        private bool _spraying;
        private bool _serviceDue;
        private NozzleZone _assistZone;
        private float _lastStroke = float.NegativeInfinity;
        private int _adverseShown;
        // Si llegó a aplicar: solo entonces la cara que nunca se acercó cuenta como cuidada.
        private bool _sprayed;
        private string _blockedEvent;
        private readonly Dictionary<string, string> _adverseEvents = new Dictionary<string, string>();

        public SprayJob Job => _job;

        private SpraySettings Settings => parameters.spray;

        private void Start()
        {
            enabled = _job != null;
            if (_job == null) ShowPlace(Place.Table);
        }

        protected override void OnBegin()
        {
            IReadOnlyList<PlannedInterference> plan = SprayJob.Plan(Settings, SeededRandom.NewSeed(), LastInterferences.Load(SpraySettings.LastInterferencesKey));
            LastInterferences.Save(SpraySettings.LastInterferencesKey, plan.Select(p => p.Id));
            _job = new SprayJob(Settings, plan);
            _job.Raised += OnSprayEvent;
            _adverseShown = 0;
            _sprayed = false;
            _adverseEvents.Clear();
            _blockedEvent = null;
            _serviceDue = false;
            _head = Camera.main != null ? Camera.main.transform : null;
            _tableSpots = new TaskSpots(PlayerSpot, PanelSpot, HudSpot, NoticeSpot);

            lid.Touched += _job.CheckLid;
            leaks.Touched += _job.CheckLeaks;
            lever.Touched += OnLever;
            reliefValve.Touched += _job.Depressurize;
            nozzleDirt.Cleaned += OnNozzleCleaned;
            trigger.Pressed += _job.PressTrigger;
            trigger.Released += _job.ReleaseTrigger;
            lance.Released += OnLanceReleased;
            RunningChanged += OnRunningChanged;
            _assistZone = NozzleZone.None;
            foreach (AssistedHold hold in AssistHolds)
            {
                hold.Pressed += OnAssistPressed;
                hold.Released += OnAssistReleased;
            }

            SetNozzleCleanable(false);
            ShowPlace(Place.Table);
            ShowGauge();
            enabled = true;
        }

        protected override void OnEnd(bool timeUp)
        {
            if (_job != null)
            {
                lid.Touched -= _job.CheckLid;
                leaks.Touched -= _job.CheckLeaks;
                lever.Touched -= OnLever;
                reliefValve.Touched -= _job.Depressurize;
                trigger.Pressed -= _job.PressTrigger;
                trigger.Released -= _job.ReleaseTrigger;
                _job.Raised -= OnSprayEvent;
                Conclude();
            }
            nozzleDirt.Cleaned -= OnNozzleCleaned;
            lance.Released -= OnLanceReleased;
            RunningChanged -= OnRunningChanged;
            foreach (AssistedHold hold in AssistHolds)
            {
                hold.Pressed -= OnAssistPressed;
                hold.Released -= OnAssistReleased;
                hold.Release();
                hold.Target.enabled = false;
            }
            _assistZone = NozzleZone.None;
            foreach (TimedInterference interference in interferences) interference.Stop();
            SetSpraying(false);
            _job = null;
            enabled = false;
        }

        public override void ShowHint(string eventId) => hints.Show(eventId);

        private void Update()
        {
            if (!IsRunning) return;
            if (_place == Place.Furrow && lance.IsHeld)
            {
                Vector3 nozzle = lance.Tip.position;
                _job.SetZone(ZoneOf(nozzle));
                if (_head != null) _job.SetFaceDistance(Vector3.Distance(nozzle, _head.position));
            }
            else _job.SetZone(_place == Place.Furrow ? _assistZone : NozzleZone.None);
            _job.Tick(Time.deltaTime);
            // La última aplicación cierra la tarea.
            if (_job == null) return;
            SetSpraying(_job.IsSpraying);
            if (!_serviceDue) return;
            _serviceDue = false;
            GoToService();
        }

        /// <summary>La boquilla dentro de la marca de prueba o sobre el surco. La prueba gana si toca las dos.</summary>
        private NozzleZone ZoneOf(Vector3 nozzle)
        {
            if (Inside(testArea, nozzle)) return NozzleZone.Test;
            return Inside(furrow, nozzle) ? NozzleZone.Furrow : NozzleZone.None;
        }

        private static bool Inside(Collider area, Vector3 point) => (area.ClosestPoint(point) - point).sqrMagnitude < 1e-6f;

        private void OnRunningChanged()
        {
            if (_job == null) return;
            if (IsRunning) _job.Resume();
            else _job.Pause();
            foreach (TimedInterference interference in interferences) interference.SetPaused(!IsRunning);
            SetSpraying(_job.IsSpraying);
        }

        private void OnLanceReleased(ToolItem item) => _job?.SetZone(NozzleZone.None);

        private AssistedHold[] AssistHolds => new[] { testHold, furrowHold }.Where(h => h != null).ToArray();

        /// <summary>Con la asistencia, el gatillo se aprieta con la boquilla en la zona señalada, como con la lanza en la mano.</summary>
        private void OnAssistPressed(AssistedHold hold)
        {
            if (_job == null || _place != Place.Furrow) return;
            _assistZone = hold == testHold ? NozzleZone.Test : NozzleZone.Furrow;
            _job.SetZone(_assistZone);
            _job.PressTrigger();
        }

        private void OnAssistReleased(AssistedHold hold)
        {
            _assistZone = NozzleZone.None;
            if (_job == null) return;
            _job.ReleaseTrigger();
            _job.SetZone(NozzleZone.None);
        }

        private void OnLever()
        {
            if (Time.time - _lastStroke < StrokeSeconds) return;
            _lastStroke = Time.time;
            _job.Stroke();
        }

        private void OnNozzleCleaned(RubSurface surface) => _job?.Clean();

        private void OnSprayEvent(SprayEvent item)
        {
            switch (item.Kind)
            {
                case SprayEventKind.LidChecked:
                case SprayEventKind.LeaksChecked:
                case SprayEventKind.Stroke:
                case SprayEventKind.Pressurized:
                    ShowGauge();
                    Context.ReportProgress();
                    TryLeaveTable();
                    break;
                case SprayEventKind.Depressurized:
                    ShowGauge();
                    SetNozzleCleanable(_job.IsBlocked);
                    break;
                case SprayEventKind.Calibrated:
                    Context.Complete(verifyEventId);
                    Context.CheckStep(0);
                    Context.Notify(calibratedNotice);
                    ShowGauge();
                    break;
                case SprayEventKind.TooEarly:
                    Context.Fail(verifyEventId, tooEarlyWarning);
                    break;
                case SprayEventKind.Started:
                    _sprayed = true;
                    hints.Hide();
                    Context.ReportProgress();
                    break;
                case SprayEventKind.InterferenceShown:
                    OnAdverse(item.InterferenceId);
                    break;
                case SprayEventKind.InterferenceReleased:
                    Context.Note(AdverseEvent(item.InterferenceId), item.InterferenceId, (float)item.ReactionSeconds);
                    Context.Complete(AdverseEvent(item.InterferenceId));
                    // Se va a la mesa en el siguiente cuadro: soltar la lanza ahora volvería a entrar a la lógica mientras avisa.
                    if (item.InterferenceId == SpraySettings.Blocked) _serviceDue = true;
                    break;
                case SprayEventKind.InterferenceIgnored:
                    Miss(AdverseEvent(item.InterferenceId));
                    if (item.InterferenceId == SpraySettings.Blocked) _serviceDue = true;
                    break;
                case SprayEventKind.Cleaned:
                    Context.Complete(cleanEventId);
                    ShowGauge();
                    SetNozzleCleanable(false);
                    break;
                case SprayEventKind.TooClose:
                    Context.Fail(faceEventId, faceWarning);
                    break;
                case SprayEventKind.Applied:
                    Context.CheckStep(item.Application + 1);
                    Context.ReportProgress();
                    if (!_job.IsDone) Context.Notify(nextNotice);
                    break;
                case SprayEventKind.Finished:
                    Context.Complete(appliedEventId);
                    SetSpraying(false);
                    Finish();
                    break;
            }
            if (_job != null && _place == Place.Service && !_job.IsBlocked && _job.IsPressurized) GoToFurrow();
        }

        /// <summary>Con la tapa y las fugas revisadas y la presión de trabajo, se la pone y pasa al surco.</summary>
        private void TryLeaveTable()
        {
            if (_place == Place.Table && _job.LidChecked && _job.LeaksChecked && _job.IsPressurized) GoToFurrow();
        }

        private void GoToFurrow()
        {
            ShowPlace(Place.Furrow);
            Context.MoveTo(furrowSpots, null);
        }

        /// <summary>La boquilla se tapó: vuelve a la mesa con la bomba para despresurizar y limpiarla.</summary>
        private void GoToService()
        {
            if (_place != Place.Furrow) return;
            if (lance.IsHeld) lance.Drop();
            ShowPlace(Place.Service);
            SetNozzleCleanable(!_job.IsPressurized);
            Context.Notify(blockedNotice);
            Context.MoveTo(_tableSpots, null);
        }

        private void ShowPlace(Place place)
        {
            _place = place;
            bool atTable = place != Place.Furrow;
            pumpOnTable.SetActive(atTable);
            furrowKit.SetActive(!atTable);
            if (!atTable) lance.GoHome();
            // Las zonas del rayo solo responden en el surco: en la mesa se suelta lo que se sostenía.
            foreach (AssistedHold hold in AssistHolds)
            {
                if (atTable) hold.Release();
                hold.Target.enabled = !atTable;
            }
        }

        private void OnAdverse(string id)
        {
            string eventId = adverseEventIds[Mathf.Min(_adverseShown, adverseEventIds.Length - 1)];
            _adverseShown++;
            _adverseEvents[id] = eventId;
            if (id == SpraySettings.Blocked) _blockedEvent = eventId;
            Array.Find(interferences, i => i.Id == id)?.Play(Settings.visibleSeconds);
        }

        private string AdverseEvent(string id) => _adverseEvents.TryGetValue(id, out string eventId) ? eventId : adverseEventIds[0];

        /// <summary>
        /// Al cerrar: lo que no tuvo ocasión de fallar queda bien (una condición adversa que no salió, la boquilla que no se
        /// tapó, la cara que nunca se acercó mientras aplicaba). Lo demás que quedó pendiente es definitivo: quien no llegó a
        /// aplicar no demostró el cuidado de la cara.
        /// </summary>
        private void Conclude()
        {
            for (int i = _adverseShown; i < adverseEventIds.Length; i++)
                if (_job.IsDone) Context.Complete(adverseEventIds[i]);
                else Miss(adverseEventIds[i]);
            foreach (string eventId in adverseEventIds) if (!Context.IsResolved(eventId)) Miss(eventId);
            if (_blockedEvent == null && _job.IsDone) Context.Complete(cleanEventId);
            if (!Context.IsResolved(cleanEventId)) Miss(cleanEventId);
            if (_sprayed && !Context.IsResolved(faceEventId)) Context.Complete(faceEventId);
            Miss(faceEventId);
            if (!Context.IsResolved(verifyEventId)) Miss(verifyEventId);
            if (!Context.IsResolved(appliedEventId)) Miss(appliedEventId);
        }

        private void Miss(string eventId)
        {
            if (Context.IsResolved(eventId)) return;
            if (Context.Fail(eventId, null) == FailOutcome.Warned) Context.Fail(eventId, null);
        }

        private void SetNozzleCleanable(bool cleanable)
        {
            if (nozzleDirt.TryGetComponent(out Collider area)) area.enabled = cleanable;
            foreach (Transform dirt in nozzleDirt.transform) dirt.gameObject.SetActive(_job != null && _job.IsBlocked);
        }

        private void SetSpraying(bool on)
        {
            if (spray == null || on == _spraying) return;
            _spraying = on;
            if (on) spray.Play(true);
            else spray.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void ShowGauge()
        {
            if (gauge == null || _job == null) return;
            int percent = Mathf.RoundToInt((float)_job.Pressure * 100f);
            gauge.text = _job.IsCalibrated
                ? $"Calibración realizada\nPresión: {percent} %"
                : $"Tapa: {(_job.LidChecked ? "revisada" : "pendiente")}\nFugas: {(_job.LeaksChecked ? "revisadas" : "pendientes")}\nPresión: {percent} %";
        }
    }
}
