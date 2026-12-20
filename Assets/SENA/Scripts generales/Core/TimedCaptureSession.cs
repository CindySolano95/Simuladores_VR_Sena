using System;
using System.Collections.Generic;

namespace Sena.Core
{
    /// <summary>Configuración de una serie de capturas. Los valores por defecto son los del guion (dos capturas de 10 s).</summary>
    [Serializable]
    public sealed class TimedCaptureSettings
    {
        /// <summary>Segundos activos que hay que sostener la acción para que una captura cuente.</summary>
        public double durationSeconds = 10.0;

        /// <summary>Capturas válidas necesarias para terminar.</summary>
        public int requiredValid = 2;
    }

    /// <summary>
    /// Interferencia que aparecerá en una captura: a los <see cref="OnsetSeconds"/> de iniciada y visible al menos
    /// <see cref="VisibleSeconds"/>. La elige quien arma la tarea (por ejemplo, con <see cref="AnomalyDeck"/>).
    /// </summary>
    public readonly struct PlannedInterference
    {
        /// <param name="validBefore">Capturas válidas que deben llevarse para que aparezca; con 0 puede salir desde la primera.</param>
        public PlannedInterference(string id, double onsetSeconds, double visibleSeconds, int validBefore = 0)
        {
            Id = id;
            OnsetSeconds = onsetSeconds;
            VisibleSeconds = visibleSeconds;
            ValidBefore = validBefore;
        }

        public string Id { get; }
        public double OnsetSeconds { get; }
        public double VisibleSeconds { get; }
        public int ValidBefore { get; }
    }

    public enum CaptureState
    {
        /// <summary>
        /// Se puede iniciar. Si quedó progreso porque se soltó durante una pausa (<see cref="TimedCaptureSession.Progress"/>
        /// mayor que cero), la próxima pulsación continúa la captura en vez de empezar otra.
        /// </summary>
        Ready,
        /// <summary>La acción se sostiene y el tiempo de la captura avanza.</summary>
        Capturing,
        /// <summary>Apareció una interferencia: la captura ya no puede valer. Se espera que se suelte.</summary>
        Interfered,
        /// <summary>Se soltó o terminó en rojo; se espera a que la interferencia desaparezca.</summary>
        WaitingClear,
        /// <summary>Se reunieron las capturas válidas.</summary>
        Completed
    }

    public enum CaptureEventKind
    {
        Started,
        /// <summary>Continúa una captura que una pausa dejó a medias.</summary>
        Continued,
        /// <summary>Se dejó de sostener o se perdió la condición de inicio antes de terminar; no es un error.</summary>
        Interrupted,
        InterferenceShown,
        /// <summary>
        /// Se salió de la interferencia antes de que terminara la captura; incluye el tiempo de reacción. <c>Reason</c>
        /// dice si se soltó (<see cref="InterruptReason.Released"/>) o se perdió la condición (<see cref="InterruptReason.Disarmed"/>).
        /// </summary>
        InterferenceReleased,
        InterferenceCleared,
        /// <summary>La captura terminó con la interferencia visible: no es válida.</summary>
        Invalidated,
        Validated,
        Completed
    }

    public enum InterruptReason { None, Released, Disarmed }

    /// <summary>Lo ocurrido en la sesión, con el tiempo activo (sin pausas) en que ocurrió.</summary>
    public readonly struct CaptureEvent
    {
        public CaptureEvent(CaptureEventKind kind, int attempt, double atSeconds, string interferenceId = null,
            double reactionSeconds = 0.0, InterruptReason reason = InterruptReason.None)
        {
            Kind = kind;
            Attempt = attempt;
            AtSeconds = atSeconds;
            InterferenceId = interferenceId;
            ReactionSeconds = reactionSeconds;
            Reason = reason;
        }

        public CaptureEventKind Kind { get; }
        /// <summary>Número de intento, desde 1.</summary>
        public int Attempt { get; }
        public double AtSeconds { get; }
        public string InterferenceId { get; }
        public double ReactionSeconds { get; }
        public InterruptReason Reason { get; }

        public override string ToString() => $"{Kind} #{Attempt} {AtSeconds:0.###}s {InterferenceId} {ReactionSeconds:0.###} {Reason}";
    }

    /// <summary>
    /// Lógica de una captura temporizada, sin Unity: se sostiene una acción durante un tiempo fijo; si aparece una
    /// interferencia hay que soltar, esperar a que desaparezca y repetir. Una captura que termina con la interferencia
    /// visible se invalida. Quien la usa entrega el tiempo con <see cref="Tick"/> y decide si es escalado o real;
    /// la pausa congela la captura, la interferencia y el tiempo activo.
    /// Una interferencia planificada solo se consume cuando aparece, así que una serie que termina las mostró todas.
    /// Los manejadores de <see cref="Raised"/> solo deben registrar o mostrar: no deben llamar de vuelta a la sesión
    /// mientras se emite un evento.
    /// </summary>
    public sealed class TimedCaptureSession
    {
        /// <summary>Margen para que la suma de fotogramas en coma flotante no deje una captura a una millonésima del final.</summary>
        private const double Tolerance = 1e-6;

        private readonly double _duration;
        private readonly int _required;
        private readonly PlannedInterference[] _plan;
        private readonly Queue<PlannedInterference> _pending = new Queue<PlannedInterference>();

        private string _shownId;
        private double _shownAt;
        private double _visibleLeft;

        public TimedCaptureSession(TimedCaptureSettings settings, IReadOnlyList<PlannedInterference> plan = null)
        {
            IReadOnlyList<string> problems = Problems(settings, plan);
            if (problems.Count > 0)
                throw new ArgumentException("Captura temporizada inválida: " + string.Join(" ", problems));

            _duration = settings.durationSeconds;
            _required = settings.requiredValid;
            _plan = plan == null ? Array.Empty<PlannedInterference>() : new List<PlannedInterference>(plan).ToArray();
            IsArmed = true;
            Reset();
        }

        /// <summary>Un evento por cada cambio; nunca se repite el mismo hecho.</summary>
        public event Action<CaptureEvent> Raised;

        public CaptureState State { get; private set; }
        public bool IsPaused { get; private set; }
        /// <summary>Condición externa para iniciar, como la sonda dentro del escape.</summary>
        public bool IsArmed { get; private set; }
        public bool CanStart => !IsPaused && IsArmed && State == CaptureState.Ready;
        public int ValidCount { get; private set; }
        public int Attempt { get; private set; }
        public int PendingInterferences => _pending.Count;
        /// <summary>Segundos acumulados de la captura en curso.</summary>
        public double Progress { get; private set; }
        /// <summary>Tiempo de la sesión sin contar las pausas.</summary>
        public double ActiveSeconds { get; private set; }

        public static IReadOnlyList<string> Problems(TimedCaptureSettings settings, IReadOnlyList<PlannedInterference> plan)
        {
            var problems = new List<string>();
            if (settings == null)
            {
                problems.Add("Falta la configuración de la captura.");
                return problems;
            }

            double duration = settings.durationSeconds;
            if (!(duration > 0.0) || double.IsInfinity(duration))
                problems.Add($"La duración de la captura ({duration}) debe ser un número positivo.");
            if (settings.requiredValid < 1) problems.Add("Se necesita al menos una captura válida.");
            if (plan == null) return problems;

            for (int i = 0; i < plan.Count; i++)
            {
                PlannedInterference item = plan[i];
                string name = string.IsNullOrWhiteSpace(item.Id) ? $"La interferencia {i + 1}" : $"La interferencia «{item.Id}»";
                if (string.IsNullOrWhiteSpace(item.Id)) problems.Add($"{name} no tiene identificador.");
                if (!(item.OnsetSeconds >= 0.0) || !(item.OnsetSeconds < duration))
                    problems.Add($"{name} debe aparecer entre 0 y {duration} s de la captura (indicado: {item.OnsetSeconds}).");
                if (item.ValidBefore < 0 || item.ValidBefore >= settings.requiredValid)
                    problems.Add($"{name} nunca aparecería: pide {item.ValidBefore} capturas válidas antes y la serie termina con {settings.requiredValid}.");
                if (!(item.VisibleSeconds > 0.0) || double.IsInfinity(item.VisibleSeconds))
                    problems.Add($"{name} debe permanecer visible un tiempo positivo (indicado: {item.VisibleSeconds}).");
            }
            return problems;
        }

        /// <summary>Empieza a sostener la acción. Devuelve si se aceptó.</summary>
        public bool Press()
        {
            if (!CanStart) return false;
            CaptureEventKind kind = CaptureEventKind.Continued;
            if (Progress <= 0.0)
            {
                Attempt++;
                kind = CaptureEventKind.Started;
            }
            State = CaptureState.Capturing;
            Raise(kind, ActiveSeconds);
            return true;
        }

        /// <summary>Deja de sostener la acción.</summary>
        public void Release()
        {
            if (IsPaused) return;
            if (State == CaptureState.Capturing) Interrupt(InterruptReason.Released);
            else if (State == CaptureState.Interfered) ReleaseInterference(InterruptReason.Released);
        }

        /// <summary>Cambia la condición de inicio. Si se pierde con una captura en curso, la captura se interrumpe.</summary>
        public void SetArmed(bool armed)
        {
            if (IsArmed == armed) return;
            IsArmed = armed;
            if (!armed && !IsPaused) Disarm();
        }

        public void Pause()
        {
            if (State != CaptureState.Completed) IsPaused = true;
        }

        /// <param name="triggerHeld">
        /// Si al volver se sigue sosteniendo la acción. Si no, una captura en curso conserva su progreso y continúa
        /// con la próxima pulsación; ante una interferencia, cuenta como soltar. No inicia una captura que no estaba
        /// en curso: para eso hace falta <see cref="Press"/>. Si al volver no se cumple la condición de inicio, se interrumpe.
        /// </param>
        public void Resume(bool triggerHeld)
        {
            if (!IsPaused) return;
            IsPaused = false;
            if (!IsArmed) Disarm();
            else if (triggerHeld) return;
            else if (State == CaptureState.Capturing) State = CaptureState.Ready;
            else if (State == CaptureState.Interfered) ReleaseInterference(InterruptReason.Released);
        }

        /// <summary>Avanza el tiempo activo. No hace nada en pausa ni con la serie completa.</summary>
        public void Tick(double deltaSeconds)
        {
            if (!(deltaSeconds >= 0.0) || double.IsInfinity(deltaSeconds))
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), "El tiempo debe ser un número no negativo.");
            if (IsPaused || State == CaptureState.Completed) return;

            double at = ActiveSeconds;
            ActiveSeconds += deltaSeconds;
            switch (State)
            {
                case CaptureState.Capturing: AdvanceCapture(deltaSeconds, at); break;
                case CaptureState.Interfered: AdvanceInterfered(deltaSeconds, at); break;
                case CaptureState.WaitingClear: AdvanceClear(deltaSeconds, at); break;
            }
        }

        /// <summary>Vuelve al estado inicial con el mismo plan, para una nueva sesión. Conserva la condición de inicio, que es externa.</summary>
        public void Reset()
        {
            _pending.Clear();
            foreach (PlannedInterference item in _plan) _pending.Enqueue(item);
            State = CaptureState.Ready;
            IsPaused = false;
            ValidCount = 0;
            Attempt = 0;
            Progress = 0.0;
            ActiveSeconds = 0.0;
            _shownId = null;
            _shownAt = 0.0;
            _visibleLeft = 0.0;
        }

        private void AdvanceCapture(double delta, double at)
        {
            double toEnd = _duration - Progress;
            bool isDue = _pending.Count > 0 && _pending.Peek().ValidBefore <= ValidCount;
            double toOnset = isDue ? _pending.Peek().OnsetSeconds - Progress : double.PositiveInfinity;

            if (toOnset <= toEnd && toOnset <= delta + Tolerance)
            {
                double used = Math.Max(0.0, toOnset);
                Progress += used;
                ShowInterference(at + used);
                AdvanceInterfered(delta - used, at + used);
            }
            else if (toEnd <= delta + Tolerance)
            {
                Progress = 0.0;
                Validate(at + Math.Max(0.0, toEnd));
            }
            else Progress += delta;
        }

        private void AdvanceInterfered(double delta, double at)
        {
            double toEnd = _duration - Progress;
            if (toEnd <= delta + Tolerance)
            {
                double used = Math.Max(0.0, toEnd);
                _visibleLeft -= used;
                Progress = 0.0;
                Raise(CaptureEventKind.Invalidated, at + used, _shownId);
                WaitForClear(delta - used, at + used);
                return;
            }
            Progress += delta;
            _visibleLeft -= delta;
        }

        private void AdvanceClear(double delta, double at)
        {
            if (_visibleLeft > delta + Tolerance)
            {
                _visibleLeft -= delta;
                return;
            }
            double used = Math.Max(0.0, _visibleLeft);
            string id = _shownId;
            _visibleLeft = 0.0;
            _shownId = null;
            State = CaptureState.Ready;
            Raise(CaptureEventKind.InterferenceCleared, at + used, id);
        }

        private void ShowInterference(double at)
        {
            PlannedInterference item = _pending.Dequeue();
            _shownId = item.Id;
            _shownAt = at;
            _visibleLeft = item.VisibleSeconds;
            State = CaptureState.Interfered;
            Raise(CaptureEventKind.InterferenceShown, at, item.Id);
        }

        private void ReleaseInterference(InterruptReason reason)
        {
            Progress = 0.0;
            Raise(CaptureEventKind.InterferenceReleased, ActiveSeconds, _shownId, ActiveSeconds - _shownAt, reason);
            WaitForClear(0.0, ActiveSeconds);
        }

        private void WaitForClear(double delta, double at)
        {
            State = CaptureState.WaitingClear;
            AdvanceClear(delta, at);
        }

        /// <summary>Sin la condición de inicio no puede quedar una captura en curso ni progreso guardado.</summary>
        private void Disarm()
        {
            if (State == CaptureState.Interfered) ReleaseInterference(InterruptReason.Disarmed);
            else if (State == CaptureState.Capturing || (State == CaptureState.Ready && Progress > 0.0))
                Interrupt(InterruptReason.Disarmed);
        }

        private void Interrupt(InterruptReason reason)
        {
            Progress = 0.0;
            State = CaptureState.Ready;
            Raise(CaptureEventKind.Interrupted, ActiveSeconds, reason: reason);
        }

        private void Validate(double at)
        {
            ValidCount++;
            Raise(CaptureEventKind.Validated, at);
            State = ValidCount >= _required ? CaptureState.Completed : CaptureState.Ready;
            if (State == CaptureState.Completed) Raise(CaptureEventKind.Completed, at);
        }

        private void Raise(CaptureEventKind kind, double at, string interferenceId = null, double reaction = 0.0,
            InterruptReason reason = InterruptReason.None) =>
            Raised?.Invoke(new CaptureEvent(kind, Attempt, at, interferenceId, reaction, reason));
    }
}
