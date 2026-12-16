using System;
using Sena.Interaction;

namespace Sena.Modulo.Diesel
{
    /// <summary>Qué objeto se ilumina con la pista de cada evento.</summary>
    [Serializable]
    public sealed class HintLight
    {
        public string eventId;
        public Highlighter highlight;
    }

    /// <summary>Luces de pista de una tarea: se enciende la del evento pendiente y se apaga al avanzar.</summary>
    [Serializable]
    public sealed class HintLights
    {
        public HintLight[] lights = Array.Empty<HintLight>();

        public void Show(string eventId)
        {
            foreach (HintLight light in lights)
                if (light.eventId == eventId) light.highlight.Show(true);
        }

        public void Hide()
        {
            foreach (HintLight light in lights) light.highlight.Show(false);
        }
    }
}
