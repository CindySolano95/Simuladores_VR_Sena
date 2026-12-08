using System;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Un gesto que se practica antes de los módulos. No tiene puntaje ni tiempo límite.</summary>
    public abstract class Practice : MonoBehaviour
    {
        private const float NormalSpeed = 1f;

        [Tooltip("Ayudas que solo se ven durante esta práctica.")]
        [SerializeField] private GameObject[] aids = Array.Empty<GameObject>();
        [Tooltip("Opcional: objetos que se retiran mientras dura esta práctica.")]
        [SerializeField] private GameObject[] removed = Array.Empty<GameObject>();
        [SerializeField] private GuideMotion guide;
        [Tooltip("Opcional: nuevo lugar de los paneles cuando la práctica mueve a la persona.")]
        [SerializeField] private Transform panelSpotAfter;

        public bool IsDone { get; private set; }
        public Transform PanelSpotAfter => panelSpotAfter;

        /// <summary>Deja los objetos a la vista, pero sin poder usarlos hasta que llegue su turno.</summary>
        public void Prepare() => SetTurn(false);

        public void Begin()
        {
            IsDone = false;
            SetTurn(true);
            OnBegin();
            ShowGuide(NormalSpeed);
        }

        public void End()
        {
            StopGuide();
            OnEnd();
            SetTurn(false);
        }

        public void ShowGuide(float slowness)
        {
            if (guide != null) guide.Play(slowness);
        }

        protected void StopGuide()
        {
            if (guide != null) guide.Stop();
        }

        protected void Complete()
        {
            if (IsDone) return;
            IsDone = true;
            StopGuide();
        }

        protected abstract void OnBegin();
        protected virtual void OnEnd() { }
        /// <summary>Habilita y resalta el objeto de la práctica, o lo bloquea.</summary>
        protected virtual void SetUsable(bool usable) { }

        private void SetTurn(bool active)
        {
            foreach (GameObject aid in aids) aid.SetActive(active);
            foreach (GameObject item in removed) item.SetActive(!active);
            SetUsable(active);
        }
    }
}
