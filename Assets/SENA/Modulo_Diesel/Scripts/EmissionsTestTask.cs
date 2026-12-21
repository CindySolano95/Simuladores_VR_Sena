using System;
using System.Linq;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>
    /// Tarea 4: dos capturas estables con la sonda dentro del escape. En cada una aparece una interferencia distinta,
    /// al azar: hay que soltar el gatillo, esperar y repetir. El tiempo y los estados los lleva TimedCaptureSession.
    /// </summary>
    public sealed class EmissionsTestTask : TaskController
    {
        /// <summary>Cómo va la respuesta a las interferencias que ya aparecieron.</summary>
        private enum ResponseState { None, Owed, Given }

        private const string RespondToInterference = "MOT.T4.E01";
        private static readonly string[] ValidCaptures = { "MOT.T4.E02", "MOT.T4.E03" };

        private const string SmokeVariant = "humo";
        private const float PulseSeconds = 0.2f;
        private const float EngineVibration = 0.12f;
        private const float InterferenceVibration = 0.6f;

        [SerializeField] private DieselParameters parameters;
        [SerializeField] private HintLights hints;

        [Header("Sonda")]
        [SerializeField] private ToolItem probe;
        [SerializeField] private HeldTrigger trigger;
        [Tooltip("Punto dentro del escape donde debe quedar la punta.")]
        [SerializeField] private Transform exhaust;
        [SerializeField, Min(0.02f)] private float insertRadius = 0.09f;
        [SerializeField] private GameObject probeGuide;

        [Header("Señales")]
        [SerializeField] private EmissionsMonitor monitor;
        [Tooltip("Humo del escape: se pone negro con la interferencia de hollín y se aclara al despejarse.")]
        [SerializeField] private ExhaustSmoke exhaustSmoke;
        [SerializeField] private AudioSource smokePuff;

        private TimedCaptureSession _session;
        private ResponseState _response;
        private bool _pressed;
        private bool _wantsCapture;
        private bool _repeating;
        private float _nextPulse;

        public CaptureState State => _session?.State ?? CaptureState.Ready;

        private bool IsInserted => probe.IsHeld && Vector3.Distance(probe.Tip.position, exhaust.position) <= insertRadius;

        private void Start()
        {
            monitor.ShowCause(null);
            monitor.ShowProgress(0, 0f, (float)parameters.emissions.capture.durationSeconds);
            monitor.ShowMessage("Introduce la sonda en el escape");
            // Solo se actualiza cada cuadro mientras hay una medición en curso.
            enabled = _session != null;
        }

        protected override void OnBegin()
        {
            _session = new TimedCaptureSession(parameters.emissions.capture, Plan(SeededRandom.NewSeed()));
            _session.Raised += OnCaptureEvent;
            _response = ResponseState.None;
            probe.Grabbed += OnProbeGrabbed;
            enabled = true;
        }

        protected override void OnEnd(bool timeUp)
        {
            // Si el tiempo se acaba antes de la próxima interferencia, vale lo que sí se atendió.
            if (timeUp && _response == ResponseState.Given) Context.Complete(RespondToInterference);
            _session.Raised -= OnCaptureEvent;
            _session = null;
            probe.Grabbed -= OnProbeGrabbed;
            ShowInterference(null);
            enabled = false;
        }

        public override void ShowHint(string eventId) => hints.Show(eventId);

        /// <summary>Elige la interferencia de cada captura y el momento en que aparece.</summary>
        private PlannedInterference[] Plan(int seed)
        {
            EmissionsParameters settings = parameters.emissions;
            AnomalyDraw draw = new AnomalyDeck(settings.interferences).Draw(SeededRandom.Derive(seed, "MOT.T4"), LastInterferences.Load(EmissionsParameters.LastInterferencesKey));
            LastInterferences.Save(EmissionsParameters.LastInterferencesKey, draw.Variants);
            var random = new SeededRandom(SeededRandom.Derive(seed, "MOT.T4.momento"));
            return draw.Variants.Select((id, capture) => new PlannedInterference(id,
                Mathf.Lerp(settings.onsetRange.x, settings.onsetRange.y, (float)random.NextDouble()), settings.visibleSeconds, capture)).ToArray();
        }

        private void OnProbeGrabbed(ToolItem item) => hints.Hide();

        private void Update()
        {
            if (!IsRunning)
            {
                _session.Pause();
                return;
            }

            ReadTrigger();
            _session.Tick(Time.deltaTime);
            // Al completar la última captura la tarea puede haberse cerrado.
            if (_session == null) return;
            Vibrate();
            RefreshMonitor();
        }

        private void ReadTrigger()
        {
            bool inserted = IsInserted;
            bool pressed = trigger.IsPressed;
            if (_session.IsPaused) _session.Resume(pressed);
            _session.SetArmed(inserted);
            probeGuide.SetActive(!inserted);

            if (pressed != _pressed)
            {
                _pressed = pressed;
                // La pulsación queda pendiente: si llega durante la espera, la captura empieza al estabilizarse.
                _wantsCapture = pressed;
                if (!pressed) _session.Release();
            }
            if (_wantsCapture && _session.Press()) _wantsCapture = false;
        }

        private void OnCaptureEvent(CaptureEvent item)
        {
            switch (item.Kind)
            {
                case CaptureEventKind.Started:
                    hints.Hide();
                    Context.ReportProgress();
                    _repeating = false;
                    break;
                case CaptureEventKind.InterferenceShown:
                    _response = ResponseState.Owed;
                    ShowInterference(item.InterferenceId);
                    break;
                case CaptureEventKind.InterferenceReleased:
                    // Soltar a tiempo es la reacción correcta: el humo empieza a aclararse mientras se espera.
                    exhaustSmoke.Clear();
                    Answer();
                    break;
                case CaptureEventKind.InterferenceCleared:
                    ShowInterference(null);
                    break;
                case CaptureEventKind.Invalidated:
                    Context.Fail(RespondToInterference, "La captura terminó en rojo y no es válida. Suelta el gatillo, espera y repítela.");
                    _repeating = true;
                    break;
                case CaptureEventKind.Validated:
                    OnValidated();
                    break;
                case CaptureEventKind.Completed:
                    Finish();
                    break;
            }
        }

        private void OnValidated()
        {
            // Repetir la captura que terminó en rojo corrige ese aviso; otro rojo después ya es un error definitivo.
            Answer();
            Context.Complete(ValidCaptures[Mathf.Min(_session.ValidCount, ValidCaptures.Length) - 1]);
            _repeating = true;
        }

        /// <summary>La respuesta se acredita cuando ya se atendieron las interferencias de todas las capturas.</summary>
        private void Answer()
        {
            if (_response == ResponseState.Owed) _response = ResponseState.Given;
            if (_session.PendingInterferences == 0) Context.Complete(RespondToInterference);
        }

        private void ShowInterference(string id)
        {
            monitor.ShowCause(id);
            if (id == SmokeVariant)
            {
                exhaustSmoke.Thicken();
                smokePuff.Play();
            }
            else exhaustSmoke.Clear();
        }

        /// <summary>El motor encendido se siente en la mano de la sonda; una interferencia, con más fuerza.</summary>
        private void Vibrate()
        {
            if (!probe.IsHeld || Time.time < _nextPulse) return;
            _nextPulse = Time.time + PulseSeconds;
            probe.HoldingHand.PlayHapticVibration(PulseSeconds, State == CaptureState.Interfered ? InterferenceVibration : EngineVibration);
        }

        private void RefreshMonitor()
        {
            double duration = parameters.emissions.capture.durationSeconds;
            monitor.ShowProgress(_session.ValidCount, (float)(_session.Progress / duration), (float)(duration - _session.Progress));
            monitor.ShowMessage(MessageFor(State));
        }

        private string MessageFor(CaptureState state)
        {
            switch (state)
            {
                case CaptureState.Capturing: return "Midiendo… sostén el gatillo";
                case CaptureState.Interfered: return "Suelta el gatillo y espera";
                case CaptureState.WaitingClear: return "Espera a que se estabilice";
                case CaptureState.Completed: return "Prueba completa";
            }
            if (!IsInserted) return "Introduce la sonda en el escape";
            return _repeating && _pressed ? "Suelta el gatillo y vuelve a sostenerlo" : "Sostén el gatillo para medir";
        }
    }
}
