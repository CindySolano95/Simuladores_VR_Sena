using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>Nombre que se lee sobre un objeto mientras nadie lo sostiene. En la mano lo reemplaza el rótulo del objeto.</summary>
    public sealed class NamePlate : MonoBehaviour
    {
        [SerializeField] private ToolItem item;

        private void Awake()
        {
            item.Grabbed += OnGrabbed;
            item.Released += OnReleased;
        }

        private void OnDestroy()
        {
            item.Grabbed -= OnGrabbed;
            item.Released -= OnReleased;
        }

        private void OnGrabbed(ToolItem _) => gameObject.SetActive(false);

        private void OnReleased(ToolItem _) => gameObject.SetActive(true);
    }
}
