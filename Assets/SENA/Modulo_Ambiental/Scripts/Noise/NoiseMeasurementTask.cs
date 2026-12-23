using System;
using System.Collections.Generic;
using System.Linq;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using SenaAmbiental;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Sena.Modulo.Ambiental
{
    /// <summary>
    /// Tarea 4: dos capturas de ruido de 10 s con el sonómetro. ▶ mide, II pausa y ✓ guarda. Cada captura trae una
    /// interferencia distinta al azar (avión, perro o ráfaga), que se oye, se ve y sube los decibeles. Nada dice si una
    /// captura fue válida: la tarea termina con dos guardadas. La lógica la lleva <see cref="NoiseSurvey"/>.
    /// </summary>
    public sealed class NoiseMeasurementTask : TaskController
    {
        /// <summary>Cada cuánto cambia la lectura de decibeles, como en un sonómetro real.</summary>
        private const float LevelSeconds = 0.4f;

        [SerializeField] private AmbientalParameters parameters;
        [SerializeField] private HintLights hints;

        [Header("Sonómetro")]
        [SerializeField] private SoundMeter meter;
        [SerializeField] private SafeButton startButton;
        [SerializeField] private SafeButton pauseButton;
        [SerializeField] private SafeButton saveButton;

        [Header("Interferencias")]
        [SerializeField] private NoiseInterference[] interferences = Array.Empty<NoiseInterference>();
        [Tooltip("Opcional: mientras se mide, el camión de la vía no pasa, para que nada ajeno a la prueba cruce la vista.")]
        [SerializeField] private AmbAmbiente scenery;

        [Header("Eventos")]
        [Tooltip("Uno por interferencia, en el orden en que aparecen.")]
        [SerializeField] private string[] interferenceEventIds = Array.Empty<string>();
        [Tooltip("Guardó una captura sin interferencia.")]
        [SerializeField] private string cleanEventId;
        [Tooltip("Dos capturas válidas al cerrar.")]
        [SerializeField] private string allValidEventId;

        [Header("Avisos")]
        [Tooltip("Al pulsar ✓ sin una captura completa. Dice qué falta, no si algo fue válido.")]
        [SerializeField, TextArea] private string notMeasuredWarning;

        private NoiseSurvey _survey;
        private float _nextLevel;
        private (NoisePhase phase, bool starting, int second) _shown;

        public NoisePhase Phase => _survey?.Phase ?? NoisePhase.Ready;
        public bool IsStarting => _survey != null && _survey.IsStarting;
        public string ActiveInterference => _survey?.ActiveInterference;

        private NoiseSettings Settings => parameters.noise;

        private void Start()
        {
            meter.ShowLevel(Level(false));
            meter.ShowStatus(NoisePhase.Ready, false, 0.0);
            meter.ShowSaved(0, Settings.captures);
            // Cada cuadro solo con la tarea en curso: entonces la lectura cambia como en un sonómetro real.
            enabled = _survey != null;
        }

        protected override void OnBegin()
        {
            IReadOnlyList<PlannedInterference> plan = NoiseSurvey.Plan(Settings, SeededRandom.NewSeed(), LastInterferences.Load(NoiseSettings.LastInterferencesKey));
            LastInterferences.Save(NoiseSettings.LastInterferencesKey, plan.Select(p => p.Id));
            _survey = new NoiseSurvey(Settings, plan);
            _survey.Raised += OnNoiseEvent;
            startButton.Clicked += OnStart;
            pauseButton.Clicked += OnPause;
            saveButton.Clicked += OnSave;
            RunningChanged += OnRunningChanged;
            if (scenery != null) scenery.HoldTraffic = true;
            meter.ShowSaved(0, Settings.captures);
            _shown = (NoisePhase.Done, true, -1);
            enabled = true;
        }

        protected override void OnEnd(bool timeUp)
        {
            if (_survey != null) _survey.Raised -= OnNoiseEvent;
            _survey = null;
            startButton.Clicked -= OnStart;
            pauseButton.Clicked -= OnPause;
            saveButton.Clicked -= OnSave;
            RunningChanged -= OnRunningChanged;
            foreach (NoiseInterference interference in interferences) interference.Stop();
            if (scenery != null) scenery.HoldTraffic = false;
            enabled = false;
        }

        public override void ShowHint(string eventId) => hints.Show(eventId);

        private void Update()
        {
            if (!IsRunning) return;
            _survey.Tick(Time.deltaTime);
            // Guardar la última captura puede cerrar la tarea.
            if (_survey == null) return;
            RefreshMeter();
        }

        /// <summary>La pausa del juego congela la captura y la interferencia, con su sonido.</summary>
        private void OnRunningChanged()
        {
            if (_survey == null) return;
            if (IsRunning) _survey.Resume();
            else _survey.Pause();
            foreach (NoiseInterference interference in interferences) interference.SetPaused(!IsRunning);
        }

        private void OnStart()
        {
            if (_survey.Start()) hints.Hide();
        }

        private void OnPause() => _survey.Stop();

        private void OnSave()
        {
            // Tras la última captura el flujo cierra la tarea en un momento: otro ✓ no debe dar un aviso confuso.
            if (_survey.Phase == NoisePhase.Done) return;
            if (_survey.Save() == SaveOutcome.NotMeasured) Context.Notify(notMeasuredWarning);
        }

        private void OnNoiseEvent(NoiseEvent item)
        {
            switch (item.Kind)
            {
                case NoiseEventKind.Started:
                    Context.ReportProgress();
                    break;
                case NoiseEventKind.InterferenceShown:
                    Array.Find(interferences, i => i.Id == item.InterferenceId)?.Play(Settings.visibleSeconds);
                    break;
                case NoiseEventKind.InterferencePaused:
                    Context.Note(InterferenceEvent(item.Capture), item.InterferenceId, (float)item.ReactionSeconds);
                    Context.Complete(InterferenceEvent(item.Capture));
                    break;
                case NoiseEventKind.PausedLate:
                    // Pausó cuando ya había pasado: cuenta como no haberla atendido, pero puede repetir la captura.
                    Context.Note(InterferenceEvent(item.Capture), item.InterferenceId + " (tarde)", (float)item.ReactionSeconds);
                    Context.Fail(InterferenceEvent(item.Capture), null);
                    break;
                case NoiseEventKind.Measured:
                    if (item.Result == NoiseResult.Interfered) Context.Fail(InterferenceEvent(item.Capture), null);
                    Context.ReportProgress();
                    break;
                case NoiseEventKind.Saved:
                    OnSaved(item);
                    break;
                case NoiseEventKind.Finished:
                    OnFinished();
                    break;
            }
        }

        /// <summary>
        /// Guardar una captura limpia después de una con interferencia corrige ese error; guardar la que tuvo
        /// interferencia lo deja definitivo. Ninguno de los dos casos muestra aviso.
        /// </summary>
        private void OnSaved(NoiseEvent item)
        {
            meter.ShowSaved(_survey.Saved, _survey.Captures);
            // El paso se marca al guardar, valga o no la captura: el tablero no delata la valoración.
            Context.CheckStep(item.Capture);
            Context.ReportProgress();
            string interference = InterferenceEvent(item.Capture);
            if (item.Result == NoiseResult.Clean)
            {
                Context.Complete(interference);
                Context.Complete(cleanEventId);
                return;
            }
            Context.Fail(interference, null);
            Context.Fail(cleanEventId, null);
        }

        private void OnFinished()
        {
            if (_survey.ValidSaved >= _survey.Captures) Context.Complete(allValidEventId);
            else Miss(allValidEventId);
            if (!Context.IsResolved(cleanEventId)) Miss(cleanEventId);
            RefreshMeter();
            Finish();
        }

        /// <summary>Al cerrar, lo que quedó pendiente es definitivo.</summary>
        private void Miss(string eventId)
        {
            if (Context.Fail(eventId, null) == FailOutcome.Warned) Context.Fail(eventId, null);
        }

        private string InterferenceEvent(int capture) => interferenceEventIds[Mathf.Min(capture, interferenceEventIds.Length - 1)];

        private void RefreshMeter()
        {
            if (Time.time >= _nextLevel)
            {
                _nextLevel = Time.time + LevelSeconds;
                meter.ShowLevel(Level(_survey.ActiveInterference != null));
            }
            var shown = (_survey.Phase, _survey.IsStarting, (int)(_survey.Seconds + 1e-4));
            if (shown == _shown) return;
            _shown = shown;
            meter.ShowStatus(shown.Item1, shown.Item2, _survey.Seconds);
        }

        /// <summary>Lectura del momento: la maquinaria de fondo, o más alta mientras suena una interferencia.</summary>
        private float Level(bool loud)
        {
            Vector2 range = loud ? Settings.loudLevel : Settings.calmLevel;
            return Random.Range(range.x, range.y);
        }
    }
}
