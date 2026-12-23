using System;
using System.Collections.Generic;
using Sena.Core;

namespace Sena.Modulo.Ambiental
{
    /// <summary>Lo que muestra el sonómetro. No distingue una captura limpia de una con interferencia.</summary>
    public enum NoisePhase
    {
        /// <summary>Esperando ▶. Si ya se pulsó y aún pasa una interferencia, la captura empieza al despejarse.</summary>
        Ready,
        /// <summary>Contando los segundos de la captura.</summary>
        Measuring,
        /// <summary>Completó los segundos y espera ✓ (o ▶ para repetirla).</summary>
        Measured,
        /// <summary>Se guardaron todas las capturas.</summary>
        Done
    }

    public enum NoiseResult { None, Clean, Interfered }

    public enum SaveOutcome
    {
        /// <summary>No hay una captura completa: no se guarda nada.</summary>
        NotMeasured,
        Saved,
        /// <summary>Se guardó la última captura.</summary>
        Finished
    }

    public enum NoiseEventKind
    {
        Started,
        InterferenceShown,
        /// <summary>Se pausó con la interferencia presente; trae el tiempo de reacción.</summary>
        InterferencePaused,
        /// <summary>Se pausó cuando la interferencia ya había pasado, con la captura aún en curso.</summary>
        PausedLate,
        InterferenceCleared,
        /// <summary>Completó los segundos. <see cref="NoiseEvent.Result"/> dice si tuvo interferencia.</summary>
        Measured,
        Saved,
        Finished
    }

    public readonly struct NoiseEvent
    {
        public NoiseEvent(NoiseEventKind kind, int capture, string interferenceId = null, double reactionSeconds = 0.0, NoiseResult result = NoiseResult.None)
        {
            Kind = kind;
            Capture = capture;
            InterferenceId = interferenceId;
            ReactionSeconds = reactionSeconds;
            Result = result;
        }

        public NoiseEventKind Kind { get; }
        /// <summary>Captura a la que pertenece, desde 0.</summary>
        public int Capture { get; }
        public string InterferenceId { get; }
        public double ReactionSeconds { get; }
        public NoiseResult Result { get; }
    }

    /// <summary>
    /// Medición de ruido sin Unity (tarea 4): ▶ empieza una captura, II la detiene y ✓ guarda la que completó sus segundos.
    /// Cada captura trae una interferencia en su primer intento; quien pausa mientras dura la deja registrada con su
    /// tiempo de reacción. Se guardan las capturas sean válidas o no: la medición nunca lo dice. El tiempo de cada
    /// captura lo lleva <see cref="TimedCaptureSession"/>, una por captura.
    /// </summary>
    public sealed class NoiseSurvey
    {
        private readonly TimedCaptureSettings _capture;
        private readonly int _captures;
        private readonly IReadOnlyList<PlannedInterference> _plan;

        private TimedCaptureSession _session;
        /// <summary>Captura a la que pertenece la sesión actual; tras guardar, la siguiente sesión se crea al empezar.</summary>
        private int _sessionCapture;
        private bool _startQueued;
        private bool _paused;
        /// <summary>Tiempo de la medición sin pausas del juego; la interferencia se mide con él aunque cambie la sesión.</summary>
        private double _clock;
        private double _sessionStart;
        private double _clearAt;

        public NoiseSurvey(NoiseSettings settings, IReadOnlyList<PlannedInterference> plan)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (plan == null || plan.Count != settings.captures)
                throw new ArgumentException($"Se necesita una interferencia por captura ({settings.captures}).", nameof(plan));
            _capture = new TimedCaptureSettings { durationSeconds = settings.captureSeconds, requiredValid = 1 };
            _captures = settings.captures;
            _plan = plan;
            _session = NewSession(0, true);
        }

        /// <summary>Un evento por cada cambio. Los manejadores solo deben registrar o mostrar.</summary>
        public event Action<NoiseEvent> Raised;

        public NoisePhase Phase
        {
            get
            {
                if (Saved >= _captures) return NoisePhase.Done;
                if (_session.State == CaptureState.Capturing || _session.State == CaptureState.Interfered) return NoisePhase.Measuring;
                return Pending != NoiseResult.None ? NoisePhase.Measured : NoisePhase.Ready;
            }
        }

        /// <summary>Resultado de la captura completada que espera ✓.</summary>
        public NoiseResult Pending { get; private set; }
        /// <summary>Se pulsó ▶ y la captura empezará en cuanto se despeje la interferencia.</summary>
        public bool IsStarting => _startQueued;
        /// <summary>Interferencia que se oye y se ve en este momento, o null.</summary>
        public string ActiveInterference { get; private set; }
        /// <summary>Segundos que lleva la captura: los completos si ya terminó.</summary>
        public double Seconds => Phase == NoisePhase.Measured ? _capture.durationSeconds : _session.Progress;
        public double CaptureSeconds => _capture.durationSeconds;
        public int Captures => _captures;
        public int Saved { get; private set; }
        public int ValidSaved { get; private set; }

        /// <summary>
        /// Dos interferencias distintas al azar, sin repetir la combinación anterior si existe otra, y el momento de cada una.
        /// </summary>
        public static IReadOnlyList<PlannedInterference> Plan(NoiseSettings settings, int seed, IReadOnlyList<string> previous)
        {
            AnomalyDraw draw = new AnomalyDeck(settings.interferences).Draw(SeededRandom.Derive(seed, "MON.T4"), previous);
            var random = new SeededRandom(SeededRandom.Derive(seed, "MON.T4.momento"));
            var plan = new PlannedInterference[draw.Variants.Count];
            for (int i = 0; i < plan.Length; i++)
            {
                double onset = settings.onsetRange.x + (settings.onsetRange.y - settings.onsetRange.x) * random.NextDouble();
                plan[i] = new PlannedInterference(draw.Variants[i], onset, settings.visibleSeconds);
            }
            return plan;
        }

        /// <summary>▶. Si había una captura completa sin guardar, se descarta y se mide de nuevo.</summary>
        public bool Start()
        {
            NoisePhase phase = Phase;
            if (phase == NoisePhase.Done || phase == NoisePhase.Measuring) return false;
            Pending = NoiseResult.None;
            _startQueued = true;
            TryStart();
            return true;
        }

        /// <summary>II. Detiene la captura en curso, que vuelve a empezar de cero, o cancela un ▶ que esperaba.</summary>
        public void Stop()
        {
            _startQueued = false;
            if (Phase == NoisePhase.Measuring) _session.Release();
        }

        /// <summary>✓. Guarda la captura completa, válida o no. Sin una captura completa no guarda nada.</summary>
        public SaveOutcome Save()
        {
            if (Phase != NoisePhase.Measured) return SaveOutcome.NotMeasured;
            NoiseResult result = Pending;
            Pending = NoiseResult.None;
            Saved++;
            if (result == NoiseResult.Clean) ValidSaved++;
            Raise(new NoiseEvent(NoiseEventKind.Saved, Saved - 1, result: result));
            if (Saved < _captures) return SaveOutcome.Saved;
            Raise(new NoiseEvent(NoiseEventKind.Finished, Saved - 1));
            return SaveOutcome.Finished;
        }

        /// <summary>Avanza el tiempo. En pausa del juego no avanza nada: ni la captura ni la interferencia.</summary>
        public void Tick(double deltaSeconds)
        {
            if (_paused) return;
            _clock += deltaSeconds;
            _session.Tick(deltaSeconds);
            // La interferencia pasa sola, aunque la captura siga y aunque nadie la haya pausado.
            if (ActiveInterference != null && _clock >= _clearAt - 1e-6) Clear(_sessionCapture);
            if (_startQueued) TryStart();
        }

        public void Pause()
        {
            _paused = true;
            _session.Pause();
        }

        /// <summary>La captura sigue sola: ▶ no se sostiene.</summary>
        public void Resume()
        {
            _paused = false;
            _session.Resume(true);
        }

        /// <summary>Empieza si nada lo impide. Mientras una interferencia sigue presente, espera.</summary>
        private void TryStart()
        {
            if (_session.State == CaptureState.WaitingClear) return;
            int capture = Math.Min(Saved, _captures - 1);
            // Tras guardar, la siguiente captura trae su interferencia; repetir una que ya terminó limpia no trae otra.
            if (_sessionCapture != capture) _session = NewSession(capture, true);
            else if (_session.State == CaptureState.Completed) _session = NewSession(capture, false);
            if (_session.Press()) _startQueued = false;
        }

        private TimedCaptureSession NewSession(int capture, bool withInterference)
        {
            if (_session != null) _session.Raised -= OnCaptureEvent;
            _sessionCapture = capture;
            _sessionStart = _clock;
            var plan = withInterference ? new[] { _plan[capture] } : Array.Empty<PlannedInterference>();
            var session = new TimedCaptureSession(_capture, plan);
            session.Raised += OnCaptureEvent;
            return session;
        }

        private void OnCaptureEvent(CaptureEvent item)
        {
            int capture = _sessionCapture;
            switch (item.Kind)
            {
                case CaptureEventKind.Started:
                    Raise(new NoiseEvent(NoiseEventKind.Started, capture));
                    break;
                case CaptureEventKind.InterferenceShown:
                    ActiveInterference = item.InterferenceId;
                    _clearAt = _sessionStart + item.AtSeconds + _plan[capture].VisibleSeconds;
                    Raise(new NoiseEvent(NoiseEventKind.InterferenceShown, capture, item.InterferenceId));
                    break;
                case CaptureEventKind.InterferenceReleased:
                    // Pausar cuando ya pasó no es reaccionar a ella: la captura igual vuelve a empezar.
                    NoiseEventKind kind = ActiveInterference != null ? NoiseEventKind.InterferencePaused : NoiseEventKind.PausedLate;
                    Raise(new NoiseEvent(kind, capture, item.InterferenceId, item.ReactionSeconds));
                    break;
                case CaptureEventKind.InterferenceCleared:
                    if (ActiveInterference != null) Clear(capture);
                    break;
                case CaptureEventKind.Invalidated:
                    Pending = NoiseResult.Interfered;
                    Raise(new NoiseEvent(NoiseEventKind.Measured, capture, item.InterferenceId, result: NoiseResult.Interfered));
                    break;
                case CaptureEventKind.Validated:
                    Pending = NoiseResult.Clean;
                    Raise(new NoiseEvent(NoiseEventKind.Measured, capture, result: NoiseResult.Clean));
                    break;
            }
        }

        private void Clear(int capture)
        {
            string id = ActiveInterference;
            ActiveInterference = null;
            Raise(new NoiseEvent(NoiseEventKind.InterferenceCleared, capture, id));
        }

        private void Raise(NoiseEvent item) => Raised?.Invoke(item);
    }
}
