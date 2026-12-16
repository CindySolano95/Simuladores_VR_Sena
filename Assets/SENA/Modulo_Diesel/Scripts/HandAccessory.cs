using Autohand;
using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>
    /// Accesorio que la persona trae puesto, como un reloj. Sigue a su mano hasta que la otra lo toma;
    /// desde ese momento es un objeto normal.
    /// </summary>
    [RequireComponent(typeof(GripPoint))]
    public sealed class HandAccessory : MonoBehaviour
    {
        [SerializeField] private Hand wearer;
        [SerializeField] private Vector3 offset;
        [Tooltip("Modelo sin física que se ve en la mano.")]
        [SerializeField] private GameObject wornVisual;
        [Tooltip("Objeto que aparece en la mano que lo retira. Empieza inactivo.")]
        [SerializeField] private ToolItem item;

        private GripPoint _grip;

        public ToolItem Item => item;

        private void Awake()
        {
            _grip = GetComponent<GripPoint>();
            _grip.Gripped += TakeOff;
        }

        private void OnDestroy() => _grip.Gripped -= TakeOff;

        private void LateUpdate() =>
            transform.SetPositionAndRotation(wearer.transform.TransformPoint(offset), wearer.transform.rotation);

        private void TakeOff(Hand hand)
        {
            wornVisual.SetActive(false);
            enabled = false;
            _grip.enabled = false;
            // Al activarse, el objeto guarda su lugar en la mesa: allí vuelve si lo sueltan en otra parte.
            item.gameObject.SetActive(true);
            hand.CreateGrabConnection(item.GetComponent<Grabbable>(), hand.transform.position, hand.transform.rotation,
                hand.palmTransform.position, item.transform.rotation, true);
        }
    }
}
