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

        private bool _paused;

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

        protected abstract void OnBegin();
        protected virtual void OnEnd(bool timeUp) { }

        protected void Finish()
        {
            if (Context != null) Finished?.Invoke();
        }
    }
}
