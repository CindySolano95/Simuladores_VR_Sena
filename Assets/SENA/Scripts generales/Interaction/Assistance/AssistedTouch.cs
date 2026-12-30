using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>
    /// Tocar sin acercar la mano: con la asistencia, completar el gesto sobre la marca vale como tocarla. Entra por
    /// <see cref="TouchTarget.Touch"/>, el mismo camino del toque, así que la tarea lo valora igual. Responde solo mientras
    /// la marca se puede tocar.
    /// </summary>
    public sealed class AssistedTouch : MonoBehaviour
    {
        [SerializeField] private AssistTarget target;
        [SerializeField] private TouchTarget touch;

        private Collider _area;

        private void Awake()
        {
            _area = touch.GetComponent<Collider>();
            target.Completed += OnCompleted;
        }

        private void OnDestroy()
        {
            if (target != null) target.Completed -= OnCompleted;
        }

        private void OnCompleted(AssistTarget completed)
        {
            completed.Restart();
            if (_area == null || (_area.enabled && touch.isActiveAndEnabled)) touch.Touch();
        }
    }
}
