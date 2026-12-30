using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>
    /// Verter sin inclinar: con la asistencia, se escoge lo que vierte con <see cref="AssistedCarry"/>, se señala la abertura
    /// y se sostiene el gatillo. Mientras se sostiene, vierte lo mismo que inclinado sobre ella; al soltar, deja de verter.
    /// Si la tarea lo detiene (se pasó de la ración), no sigue hasta volver a apretar, como al soltarlo de la mano.
    /// El destino del rayo es fijo: no cuelga de lo que se agarra, para no sumarle un collider.
    /// </summary>
    public sealed class AssistedPour : MonoBehaviour
    {
        [SerializeField] private AssistedCarry carry;
        [SerializeField] private PourSpout spout;
        [SerializeField] private PourTarget into;
        [SerializeField] private AssistedHold hold;
        [Tooltip("Opcional: el recipiente que recibe solo responde puesto en esta zona, como el balde en el plato de la báscula.")]
        [SerializeField] private DropZone onlyIn;

        private ToolItem _receiver;
        private bool _stopped;

        private void OnEnable()
        {
            _receiver = into.GetComponentInParent<ToolItem>();
            carry.ChosenChanged += Refresh;
            hold.Pressed += OnPressed;
            hold.Held += OnHeld;
            hold.Released += OnReleased;
            spout.Ended += OnEnded;
            if (onlyIn != null)
            {
                onlyIn.Placed += OnZoneChanged;
                onlyIn.Removed += OnZoneChanged;
            }
            Refresh(carry.Chosen);
        }

        private void OnDisable()
        {
            carry.ChosenChanged -= Refresh;
            hold.Pressed -= OnPressed;
            hold.Held -= OnHeld;
            hold.Released -= OnReleased;
            spout.Ended -= OnEnded;
            if (onlyIn != null)
            {
                onlyIn.Placed -= OnZoneChanged;
                onlyIn.Removed -= OnZoneChanged;
            }
            hold.Target.enabled = false;
        }

        private bool Ready => carry.Chosen != null && carry.Chosen == spout.Item && spout.gameObject.activeInHierarchy &&
                              (onlyIn == null || _receiver == null || onlyIn.Contains(_receiver));

        private void OnZoneChanged(DropZone zone, ToolItem item) => Refresh(carry.Chosen);

        // Solo con lo que vierte escogido: sin él, la abertura no responde al rayo.
        private void Refresh(ToolItem chosen)
        {
            hold.Target.enabled = Ready;
            if (!hold.Target.enabled) hold.Release();
        }

        private void OnPressed(AssistedHold _) => _stopped = false;

        private void OnHeld(AssistedHold _, float seconds)
        {
            if (_stopped || !Ready) return;
            spout.Assist(into, seconds);
        }

        private void OnReleased(AssistedHold _)
        {
            if (spout.IsPouring) spout.Stop();
        }

        // Lo detuvo la tarea mientras se sostenía.
        private void OnEnded(PourSpout _)
        {
            if (hold.IsHeld) _stopped = true;
        }
    }
}
