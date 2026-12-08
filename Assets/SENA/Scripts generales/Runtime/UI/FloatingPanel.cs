using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Panel frente a la persona, a la altura de sus ojos y por encima de la mesa.</summary>
    public abstract class FloatingPanel : MonoBehaviour
    {
        [SerializeField] private GameObject root;

        [Tooltip("Cuánto sube el centro del panel respecto a los ojos.")]
        [SerializeField] private float aboveEyes = 0.05f;
        [Tooltip("Límites de la altura, para que nunca quede contra la mesa ni demasiado arriba.")]
        [SerializeField] private float lowestHeight = 1.2f;
        [SerializeField] private float highestHeight = 1.75f;

        public bool IsVisible => root.activeSelf;

        public void Hide() => root.SetActive(false);
        protected void Reveal() => root.SetActive(true);

        /// <summary>El punto marca el lugar sobre el piso; la altura sigue los ojos, para leer sentado o de pie.</summary>
        public void MoveTo(Transform spot, float eyeHeight)
        {
            Vector3 height = Vector3.up * Mathf.Clamp(eyeHeight + aboveEyes, lowestHeight, highestHeight);
            transform.SetPositionAndRotation(spot.position + height, spot.rotation);
        }
    }
}
