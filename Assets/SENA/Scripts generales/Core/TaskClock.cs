using System;

namespace Sena.Core
{
    /// <summary>
    /// Reloj de una tarea. Se detiene mientras haya al menos un motivo activo. La reposición tiene un límite por tarea:
    /// al agotarse, el reloj vuelve solo y la tarea siempre puede terminar.
    /// </summary>
    public sealed class TaskClock
    {
        private float _last;

        /// <summary>Se agotó el tiempo de reposición y el reloj volvió a correr.</summary>
        public event Action SupplyExpired;

        public float Elapsed { get; private set; }
        /// <summary>Segundos sin avances, para la pista.</summary>
        public float Idle { get; private set; }
        /// <summary>Lo que queda en esta tarea para esperar reposiciones.</summary>
        public float SupplyLeft { get; private set; }
        public ClockStop Stops { get; private set; }
        public bool IsRunning { get; private set; }

        public void Begin(float now, float supplySeconds)
        {
            ForgetTaskStops();
            Elapsed = 0f;
            Idle = 0f;
            SupplyLeft = supplySeconds;
            _last = now;
            IsRunning = true;
        }

        public void End(float now)
        {
            Advance(now);
            IsRunning = false;
            ForgetTaskStops();
        }

        public void Advance(float now)
        {
            float delta = now - _last;
            _last = now;
            if (!IsRunning) return;
            if (Stops == ClockStop.Supply) SpendSupply(delta);
            else if (Stops == ClockStop.None) Count(delta);
        }

        /// <summary>Devuelve falso si ese motivo ya estaba activo o no puede detener el reloj.</summary>
        public bool Stop(ClockStop reason, float now)
        {
            Advance(now);
            if ((Stops & reason) != 0 || !CanStop(reason)) return false;
            Stops |= reason;
            return true;
        }

        /// <summary>Devuelve falso si ese motivo no estaba activo.</summary>
        public bool Continue(ClockStop reason, float now)
        {
            Advance(now);
            if ((Stops & reason) == 0) return false;
            Stops &= ~reason;
            return true;
        }

        public void ResetIdle() => Idle = 0f;

        private bool CanStop(ClockStop reason) => reason switch
        {
            // La persona puede quitarse el visor también entre tareas.
            ClockStop.Headset => true,
            ClockStop.Supply => IsRunning && SupplyLeft > 0f,
            _ => IsRunning
        };

        /// <summary>El menú y la reposición son de la tarea; el visor puede seguir fuera de la cabeza.</summary>
        private void ForgetTaskStops() => Stops &= ClockStop.Headset;

        private void SpendSupply(float delta)
        {
            float spent = Math.Min(delta, SupplyLeft);
            SupplyLeft -= spent;
            if (SupplyLeft > 0f) return;
            Stops = ClockStop.None;
            Count(delta - spent);
            SupplyExpired?.Invoke();
        }

        private void Count(float delta)
        {
            Elapsed += delta;
            Idle += delta;
        }
    }
}
