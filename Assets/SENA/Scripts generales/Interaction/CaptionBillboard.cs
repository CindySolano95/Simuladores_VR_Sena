using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Rótulo que mira a la persona. Solo está activo mientras el objeto está en la mano.</summary>
    public sealed class CaptionBillboard : MonoBehaviour
    {
        [SerializeField] private float height = 0.14f;

        private Transform _camera;

        private void OnEnable()
        {
            Camera main = Camera.main;
            _camera = main != null ? main.transform : null;
        }

        private void LateUpdate()
        {
            if (_camera == null) return;
            transform.position = transform.parent.position + Vector3.up * height;
            transform.rotation = Quaternion.LookRotation(transform.position - _camera.position);
        }
    }
}
