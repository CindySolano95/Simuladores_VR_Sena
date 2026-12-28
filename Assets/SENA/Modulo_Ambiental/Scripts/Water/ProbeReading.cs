using System;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>Dónde está la punta de la sonda respecto al frasco.</summary>
    public enum ProbeContact { Outside, Clear, Touching }

    public enum ProbePhase { Out, Stabilizing, Fixed }

    /// <summary>El paso de la medición que la pantalla y las luces piden en cada momento.</summary>
    public enum ProbeGuide { Waiting, PlaceBottle, TakeProbe, InsertProbe, HoldStill, Done }

    /// <summary>Qué paso falta, en orden: el frasco en el soporte, la sonda en la mano, dentro del frasco y quieta.</summary>
    public static class ProbeGuidance
    {
        public static ProbeGuide Next(bool bottleOnStand, bool probeInHand, ProbePhase phase)
        {
            if (phase == ProbePhase.Fixed) return ProbeGuide.Done;
            if (!bottleOnStand) return ProbeGuide.PlaceBottle;
            if (phase == ProbePhase.Stabilizing) return ProbeGuide.HoldStill;
            return probeInHand ? ProbeGuide.InsertProbe : ProbeGuide.TakeProbe;
        }
    }

    /// <summary>
    /// Lectura del multiparámetro, sin Unity: dentro del frasco y sin tocar fondo ni paredes se estabiliza hasta quedar
    /// «Fijo». Tocar reinicia la espera; sacarla antes también. Una vez fija, la lectura se conserva.
    /// </summary>
    public sealed class ProbeReading
    {
        private readonly float _stabilizeSeconds;
        private bool _touching;

        public ProbeReading(float stabilizeSeconds) => _stabilizeSeconds = Mathf.Max(0.01f, stabilizeSeconds);

        public ProbePhase Phase { get; private set; } = ProbePhase.Out;
        public float Progress { get; private set; }

        /// <summary>Empezó a tocar el fondo o una pared. Se avisa una vez por toque.</summary>
        public event Action Touched;
        public event Action Fixed;

        public void Tick(float deltaTime, ProbeContact contact)
        {
            if (Phase == ProbePhase.Fixed) return;
            switch (contact)
            {
                case ProbeContact.Outside:
                    Phase = ProbePhase.Out;
                    Progress = 0f;
                    _touching = false;
                    return;
                case ProbeContact.Touching:
                    Phase = ProbePhase.Stabilizing;
                    Progress = 0f;
                    if (_touching) return;
                    _touching = true;
                    Touched?.Invoke();
                    return;
                default:
                    _touching = false;
                    Phase = ProbePhase.Stabilizing;
                    Progress = Mathf.Min(1f, Progress + deltaTime / _stabilizeSeconds);
                    if (Progress < 1f) return;
                    Phase = ProbePhase.Fixed;
                    Fixed?.Invoke();
                    return;
            }
        }
    }

    public static class ProbePlacement
    {
        /// <param name="tip">La punta, medida desde el centro del fondo interior del frasco, con Y hacia la boca.</param>
        /// <param name="margin">Cercanía al vidrio que ya cuenta como tocarlo.</param>
        public static ProbeContact Classify(Vector3 tip, float innerRadius, float innerHeight, float margin)
        {
            float radial = new Vector2(tip.x, tip.z).magnitude;
            if (tip.y > innerHeight || tip.y < -2f * margin || radial > innerRadius + 2f * margin) return ProbeContact.Outside;
            return tip.y < margin || radial > innerRadius - margin ? ProbeContact.Touching : ProbeContact.Clear;
        }
    }
}
