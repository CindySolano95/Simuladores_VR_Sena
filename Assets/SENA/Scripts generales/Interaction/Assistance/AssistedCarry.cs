using System;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Un objeto que se puede escoger con el rayo.</summary>
    [Serializable]
    public sealed class AssistedPick
    {
        public ToolItem item;
        public AssistTarget target;
        [Tooltip("Contorno propio que queda encendido mientras está escogido. Aparte del de señalar y del de las pistas, que se apagan solos.")]
        public Highlighter mark;
    }

    /// <summary>Un lugar donde se deja lo escogido.</summary>
    [Serializable]
    public sealed class AssistedDrop
    {
        public DropZone zone;
        public AssistTarget target;
    }

    /// <summary>
    /// Llevar sin agarrar: con la asistencia, se señala un objeto y se sostiene el gatillo para escogerlo,
    /// y luego se señala su destino. Entra por <see cref="ToolItem.TryPlace"/>, el mismo camino que al soltarlo
    /// encima, así que la tarea lo valora igual. Los destinos solo responden mientras hay algo escogido.
    /// </summary>
    public sealed class AssistedCarry : MonoBehaviour
    {
        [SerializeField] private AssistedPick[] items = Array.Empty<AssistedPick>();
        [SerializeField] private AssistedDrop[] zones = Array.Empty<AssistedDrop>();

        public ToolItem Chosen { get; private set; }
        public event Action<ToolItem> ChosenChanged;

        private void OnEnable()
        {
            foreach (AssistedPick pick in items) pick.target.Completed += OnPicked;
            foreach (AssistedDrop drop in zones) drop.target.Completed += OnDropped;
            Choose(null);
        }

        private void OnDisable()
        {
            foreach (AssistedPick pick in items) pick.target.Completed -= OnPicked;
            foreach (AssistedDrop drop in zones) drop.target.Completed -= OnDropped;
            Choose(null);
        }

        private void OnPicked(AssistTarget target)
        {
            target.Restart();
            AssistedPick pick = Array.Find(items, p => p.target == target);
            if (pick.item.CanBeTaken) Choose(pick.item == Chosen ? null : pick.item);
        }

        private void OnDropped(AssistTarget target)
        {
            target.Restart();
            AssistedDrop drop = Array.Find(zones, d => d.target == target);
            ToolItem item = Chosen;
            if (item == null || !drop.zone.CanTake(item)) return;
            item.GoHome();
            item.TryPlace(drop.zone);
            Choose(null);
        }

        private void Choose(ToolItem item)
        {
            Chosen = item;
            foreach (AssistedPick pick in items)
                if (pick.mark != null) pick.mark.Show(item != null && pick.item == item);
            foreach (AssistedDrop drop in zones) drop.target.enabled = item != null;
            ChosenChanged?.Invoke(item);
        }
    }
}
