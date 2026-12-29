using Sena.Interaction;

namespace Sena.Modulo.Ambiental
{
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
}
