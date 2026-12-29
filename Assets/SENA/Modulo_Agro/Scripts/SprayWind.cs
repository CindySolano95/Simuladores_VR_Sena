using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Agro
{
    /// <summary>Viento fuerte en el surco: cruza polvo y la aspersión se va de lado mientras dura.</summary>
    public sealed class SprayWind : TimedInterference
    {
        [SerializeField] private ParticleSystem dust;
        [Tooltip("Aspersión de la lanza: el viento la desvía.")]
        [SerializeField] private ParticleSystem spray;

        protected override void OnIdle()
        {
            if (dust != null) dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            SetDrift(false);
        }

        protected override void OnPlay()
        {
            dust.Play(true);
            SetDrift(true);
        }

        protected override void Animate(float progress) { }

        protected override void OnPaused(bool paused)
        {
            if (paused) dust.Pause(true);
            else dust.Play(true);
        }

        private void SetDrift(bool on)
        {
            if (spray == null) return;
            ParticleSystem.ForceOverLifetimeModule force = spray.forceOverLifetime;
            force.enabled = on;
        }
    }
}
