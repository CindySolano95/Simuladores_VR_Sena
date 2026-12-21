using System;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>
    /// Gesto que, con el modo de asistencia, se completa señalándolo con el rayo y sosteniendo el gatillo.
    /// La tarea conecta <see cref="Completed"/> o <see cref="Worked"/> con la misma acción del gesto normal,
    /// para que los intentos y la valoración sean iguales.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class AssistTarget : MonoBehaviour
    {
        [SerializeField] private TaskController task;
        [Tooltip("Cuánto se sostiene el gatillo. Debe durar lo mismo que el gesto normal, para no dar ventaja.")]
        [SerializeField, Min(0.1f)] private float seconds = 2f;
        [Tooltip("Opcional: contorno que aparece mientras se señala.")]
        [SerializeField] private Highlighter highlight;

        /// <summary>El gesto quedó completo.</summary>
        public event Action<AssistTarget> Completed;
        /// <summary>Fracción del gesto que se acaba de hacer, para los que avanzan de a poco, como limpiar.</summary>
        public event Action<AssistTarget, float> Worked;

        public float Seconds => seconds;
        /// <summary>De 0 a 1. Se conserva al soltar el gatillo: no hay que empezar de nuevo.</summary>
        public float Progress { get; private set; }
        public bool IsComplete => Progress >= 1f;
        public bool IsAvailable => !IsComplete && isActiveAndEnabled && task != null && task.IsRunning && task.AssistanceOn;

        public void Hold(float deltaSeconds)
        {
            if (IsComplete) return;
            float before = Progress;
            Progress = Mathf.Min(1f, before + deltaSeconds / seconds);
            Worked?.Invoke(this, Progress - before);
            if (IsComplete) Completed?.Invoke(this);
        }

        /// <summary>Deja el gesto listo para repetirse.</summary>
        public void Restart() => Progress = 0f;

        public void ShowPointed(bool pointed)
        {
            if (highlight != null) highlight.Show(pointed);
        }
    }
}
