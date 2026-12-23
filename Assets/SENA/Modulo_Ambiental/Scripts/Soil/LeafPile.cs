using System;
using System.Collections;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>
    /// Montón de hojas secas sobre el punto donde se perfora. Al pasarle la mano se aparta hacia afuera y deja ver la tierra.
    /// Solo responde con su tarea en curso.
    /// </summary>
    [RequireComponent(typeof(TouchTarget))]
    public sealed class LeafPile : MonoBehaviour
    {
        [Tooltip("Las hojas que se mueven. El disparador queda quieto y se apaga al apartarlas.")]
        [SerializeField] private Transform visual;
        [Tooltip("Hacia dónde y cuánto se apartan, en metros del mundo.")]
        [SerializeField] private Vector3 sweep = new Vector3(0f, 0f, 0.4f);
        [SerializeField, Min(0.05f)] private float seconds = 0.35f;
        [Tooltip("Opcional: el ruido de las hojas al apartarlas.")]
        [SerializeField] private AudioSource rustle;

        private TouchTarget _touch;
        private TaskController _task;

        public bool IsSwept { get; private set; }
        public event Action<LeafPile> Swept;

        private void Awake()
        {
            _touch = GetComponent<TouchTarget>();
            _task = GetComponentInParent<TaskController>(true);
            _touch.Touched += Sweep;
        }

        private void OnDestroy() => _touch.Touched -= Sweep;

        public void Sweep()
        {
            if (IsSwept || (_task != null && !_task.IsRunning)) return;
            IsSwept = true;
            GetComponent<Collider>().enabled = false;
            if (rustle != null) rustle.Play();
            if (isActiveAndEnabled) StartCoroutine(Slide());
            else visual.position += sweep;
            Swept?.Invoke(this);
        }

        private IEnumerator Slide()
        {
            Vector3 from = visual.position, to = from + sweep;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                visual.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            visual.position = to;
        }
    }
}
