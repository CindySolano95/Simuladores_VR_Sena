using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>Ráfaga de viento: polvo y hojas cruzan frente a la persona mientras suena el viento.</summary>
    public sealed class WindGust : TimedInterference
    {
        [SerializeField] private ParticleSystem dust;

        protected override void OnIdle()
        {
            if (dust != null) dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        protected override void OnPlay() => dust.Play(true);

        protected override void Animate(float progress) { }

        protected override void OnPaused(bool paused)
        {
            if (paused) dust.Pause(true);
            else dust.Play(true);
        }
    }
}
