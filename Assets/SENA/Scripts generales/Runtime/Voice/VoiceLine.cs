using System;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Un texto de la experiencia y su grabación.</summary>
    [Serializable]
    public sealed class VoiceLine
    {
        [TextArea(1, 6)] public string text;
        [Tooltip("Vacío mientras no esté grabado: el texto se muestra igual.")]
        public AudioClip clip;
    }
}
