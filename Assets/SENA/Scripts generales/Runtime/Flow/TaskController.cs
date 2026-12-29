using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sena.Runtime
{
    /// <summary>
    /// Base de todas las tareas. El flujo la inicia y la cierra; la tarea solo conoce sus objetos
    /// y avisa cuando termina.
    /// </summary>
    public abstract class TaskController : MonoBehaviour
    {
        [SerializeField] private TaskDefinition definition;
        [SerializeField] private Transform playerSpot;
        [SerializeField] private Transform panelSpot;
        [SerializeField] private Transform noticeSpot;
        [SerializeField] private Transform hudSpot;
        [Tooltip("Objetos que solo existen durante esta tarea, incluido su escenario.")]
        [SerializeField] private GameObject[] content = Array.Empty<GameObject>();

        [Tooltip("Botones y carteles que se ocultan mientras se lee la instrucción o hay una pausa.")]
        [SerializeField] private GameObject[] runningOnly = Array.Empty<GameObject>();

        [Tooltip("Sitios de trabajo de una opción que se elige: no se ven ni se pueden tomar hasta que la persona llega a ellos.")]
        [SerializeField] private GameObject[] hiddenUntilReached = Array.Empty<GameObject>();

        private bool _paused;
        private HiddenSites _sites;
        private HiddenSites Sites => _sites ??= new HiddenSites(hiddenUntilReached);

        public event Action Finished;
        /// <summary>Avisa a los objetos de la estación cuándo se pueden usar.</summary>
        public event Action RunningChanged;

        public TaskDefinition Definition => definition;
        public Transform PlayerSpot => playerSpot;
        public Transform PanelSpot => panelSpot;
        public Transform NoticeSpot => noticeSpot;
        public Transform HudSpot => hudSpot;
        /// <summary>Lo que se enciende solo durante esta tarea; las herramientas de editor lo consultan.</summary>
        public System.Collections.Generic.IReadOnlyList<GameObject> Content => content;
        protected ITaskContext Context { get; private set; }
        public bool IsRunning => Context != null && !_paused;
        public bool AssistanceOn => Context != null && Context.AssistanceOn;

        public void SetContentActive(bool active)
        {
            foreach (GameObject item in content) item.SetActive(active);
            // Al entrar, o al volver a entrar para reiniciar, el sitio de cada opción espera a que la persona llegue.
            if (active) Sites.Hide();
            ShowRunningOnly();
        }

        /// <summary>En pausa nada de la estación se puede tomar ni pulsar.</summary>
        public void SetPaused(bool paused)
        {
            _paused = paused;
            foreach (GameObject item in content)
                foreach (GraphicRaycaster raycaster in item.GetComponentsInChildren<GraphicRaycaster>(true)) raycaster.enabled = !paused;
            NotifyRunning();
        }

        /// <summary>Espera que no avanza mientras la tarea está en pausa.</summary>
        protected IEnumerator Wait(float seconds)
        {
            while (seconds > 0f)
            {
                yield return null;
                if (!_paused) seconds -= Time.deltaTime;
            }
        }

        public void Begin(ITaskContext context)
        {
            Context = context;
            Sites.Hide();
            OnBegin();
            NotifyRunning();
        }

        public void End(bool timeUp)
        {
            if (Context == null) return;
            OnEnd(timeUp);
            StopAllCoroutines();
            Context = null;
            NotifyRunning();
        }

        private void NotifyRunning()
        {
            ShowRunningOnly();
            RunningChanged?.Invoke();
        }

        private void ShowRunningOnly()
        {
            foreach (GameObject item in runningOnly) item.SetActive(IsRunning);
        }

        /// <summary>Señal visual que acompaña la pista escrita.</summary>
        public virtual void ShowHint(string eventId) { }

        /// <summary>La persona llegó al sitio: se enciende, con sus piezas.</summary>
        protected void Reveal(GameObject site) => Sites.Reveal(site);

        /// <summary>Se vuelve a elegir: los sitios se apagan otra vez, como al empezar.</summary>
        protected void HideSites() => Sites.Hide();

        protected abstract void OnBegin();
        protected virtual void OnEnd(bool timeUp) { }

        protected void Finish()
        {
            if (Context != null) Finished?.Invoke();
        }
    }
}
