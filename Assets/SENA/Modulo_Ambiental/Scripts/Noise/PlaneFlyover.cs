using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>
    /// El avión del diseñador cruza el cielo frente a la persona, de izquierda a derecha, y su sonido lo acompaña.
    /// Solo aparece cuando es la interferencia (D9 del plan): el resto del tiempo está oculto.
    /// </summary>
    public sealed class PlaneFlyover : TimedInterference
    {
        [Tooltip("El avión del diseñador. Se mueve, no se modifica.")]
        [SerializeField] private Transform plane;
        [Tooltip("Inicio y fin del vuelo, en el mundo.")]
        [SerializeField] private Vector3 from;
        [SerializeField] private Vector3 to;
        [Tooltip("Hacia dónde apunta la nariz del avión en su posición original, en el plano del piso.")]
        [SerializeField] private Vector3 originalHeading = Vector3.right;
        [Tooltip("Fuente del sonido: vuela con el avión.")]
        [SerializeField] private Transform soundSource;

        private Quaternion _originalRotation;
        private bool _captured;

        protected override void OnIdle()
        {
            Capture();
            if (plane != null) plane.gameObject.SetActive(false);
        }

        protected override void OnPlay()
        {
            Capture();
            Vector3 heading = Vector3.ProjectOnPlane(to - from, Vector3.up);
            float turn = Vector3.SignedAngle(Vector3.ProjectOnPlane(originalHeading, Vector3.up), heading, Vector3.up);
            plane.rotation = Quaternion.AngleAxis(turn, Vector3.up) * _originalRotation;
            plane.gameObject.SetActive(true);
        }

        protected override void Animate(float progress)
        {
            Vector3 position = Vector3.Lerp(from, to, progress);
            plane.position = position;
            if (soundSource != null) soundSource.position = position;
        }

        private void Capture()
        {
            if (_captured || plane == null) return;
            _captured = true;
            _originalRotation = plane.rotation;
        }
    }
}
