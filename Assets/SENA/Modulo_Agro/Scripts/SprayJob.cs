using System;
using System.Collections.Generic;
using Sena.Core;

namespace Sena.Modulo.Agro
{
    /// <summary>Dónde apunta la boquilla.</summary>
    public enum NozzleZone
    {
        None,
        /// <summary>Fuera del surco, donde se hace la prueba de aspersión.</summary>
        Test,
        Furrow
    }

    public enum SprayEventKind
    {
        LidChecked,
        LeaksChecked,
        Stroke,
        /// <summary>Llegó a la presión de trabajo.</summary>
        Pressurized,
        Depressurized,
        /// <summary>Terminó la prueba de aspersión fuera del surco.</summary>
        Tested,
        /// <summary>Tapa, fugas, presión y prueba: «Calibración realizada».</summary>
        Calibrated,
        /// <summary>Apretó el gatillo sobre el surco sin terminar la verificación. Una vez por pulsación.</summary>
        TooEarly,
        Started,
        /// <summary>Soltó o sacó la boquilla del surco antes de terminar; no es un error.</summary>
        Interrupted,
        InterferenceShown,
        /// <summary>Dejó de aplicar ante el evento adverso; trae el tiempo de reacción.</summary>
        InterferenceReleased,
        /// <summary>Siguió aplicando durante todo el evento adverso.</summary>
        InterferenceIgnored,
        InterferenceCleared,
        /// <summary>Intentó limpiar la boquilla con la bomba a presión.</summary>
        CleanRefused,
        Cleaned,
        /// <summary>Completó una aplicación. <see cref="SprayEvent.Flawed"/> si siguió aplicando con un evento adverso.</summary>
        Applied,
        /// <summary>La boquilla llegó más cerca del visor que lo permitido. Una vez por acercamiento.</summary>
        TooClose,
        Finished
    }

    public readonly struct SprayEvent
    {
        public SprayEvent(SprayEventKind kind, int application = -1, string interferenceId = null, double reactionSeconds = 0.0, bool flawed = false)
        {
            Kind = kind;
            Application = application;
            InterferenceId = interferenceId;
            ReactionSeconds = reactionSeconds;
            Flawed = flawed;
        }

        public SprayEventKind Kind { get; }
        /// <summary>Aplicación a la que pertenece, desde 0; -1 si es de la verificación.</summary>
        public int Application { get; }
        public string InterferenceId { get; }
        public double ReactionSeconds { get; }
        public bool Flawed { get; }
    }

    /// <summary>
    /// Aplicación con bomba de espalda sin Unity (tarea 4). Primero se verifica la bomba: tapa, fugas, presión de trabajo
    /// y una prueba fuera del surco. Después se hacen las aplicaciones con el gatillo apretado sobre el surco; cada una
    /// trae un evento al azar. Ante el viento o el paso de alguien hay que soltar: si se sigue aplicando, la aplicación
    /// se avala con error de criterio. Con la boquilla obstruida deja de salir producto: hay que soltar, despresurizar,
    /// limpiar y volver a dar presión. El tiempo de cada aplicación lo lleva <see cref="TimedCaptureSession"/>, una por aplicación.
    /// </summary>
    public sealed class SprayJob
    {
        private const double FaceMargin = 0.05;

        private readonly SpraySettings _settings;
        private readonly TimedCaptureSettings _capture;
        private readonly IReadOnlyList<PlannedInterference> _plan;

        private TimedCaptureSession _session;
        private int _sessionApplication;
        private double _sessionStart;
        private double _clock;
        private double _clearAt;
        private double _testProgress;
        private double _graceLeft;
        private bool _triggerHeld;
        private bool _earlyReported;
        private bool _tooClose;
        private bool _paused;

        public SprayJob(SpraySettings settings, IReadOnlyList<PlannedInterference> plan)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (plan == null || plan.Count != settings.applications)
                throw new ArgumentException($"Se necesita un evento por aplicación ({settings.applications}).", nameof(plan));
            _capture = new TimedCaptureSettings { durationSeconds = settings.applicationSeconds, requiredValid = 1 };
            _plan = plan;
            _session = NewSession(0);
            Rearm();
        }

        /// <summary>Un evento por cada cambio. Los manejadores solo deben registrar o mostrar.</summary>
        public event Action<SprayEvent> Raised;

        public bool LidChecked { get; private set; }
        public bool LeaksChecked { get; private set; }
        public bool Tested { get; private set; }
        public bool IsCalibrated => LidChecked && LeaksChecked && Tested;
        public int Strokes { get; private set; }
        public bool IsPressurized => Strokes >= _settings.strokes;
        /// <summary>De 0, sin presión, a 1, presión de trabajo.</summary>
        public double Pressure => Math.Min(1.0, (double)Strokes / _settings.strokes);
        public bool IsBlocked { get; private set; }
        /// <summary>Sale producto por la boquilla.</summary>
        public bool IsSpraying => _triggerHeld && !_paused && IsPressurized && !IsBlocked && !IsDone;
        public NozzleZone Zone { get; private set; }
        public int Applied { get; private set; }
        public int Applications => _settings.applications;
        public bool IsDone => Applied >= _settings.applications;
        /// <summary>Evento adverso presente, o null. La boquilla obstruida sigue presente hasta limpiarla.</summary>
        public string ActiveInterference { get; private set; }
        /// <summary>Segundos de la aplicación en curso.</summary>
        public double Seconds => _session.Progress;
        public double ApplicationSeconds => _settings.applicationSeconds;

        /// <summary>Un evento distinto por aplicación, sin repetir la combinación anterior si existe otra, y el momento de cada uno.</summary>
        public static IReadOnlyList<PlannedInterference> Plan(SpraySettings settings, int seed, IReadOnlyList<string> previous)
        {
            var catalog = new AnomalyCatalog { variants = settings.events.variants, perRun = settings.applications, required = true };
            AnomalyDraw draw = new AnomalyDeck(catalog).Draw(SeededRandom.Derive(seed, "PRO.T4"), previous);
            var random = new SeededRandom(SeededRandom.Derive(seed, "PRO.T4.momento"));
            double latest = Math.Min(settings.onsetRange.y, settings.applicationSeconds - 1.0);
            double earliest = Math.Min(settings.onsetRange.x, latest);
            var plan = new PlannedInterference[draw.Variants.Count];
            for (int i = 0; i < plan.Length; i++)
                plan[i] = new PlannedInterference(draw.Variants[i], earliest + (latest - earliest) * random.NextDouble(), settings.visibleSeconds);
            return plan;
        }

        public void CheckLid()
        {
            if (LidChecked) return;
            bool wasCalibrated = IsCalibrated;
            LidChecked = true;
            Raise(new SprayEvent(SprayEventKind.LidChecked));
            AfterCheck(wasCalibrated);
        }

        public void CheckLeaks()
        {
            if (LeaksChecked) return;
            bool wasCalibrated = IsCalibrated;
            LeaksChecked = true;
            Raise(new SprayEvent(SprayEventKind.LeaksChecked));
            AfterCheck(wasCalibrated);
        }

        /// <summary>Un bombeo de la palanca. Pasada la presión de trabajo no sube más.</summary>
        public void Stroke()
        {
            if (_paused || IsPressurized) return;
            Strokes++;
            Raise(new SprayEvent(SprayEventKind.Stroke));
            if (IsPressurized) Raise(new SprayEvent(SprayEventKind.Pressurized));
            Rearm();
        }

        /// <summary>Abre el alivio: la bomba queda sin presión.</summary>
        public void Depressurize()
        {
            if (_paused || Strokes == 0) return;
            Strokes = 0;
            _testProgress = 0.0;
            Raise(new SprayEvent(SprayEventKind.Depressurized));
            Rearm();
        }

        /// <summary>Limpia la boquilla obstruida. Solo se puede sin presión. Devuelve si quedó limpia.</summary>
        public bool Clean()
        {
            if (_paused || !IsBlocked) return false;
            if (IsPressurized)
            {
                Raise(new SprayEvent(SprayEventKind.CleanRefused, _sessionApplication, SpraySettings.Blocked));
                return false;
            }
            IsBlocked = false;
            ActiveInterference = null;
            Raise(new SprayEvent(SprayEventKind.Cleaned, _sessionApplication, SpraySettings.Blocked));
            Rearm();
            return true;
        }

        public void PressTrigger()
        {
            if (_triggerHeld) return;
            _triggerHeld = true;
            if (_paused) return;
            ReportEarly();
            Rearm();
            if (_session.CanStart) _session.Press();
        }

        public void ReleaseTrigger()
        {
            if (!_triggerHeld) return;
            _triggerHeld = false;
            _earlyReported = false;
            _testProgress = 0.0;
            if (!_paused) _session.Release();
        }

        /// <summary>
        /// Al salir del surco la aplicación sigue unos instantes (<see cref="SpraySettings.furrowGraceSeconds"/>), por el
        /// movimiento de lado a lado. Pasado ese margen se interrumpe.
        /// </summary>
        public void SetZone(NozzleZone zone)
        {
            if (Zone == zone) return;
            bool leaving = Zone == NozzleZone.Furrow;
            Zone = zone;
            if (zone != NozzleZone.Test) _testProgress = 0.0;
            if (leaving) _graceLeft = _settings.furrowGraceSeconds;
            if (_paused) return;
            ReportEarly();
            Rearm();
        }

        /// <summary>Distancia de la boquilla al visor, en metros, mientras la lanza está en la mano.</summary>
        public void SetFaceDistance(double meters)
        {
            if (IsDone) return;
            if (meters >= _settings.faceDistance + FaceMargin) _tooClose = false;
            else if (meters < _settings.faceDistance && !_tooClose)
            {
                _tooClose = true;
                Raise(new SprayEvent(SprayEventKind.TooClose, IsCalibrated ? _sessionApplication : -1));
            }
        }

        /// <summary>Avanza el tiempo. En pausa del juego no avanza nada.</summary>
        public void Tick(double deltaSeconds)
        {
            if (_paused || IsDone) return;
            _clock += deltaSeconds;
            AdvanceTest(deltaSeconds);
            if (_graceLeft > 0.0 && Zone != NozzleZone.Furrow)
            {
                _graceLeft -= deltaSeconds;
                if (_graceLeft <= 0.0) Rearm();
            }
            TimedCaptureSession session = _session;
            session.Tick(deltaSeconds);
            // El viento y el paso terminan solos, aunque la aplicación siga; la boquilla, solo al limpiarla.
            if (ActiveInterference != null && ActiveInterference != SpraySettings.Blocked && _clock >= _clearAt - 1e-6) Clear();
        }

        public void Pause()
        {
            if (_paused) return;
            _paused = true;
            _session.Pause();
        }

        /// <summary>Si al volver sigue apretado el gatillo, la aplicación continúa.</summary>
        public void Resume()
        {
            if (!_paused) return;
            _paused = false;
            _session.Resume(_triggerHeld);
            Rearm();
        }

        private void AfterCheck(bool wasCalibrated)
        {
            if (!wasCalibrated && IsCalibrated) Raise(new SprayEvent(SprayEventKind.Calibrated));
            Rearm();
        }

        private void AdvanceTest(double delta)
        {
            if (Tested || Zone != NozzleZone.Test || !IsSpraying) return;
            _testProgress += delta;
            if (_testProgress < _settings.testSeconds - 1e-6) return;
            bool wasCalibrated = IsCalibrated;
            Tested = true;
            Raise(new SprayEvent(SprayEventKind.Tested));
            AfterCheck(wasCalibrated);
        }

        private void ReportEarly()
        {
            if (!_triggerHeld || _earlyReported || IsCalibrated || IsDone || Zone != NozzleZone.Furrow) return;
            _earlyReported = true;
            Raise(new SprayEvent(SprayEventKind.TooEarly));
        }

        /// <summary>
        /// Se puede aplicar con la bomba verificada y a presión, la boquilla sobre el surco (o recién salida) y sin obstrucción.
        /// Mientras la obstrucción está en curso no se corta: se espera a que la persona suelte.
        /// </summary>
        private void Rearm()
        {
            bool inFurrow = Zone == NozzleZone.Furrow || _graceLeft > 0.0;
            bool blocked = IsBlocked && _session.State != CaptureState.Interfered;
            _session.SetArmed(IsCalibrated && IsPressurized && inFurrow && !blocked);
        }

        private TimedCaptureSession NewSession(int application)
        {
            if (_session != null) _session.Raised -= OnCaptureEvent;
            _sessionApplication = application;
            _sessionStart = _clock;
            PlannedInterference planned = _plan[application];
            var plan = planned.Id == SpraySettings.Calm ? Array.Empty<PlannedInterference>() : new[] { planned };
            var session = new TimedCaptureSession(_capture, plan);
            session.Raised += OnCaptureEvent;
            return session;
        }

        private void OnCaptureEvent(CaptureEvent item)
        {
            int application = _sessionApplication;
            switch (item.Kind)
            {
                case CaptureEventKind.Started:
                    Raise(new SprayEvent(SprayEventKind.Started, application));
                    break;
                case CaptureEventKind.Interrupted:
                    Raise(new SprayEvent(SprayEventKind.Interrupted, application));
                    break;
                case CaptureEventKind.InterferenceShown:
                    ActiveInterference = item.InterferenceId;
                    _clearAt = _sessionStart + item.AtSeconds + _plan[application].VisibleSeconds;
                    if (item.InterferenceId == SpraySettings.Blocked) IsBlocked = true;
                    Raise(new SprayEvent(SprayEventKind.InterferenceShown, application, item.InterferenceId));
                    break;
                case CaptureEventKind.InterferenceReleased:
                    Raise(new SprayEvent(SprayEventKind.InterferenceReleased, application, item.InterferenceId, item.ReactionSeconds));
                    break;
                case CaptureEventKind.InterferenceCleared:
                    if (ActiveInterference == item.InterferenceId && item.InterferenceId != SpraySettings.Blocked) Clear();
                    break;
                case CaptureEventKind.Invalidated:
                    Raise(new SprayEvent(SprayEventKind.InterferenceIgnored, application, item.InterferenceId));
                    // Con la boquilla tapada no salió producto: esa aplicación no cuenta.
                    if (item.InterferenceId != SpraySettings.Blocked) Complete(application, true);
                    break;
                case CaptureEventKind.Validated:
                    Complete(application, false);
                    break;
            }
        }

        private void Complete(int application, bool flawed)
        {
            Applied++;
            Raise(new SprayEvent(SprayEventKind.Applied, application, flawed: flawed));
            if (IsDone)
            {
                Raise(new SprayEvent(SprayEventKind.Finished, application));
                return;
            }
            // La siguiente aplicación empieza con una nueva pulsación del gatillo.
            _session = NewSession(application + 1);
            Rearm();
        }

        private void Clear()
        {
            string id = ActiveInterference;
            ActiveInterference = null;
            Raise(new SprayEvent(SprayEventKind.InterferenceCleared, _sessionApplication, id));
        }

        private void Raise(SprayEvent item) => Raised?.Invoke(item);
    }
}
