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
        private const float ClosingSeconds = 2f;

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
        [Tooltip("Opcional: voz en off. Sin ella, todo se muestra solo por escrito.")]
        [SerializeField] private Narrator narrator;
        [Tooltip("Escena del pasillo. Si no está incluida en la aplicación, el módulo vuelve a empezar.")]
        [SerializeField] private string homeScene = "Bienvenida";

        private readonly WaitForSeconds _tick = new WaitForSeconds(TickSeconds);
        private readonly TaskClock _clock = new TaskClock();
        private EvaluationLedger _ledger;
        private SessionRecorder _recorder;
        private TaskController _current;
        // Sitio donde está la persona dentro de la tarea: cambia si la tarea la lleva a otro sitio.
        private TaskSpots _spots;
        private bool _moving;
        private bool _taskFinished;
        private int _hintsShown;

        public event Action<ModuleState> StateChanged;

        public ModuleState State { get; private set; }
        public int TaskIndex { get; private set; } = -1;
        public ScoreReport Report { get; private set; }
        public IReadOnlyList<EvaluationEvent> Events => _ledger.Events;
        public bool AssistanceOn { get; private set; }

        private bool IsPaused => (_clock.Stops & ClockStop.Menu) != 0;

        private FloatingPanel[] Panels => new FloatingPanel[] { mission, dialog, result, pauseMenu };

        private void OnEnable()
        {
            player.MenuPressed += OnMenuPressed;
            player.Calibrated += OnCalibrated;
            pauseMenu.Resumed += Resume;
            pauseMenu.RepeatRequested += RepeatInstruction;
            pauseMenu.HelpRequested += OnHelpRequested;
            _clock.SupplyExpired += OnSupplyExpired;
        }

        private void OnDisable()
        {
            player.MenuPressed -= OnMenuPressed;
            player.Calibrated -= OnCalibrated;
            pauseMenu.Resumed -= Resume;
            pauseMenu.RepeatRequested -= RepeatInstruction;
            pauseMenu.HelpRequested -= OnHelpRequested;
            _clock.SupplyExpired -= OnSupplyExpired;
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
            Say(module.SpokenMission);
            yield return mission.ShowAndWait(module, Array.ConvertAll(tasks, t => t.Definition));
            Hush();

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
            if (suspended) _clock.Stop(ClockStop.Headset, Time.time);
            else _clock.Continue(ClockStop.Headset, Time.time);
            if (narrator != null) narrator.SetPaused(suspended);
        }

        /// <summary>El menú solo se abre con el reloj corriendo; el mismo botón lo cierra.</summary>
        private void OnMenuPressed()
        {
            if (pauseMenu.IsVisible) Resume();
            else if (!IsPaused && _clock.IsRunning) Pause();
        }

        private void Pause()
        {
            _clock.Stop(ClockStop.Menu, Time.time);
            _current.SetPaused(true);
            // Al soltar lo que había en la mano, la tarea pudo quedar terminada.
            if (_taskFinished)
            {
                _current.SetPaused(false);
                return;
            }
            Hush();
            PlacePanels();
            pauseMenu.Show();
            WritePause("inicio");
        }

        private void Resume()
        {
            pauseMenu.Hide();
            WritePause("fin");
            _clock.Continue(ClockStop.Menu, Time.time);
            _current.SetPaused(false);
        }

        private void RepeatInstruction() => StartCoroutine(ShowInstructionAgain());

        private IEnumerator ShowInstructionAgain()
        {
            pauseMenu.Hide();
            yield return ShowInstruction(TaskIndex, "Reanudar");
            Resume();
        }

        private IEnumerator ShowInstruction(int index, string buttonText)
        {
            TaskDefinition definition = tasks[index].Definition;
            Say(definition.instruction);
            yield return dialog.ShowAndWait(Overline(index), definition.title, definition.instruction, buttonText);
            Hush();
        }

        private void OnHelpRequested() => WritePause("ayuda");

        private void WritePause(string detail) => _recorder.WritePause(TaskIndex + 1, _clock.Elapsed, detail);

        public void WaitForSupply()
        {
            if (_clock.Stop(ClockStop.Supply, Time.time)) WritePause("inicio · reposición");
        }

        public void SupplyTaken()
        {
            if (_clock.Continue(ClockStop.Supply, Time.time)) WritePause("fin · reposición");
        }

        private void OnSupplyExpired()
        {
            WritePause("fin · reposición sin tomar");
            Tell(RunnerTexts.ClockRunsAgain);
        }

        private string Overline(int index) => $"Tarea {index + 1} de {tasks.Length} · {tasks[index].Definition.moment}";

        private void PrepareSession()
        {
            _ledger = new EvaluationLedger(rules.evaluation);
            for (int i = 0; i < tasks.Length; i++)
            {
                foreach (EventDefinition item in tasks[i].Definition.events) _ledger.Add(item.ToEvent(i + 1));
                _ledger.Add(new EvaluationEvent(TimeEventId(i), i + 1, EvaluationVariable.Pressure, ErrorType.None));
            }
            AssistanceOn = module.UsesAssistance(VisitSession.AssistanceRequested);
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

        private void Place(TaskController task) =>
            Place(new TaskSpots(task.PlayerSpot, task.PanelSpot, task.HudSpot, task.NoticeSpot));

        private void Place(TaskSpots spots)
        {
            _spots = spots;
            player.MoveTo(spots.player);
            PlacePanels();
            hud.MoveTo(spots.hud, spots.notice);
        }

        private void OnCalibrated()
        {
            if (_spots == null) Place(tasks[0]);
            else PlacePanels();
        }

        private void PlacePanels()
        {
            foreach (FloatingPanel panel in Panels) panel.MoveTo(_spots.panel, player.EyeHeight);
        }

        /// <summary>La tarea sigue en curso: ni terminó ni se le acabó el tiempo (en ambos casos el reloj ya se cerró).</summary>
        private bool StillRunning(TaskController task) => _current == task && !_taskFinished && _clock.IsRunning;

        public void MoveTo(TaskSpots spots, Action arrived)
        {
            if (_moving)
            {
                Debug.LogWarning($"{name}: ya hay un traslado en curso; se ignora el pedido de {_current.name}.");
                return;
            }
            StartCoroutine(Move(_current, spots, arrived));
        }

        /// <summary>Lo corre el flujo y no la tarea: si la tarea termina a mitad del fundido, la vista igual vuelve a aclararse.</summary>
        private IEnumerator Move(TaskController task, TaskSpots spots, Action arrived)
        {
            _moving = true;
            yield return fader.FadeOut();
            if (StillRunning(task)) Place(spots);
            yield return fader.FadeIn();
            _moving = false;
            if (StillRunning(task)) arrived?.Invoke();
        }

        private IEnumerator RunTask(int index)
        {
            TaskIndex = index;
            _current = tasks[index];
            TaskDefinition definition = _current.Definition;

            if (index > 0)
            {
                SetState(ModuleState.Transition);
                // Un cambio de sitio de la tarea anterior termina su fundido antes de empezar este.
                while (_moving) yield return null;
                yield return fader.FadeOut();
                Enter(_current);
                yield return fader.FadeIn();
            }

            SetState(ModuleState.Instruction);
            yield return ShowInstruction(index, "Comenzar");

            _taskFinished = false;
            _clock.Begin(Time.time, rules.supplyWaitSeconds);
            ReportProgress();
            hud.Show(Overline(index), definition.title, definition.steps, index);
            _recorder.WriteTaskStart(index + 1, definition.title);
            _current.Finished += OnTaskFinished;
            SetState(ModuleState.TaskActive);
            _current.Begin(this);

            float limit = definition.goalSeconds + rules.evaluation.overtimeLimitSeconds;
            bool lateNotified = false;
            while (!_taskFinished && _clock.Elapsed < limit)
            {
                hud.SetClock(_clock.Elapsed, definition.goalSeconds, limit);
                if (!lateNotified && _clock.Elapsed >= definition.goalSeconds && !hud.IsNoticeVisible)
                {
                    lateNotified = true;
                    Tell(RunnerTexts.Overtime(rules.evaluation.overtimeLimitSeconds));
                }
                yield return _tick;
                _clock.Advance(Time.time);
                UpdateHints(definition);
            }

            _current.Finished -= OnTaskFinished;
            _clock.End(Time.time);
            // Un menú abierto no debe quedar sobre la siguiente estación.
            if (pauseMenu.IsVisible) Resume();
            bool timeUp = !_taskFinished;
            _current.End(timeUp);
            _ledger.CompleteWithValue(TimeEventId(index), rules.evaluation.TimeValue(_clock.Elapsed, definition.goalSeconds));
            _ledger.CloseTask(index + 1);
            _recorder.WriteTaskEnd(index + 1, _clock.Elapsed, timeUp);
            if (AssistanceOn) _recorder.WriteAssistance(index + 1, _clock.Elapsed);
            float spoken = timeUp ? Tell(RunnerTexts.TimeUp) : Tell(RunnerTexts.StationDone, NoticeKind.Ok);
            yield return new WaitForSeconds(Mathf.Max(ClosingSeconds, spoken));
            hud.Hide();
        }

        private void OnTaskFinished()
        {
            SupplyTaken();
            _clock.End(Time.time);
            _taskFinished = true;
        }

        private void UpdateHints(TaskDefinition definition)
        {
            float wait = _hintsShown == 0 ? rules.hintAfterSeconds : rules.repeatHintAfterSeconds;
            if (_taskFinished || IsPaused || _hintsShown > 1 || _clock.Idle < wait) return;

            EventDefinition pending = definition.events.Find(e => !_ledger.IsResolved(e.id) && !string.IsNullOrEmpty(e.hint));
            if (pending == null) return;
            _hintsShown++;
            foreach (EventDefinition item in definition.events)
                if (item == pending || (!string.IsNullOrEmpty(pending.actionKey) && item.actionKey == pending.actionKey))
                    _ledger.UseHint(item.id);
            Tell(pending.hint);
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
            Say(module.restMessage);
            yield return dialog.ShowAndWait("Fin de la jornada", module.restTitle, module.restMessage, hasHome ? "Volver al pasillo" : "Volver al inicio");
            Hush();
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
                Tell(warning, definition != null && definition.blocking ? NoticeKind.Block : NoticeKind.Warning);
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

        public void Notify(string message) => Tell(message);

        public void CheckStep(int step) => hud.CheckStep(step);

        public void Note(string eventId, string detail, float seconds) => _recorder.WriteNote(TaskIndex + 1, eventId, seconds, detail);

        /// <summary>Muestra el aviso y lo dice en voz alta. Devuelve cuánto dura la voz.</summary>
        private float Tell(string message, NoticeKind kind = NoticeKind.Warning)
        {
            float spoken = Say(message);
            hud.Notify(message, kind, spoken);
            return spoken;
        }

        private float Say(string text) => narrator != null ? narrator.Say(text) : 0f;

        private void Hush()
        {
            if (narrator != null) narrator.Stop();
        }

        public void ReportProgress()
        {
            _clock.ResetIdle();
            _hintsShown = 0;
        }
    }
}
