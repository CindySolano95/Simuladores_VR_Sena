using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>
    /// Dice en voz alta lo que se muestra en pantalla. Solo suena una frase a la vez.
    /// Si un texto no está grabado, se calla: la experiencia nunca depende del audio.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class Narrator : MonoBehaviour
    {
        [SerializeField] private AudioSource source;
        [SerializeField] private VoiceLibrary library;

        private bool _paused;

        /// <summary>Reemplaza lo que esté sonando y devuelve cuántos segundos dura la frase; cero si no tiene audio.</summary>
        public float Say(string text)
        {
            Stop();
            AudioClip clip = library != null ? library.Find(text) : null;
            if (clip == null) return 0f;
            source.clip = clip;
            source.Play();
            if (_paused) source.Pause();
            return clip.length;
        }

        public void Stop()
        {
            source.Stop();
            source.clip = null;
        }

        /// <summary>En pausa también espera la frase que llegue: se oirá al continuar.</summary>
        public void SetPaused(bool paused)
        {
            _paused = paused;
            if (paused) source.Pause();
            else source.UnPause();
        }
    }
}
