using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>
    /// Una interferencia que se oye y se ve durante los segundos que la tarea indica y después termina sola, como el
    /// avión de la medición de ruido o el viento en la aplicación del surco. Solo se actualiza mientras dura; la pausa del juego la congela.
    /// </summary>
    public abstract class TimedInterference : MonoBehaviour
    {
        [Tooltip("Identificador de la variante en los parámetros del módulo, como avion, perro o viento.")]
        [SerializeField] private string id;
        [SerializeField] private AudioSource sound;

        private float _seconds;
        private float _elapsed;
        private bool _paused;

        public string Id => id;
        public bool IsPlaying { get; private set; }

        /// <summary>En Start, cuando el animador y las partículas ya están listos. Después solo se actualiza mientras suena.</summary>
        private void Start()
        {
            if (IsPlaying) return;
            enabled = false;
            OnIdle();
        }

        public void Play(float seconds)
        {
            _seconds = Mathf.Max(0.1f, seconds);
            _elapsed = 0f;
            _paused = false;
            IsPlaying = true;
            enabled = true;
            OnPlay();
            Animate(0f);
            if (sound != null) sound.Play();
        }

        public void SetPaused(bool paused)
        {
            if (!IsPlaying || _paused == paused) return;
            _paused = paused;
            if (sound != null)
            {
                if (paused) sound.Pause();
                else sound.UnPause();
            }
            OnPaused(paused);
        }

        /// <summary>Corta la interferencia antes de tiempo, por ejemplo si la tarea termina.</summary>
        public void Stop()
        {
            if (!IsPlaying) return;
            IsPlaying = false;
            _paused = false;
            enabled = false;
            if (sound != null) sound.Stop();
            OnIdle();
        }

        private void Update()
        {
            if (_paused) return;
            _elapsed += Time.deltaTime;
            Animate(Mathf.Clamp01(_elapsed / _seconds));
            if (_elapsed >= _seconds) Stop();
        }

        /// <summary>Estado de reposo: lo que se ve cuando no hay interferencia.</summary>
        protected abstract void OnIdle();
        protected abstract void OnPlay();
        /// <param name="progress">De 0 al empezar a 1 al terminar.</param>
        protected abstract void Animate(float progress);
        protected virtual void OnPaused(bool paused) { }
    }
}
