using System;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Dónde está la punta respecto a lo que se mide: fuera, bien puesta o tocando donde no debe.</summary>
    public enum ProbeContact { Outside, Clear, Touching }

    public enum ProbePhase { Out, Stabilizing, Fixed }

    /// <summary>
    /// Lectura con contacto quieto, sin Unity: bien puesta y sin tocar donde no debe, se estabiliza hasta quedar «Fijo»
    /// (la sonda en el frasco, el termómetro en el animal). Tocar reinicia la espera; sacarla antes también. Una vez fija,
    /// la lectura se conserva.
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
