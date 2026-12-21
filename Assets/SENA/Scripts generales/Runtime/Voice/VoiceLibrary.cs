using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>
    /// Voz en off de un módulo. Cada audio se busca por el texto exacto que se ve en pantalla: si el texto cambia,
    /// la grabación anterior deja de usarse y el texto nuevo queda pendiente.
    /// </summary>
    [CreateAssetMenu(menuName = "SENA/Voz en off", fileName = "Voz")]
    public sealed class VoiceLibrary : ScriptableObject
    {
        public List<VoiceLine> lines = new List<VoiceLine>();

        /// <summary>Textos que faltan por grabar.</summary>
        public IEnumerable<string> Pending => lines.Where(l => l.clip == null).Select(l => l.text);

        /// <summary>Audio de ese texto, o nulo si no está grabado.</summary>
        public AudioClip Find(string text)
        {
            VoiceLine line = lines.Find(l => l.text == text);
            return line != null ? line.clip : null;
        }
    }
}
