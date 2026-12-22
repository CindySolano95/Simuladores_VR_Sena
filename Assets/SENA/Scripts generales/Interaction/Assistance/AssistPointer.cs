using System;
using Autohand;
using Sena.Core;
using Sena.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sena.Interaction
{
    /// <summary>
    /// Rayo de una mano para el modo de asistencia. Solo trabaja mientras una tarea con asistencia está en curso;
    /// el resto del tiempo queda apagado y no consume nada.
    /// </summary>
    public sealed class AssistPointer : MonoBehaviour
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[64];

        [Tooltip("Puntero de los paneles de esa misma mano: comparten el origen del rayo.")]
        [SerializeField] private HandCanvasPointer panels;
        [SerializeField] private bool leftHand;
        [SerializeField] private TaskController[] tasks = Array.Empty<TaskController>();
        [SerializeField, Min(0.1f)] private float reach = 4f;
        [Tooltip("Grosor del rayo: perdona el temblor de la mano.")]
        [SerializeField, Min(0.001f)] private float radius = 0.03f;
        [SerializeField] private LayerMask layers = ~0;
        [Tooltip("Opcional: línea visible del rayo.")]
        [SerializeField] private LineRenderer beam;

        private readonly PressOwner<AssistTarget> _press = new PressOwner<AssistTarget>();
        private InputAction _trigger;
        private AssistTarget _pointed;

        private void Awake()
        {
            string hand = leftHand ? "LeftHand" : "RightHand";
            _trigger = new InputAction("Gatillo de asistencia", InputActionType.Button, $"<XRController>{{{hand}}}/trigger");
            // Siempre se lee: si se apagara en cada pausa, el gatillo sostenido parecería recién pulsado.
            _trigger.Enable();
            if (beam != null) beam.enabled = false;
            foreach (TaskController task in tasks) task.RunningChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            foreach (TaskController task in tasks) task.RunningChanged -= Refresh;
            _trigger.Dispose();
        }

        private void OnEnable()
        {
            _press.Forget();
            if (beam != null) beam.enabled = true;
        }

        private void OnDisable()
        {
            if (beam != null) beam.enabled = false;
            Point(null);
        }

        private void Refresh() => enabled = Array.Exists(tasks, t => t.IsRunning && t.AssistanceOn);

        private void Update()
        {
            // Si hay un botón en el rayo, el gatillo es solo del botón: uno solo no debe hacer dos cosas.
            Point(panels.currTarget == null ? FindTarget() : null);
            AssistTarget working = _press.Track(_pointed, _trigger.IsPressed());
            // Un gesto completo pide soltar el gatillo: si su destino vuelve a responder (escoger y deshacer),
            // seguir sosteniendo no puede repetirlo.
            if (working != null && working.Hold(Time.deltaTime)) _press.Forget();
        }

        /// <summary>El destino disponible más cercano; lo que haya delante no lo tapa.</summary>
        private AssistTarget FindTarget()
        {
            Transform origin = panels.transform;
            int count = Physics.SphereCastNonAlloc(origin.position, radius, origin.forward, Hits, reach, layers, QueryTriggerInteraction.Collide);
            AssistTarget nearest = null;
            float distance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (Hits[i].distance >= distance || !Hits[i].collider.TryGetComponent(out AssistTarget target) || !target.IsAvailable) continue;
                nearest = target;
                distance = Hits[i].distance;
            }
            return nearest;
        }

        private void Point(AssistTarget target)
        {
            if (target == _pointed) return;
            if (_pointed != null) _pointed.ShowPointed(false);
            _pointed = target;
            if (_pointed != null) _pointed.ShowPointed(true);
        }
    }
}
