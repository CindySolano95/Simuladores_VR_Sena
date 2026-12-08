using System;
using System.Collections;
using System.Collections.Generic;
using Sena.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sena.Runtime
{
    /// <summary>
    /// Lleva un módulo de principio a fin: misión, instrucción, tarea, transición y resultado.
    /// No conoce ningún módulo en particular; todo llega por datos y por las tareas asignadas.
    /// </summary>
    public sealed class ModuleRunner : MonoBehaviour, ITaskContext
    {
        private const float TickSeconds = 0.25f;

        [SerializeField] private ModuleDefinition module;
        [SerializeField] private RulesAsset rules;
        [SerializeField] private TaskController[] tasks = Array.Empty<TaskController>();
        [SerializeField] private PlayerRig player;
        [SerializeField] private MissionPanel mission;
        [SerializeField] private DialogPanel dialog;
        [SerializeField] private ResultPanel result;
        [SerializeField] private PauseMenu pauseMenu;
        [SerializeField] private TaskHud hud;
        [SerializeField] private ScreenFader fader;
        [Tooltip("Escena del pasillo. Si no está incluida en la aplicación, el módulo vuelve a empezar.")]
        [SerializeField] private string homeScene = "Bienvenida";

        private readonly WaitForSeconds _tick = new WaitForSeconds(TickSeconds);
        private EvaluationLedger _ledger;
        private SessionRecorder _recorder;
        private TaskController _current;
        private bool _taskFinished;
        private bool _suspended;
        private bool _paused;
        private float _elapsed;
        private float _lastClock;
        private float _idle;
        private int _hintsShown;

        public event Action<ModuleState> StateChanged;

        public ModuleState State { get; private set; }
        public int TaskIndex { get; private set; } = -1;
        public ScoreReport Report { get; private set; }
        public IReadOnlyList<EvaluationEvent> Events => _ledger.Events;

        private FloatingPanel[] Panels => new FloatingPanel[] { mission, dialog, result, pauseMenu };

        private void OnEnable()
        {
            player.MenuPressed += OnMenuPressed;
            player.Calibrated += OnCalibrated;
            pauseMenu.Resumed += Resume;
            pauseMenu.RepeatRequested += RepeatInstruction;
            pauseMenu.HelpRequested += OnHelpRequested;
        }

        private void OnDisable()
        {
            player.MenuPressed -= OnMenuPressed;
            player.Calibrated -= OnCalibrated;
            pauseMenu.Resumed -= Resume;
            pauseMenu.RepeatRequested -= RepeatInstruction;
            pauseMenu.HelpRequested -= OnHelpRequested;
        }

        private IEnumerator Start()
        {
            PrepareSession();
            hud.Hide();
            foreach (FloatingPanel panel in Panels) panel.Hide();
            fader.SetBlack();
            Enter(tasks[0]);
            // Deja que el seguimiento del visor se estabilice antes de ubicar a la persona.
            yield return new WaitForSeconds(1f);
            Place(tasks[0]);
            yield return fader.FadeIn();

            SetState(ModuleState.Mission);
            yield return mission.ShowAndWait(module, Array.ConvertAll(tasks, t => t.Definition));

            for (int i = 0; i < tasks.Length; i++) yield return RunTask(i);
            yield return ShowResult();
        }

        private void OnDestroy() => _recorder?.Dispose();

#if !UNITY_EDITOR
        // Al quitarse el visor o abrir el menú del sistema, el reloj se detiene.
        private void OnApplicationFocus(bool focused) => SetSuspended(!focused);
        private void OnApplicationPause(bool paused) => SetSuspended(paused);
#endif

        private void SetSuspended(bool suspended)
        {
            if (suspended) AdvanceClock();
            _suspended = suspended;
            _lastClock = Time.time;
        }

        /// <summary>El menú solo se abre con el reloj corriendo; el mismo botón lo cierra.</summary>
        private void OnMenuPressed()
        {
            if (pauseMenu.IsVisible) Resume();
            else if (!_paused && State == ModuleState.TaskActive && !_taskFinished) Pause();
        }

        private void Pause()
        {
            AdvanceClock();
            _paused = true;
            _current.SetPaused(true);
            // Al soltar lo que había en la mano, la tarea pudo quedar terminada.
            if (_taskFinished)
            {
                _paused = false;
                _current.SetPaused(false);
                return;
            }
            PlacePanels(_current);
            pauseMenu.Show();
            _recorder.WritePause(TaskIndex + 1, _elapsed, "inicio");
        }

        private void Resume()
        {
            pauseMenu.Hide();
            _recorder.WritePause(TaskIndex + 1, _elapsed, "fin");
            _lastClock = Time.time;
            _paused = false;
            _current.SetPaused(false);
        }

        private void RepeatInstruction() => StartCoroutine(ShowInstructionAgain());

        private IEnumerator ShowInstructionAgain()
        {
            pauseMenu.Hide();
            yield return dialog.ShowAndWait(Overline(TaskIndex), _current.Definition.title, _current.Definition.instruction, "Reanudar");
            Resume();
        }

        private void OnHelpRequested() => _recorder.WritePause(TaskIndex + 1, _elapsed, "ayuda");

        private string Overline(int index) => $"Tarea {index + 1} de {tasks.Length} · {tasks[index].Definition.moment}";

        private void PrepareSession()
        {
            _ledger = new EvaluationLedger(rules.evaluation);
            for (int i = 0; i < tasks.Length; i++)
            {
                foreach (EventDefinition item in tasks[i].Definition.events) _ledger.Add(item.ToEvent(i + 1));
                _ledger.Add(new EvaluationEvent(TimeEventId(i), i + 1, EvaluationVariable.Pressure, ErrorType.None));
            }
            _recorder = new SessionRecorder(module.code);
            _ledger.EventFailed += _recorder.WriteFailure;
            _ledger.EventResolved += OnEventResolved;
        }

        private string TimeEventId(int index) => $"{module.code}.T{index + 1}.TIEMPO";

        private void Enter(TaskController task)
        {
            // Primero se apaga todo: dos tareas pueden compartir el mismo escenario.
            foreach (TaskController other in tasks) other.SetContentActive(false);
            task.SetContentActive(true);
            Place(task);
        }

        private void Place(TaskController task)
        {
            player.MoveTo(task.PlayerSpot);
            PlacePanels(task);
            hud.MoveTo(task.HudSpot, task.NoticeSpot);
        }

        private void OnCalibrated() => PlacePanels(_current != null ? _current : tasks[0]);

        private void PlacePanels(TaskController task)
        {
            foreach (FloatingPanel panel in Panels) panel.MoveTo(task.PanelSpot, player.EyeHeight);
        }

        private IEnumerator RunTask(int index)
        {
            TaskIndex = index;
            _current = tasks[index];
            TaskDefinition definition = _current.Definition;

            if (index > 0)
            {
                SetState(ModuleState.Transition);
                yield return fader.FadeOut();
                Enter(_current);
                yield return fader.FadeIn();
            }

            SetState(ModuleState.Instruction);
            yield return dialog.ShowAndWait(Overline(index), definition.title, definition.instruction, "Comenzar");

            _taskFinished = false;
            _elapsed = 0f;
            _lastClock = Time.time;
            ReportProgress();
            hud.Show(Overline(index), definition.title, definition.steps, index);
            _recorder.WriteTaskStart(index + 1, definition.title);
            _current.Finished += OnTaskFinished;
            SetState(ModuleState.TaskActive);
            _current.Begin(this);

            float limit = definition.goalSeconds + rules.evaluation.overtimeLimitSeconds;
            bool lateNotified = false;
            while (!_taskFinished && _elapsed < limit)
            {
                hud.SetClock(_elapsed, definition.goalSeconds, limit);
                if (!lateNotified && _elapsed >= definition.goalSeconds && !hud.IsNoticeVisible)
                {
                    lateNotified = true;
                    hud.Notify($"Pasaste el tiempo meta. Tienes {rules.evaluation.overtimeLimitSeconds:0} segundos más para terminar.");
                }
                yield return _tick;
                AdvanceClock();
                UpdateHints(definition);
            }

            _current.Finished -= OnTaskFinished;
            bool timeUp = !_taskFinished;
            _current.End(timeUp);
            _ledger.CompleteWithValue(TimeEventId(index), rules.evaluation.TimeValue(_elapsed, definition.goalSeconds));
            _ledger.CloseTask(index + 1);
            _recorder.WriteTaskEnd(index + 1, _elapsed, timeUp);
            if (timeUp) hud.Notify("El tiempo de esta estación terminó. Continuemos.");
            else hud.Notify("Estación completada.", NoticeKind.Ok);
            yield return new WaitForSeconds(2f);
            hud.Hide();
        }

        private void OnTaskFinished()
        {
            AdvanceClock();
            _taskFinished = true;
        }

        private void AdvanceClock()
        {
            float now = Time.time;
            if (!_suspended && !_paused && State == ModuleState.TaskActive && !_taskFinished)
            {
                _elapsed += now - _lastClock;
                _idle += now - _lastClock;
            }
            _lastClock = now;
        }

        private void UpdateHints(TaskDefinition definition)
        {
            float wait = _hintsShown == 0 ? rules.hintAfterSeconds : rules.repeatHintAfterSeconds;
            if (_taskFinished || _paused || _hintsShown > 1 || _idle < wait) return;

            EventDefinition pending = definition.events.Find(e => !_ledger.IsResolved(e.id) && !string.IsNullOrEmpty(e.hint));
            if (pending == null) return;
            _hintsShown++;
            foreach (EventDefinition item in definition.events)
                if (item == pending || (!string.IsNullOrEmpty(pending.actionKey) && item.actionKey == pending.actionKey))
                    _ledger.UseHint(item.id);
            hud.Notify(pending.hint);
            _current.ShowHint(pending.id);
        }

        private IEnumerator ShowResult()
        {
            Report = ScoreCalculator.Calculate(_ledger.Events, rules.evaluation);
            _recorder.WriteReport(Report, _ledger.Events);
            VisitSession.Complete(module.code);
            bool hasHome = SceneLoader.Exists(homeScene);
            SetState(ModuleState.Completed);
            yield return result.ShowAndWait(module, Report, "Continuar");
            yield return dialog.ShowAndWait("Fin de la jornada", module.restTitle, module.restMessage, hasHome ? "Volver al pasillo" : "Volver al inicio");
            yield return fader.FadeOut();
            if (!hasHome) VisitSession.Reset();
            SceneLoader.Load(hasHome ? homeScene : SceneManager.GetActiveScene().name);
        }

        private void SetState(ModuleState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }

        private void OnEventResolved(EvaluationEvent item)
        {
            _recorder.WriteResolution(item);
            if (_current == null || item.Omitted) return;
            ReportProgress();

            List<EventDefinition> events = _current.Definition.events;
            EventDefinition definition = events.Find(e => e.id == item.Id);
            if (definition == null || definition.step < 0) return;
            if (events.TrueForAll(e => e.step != definition.step || _ledger.IsResolved(e.id)))
                hud.CheckStep(definition.step);
        }

        public FailOutcome Fail(string eventId, string warning)
        {
            FailOutcome outcome = _ledger.Fail(eventId);
            if (outcome != FailOutcome.Ignored && !string.IsNullOrEmpty(warning))
            {
                EventDefinition definition = _current.Definition.events.Find(e => e.id == eventId);
                hud.Notify(warning, definition != null && definition.blocking ? NoticeKind.Block : NoticeKind.Warning);
                player.Vibrate();
            }
            return outcome;
        }

        public void Complete(string eventId) => _ledger.Complete(eventId);

        public bool IsResolved(string eventId) => _ledger.IsResolved(eventId);

        public bool HasEvent(string eventId) => _ledger.Contains(eventId);

        public void AddEvent(string eventId, EvaluationVariable variable, ErrorType errorType)
        {
            if (!_ledger.Contains(eventId)) _ledger.Add(new EvaluationEvent(eventId, TaskIndex + 1, variable, errorType));
        }

        public void Notify(string message) => hud.Notify(message);

        public void ReportProgress()
        {
            _idle = 0f;
            _hintsShown = 0;
        }
    }
}
