using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Lugar donde se dejan objetos. Los acomoda en sus espacios y avisa quién entra o sale.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class DropZone : MonoBehaviour
    {
        [Tooltip("Vacío: acepta cualquier objeto.")]
        [SerializeField] private ToolItem[] accepts = Array.Empty<ToolItem>();
        [SerializeField] private Transform[] slots = Array.Empty<Transform>();
        [Tooltip("Opcional, uno por espacio: el objeto que va en cada uno. Vacío o sin dueño: lo ocupa el primero que llegue.")]
        [SerializeField] private ToolItem[] slotOwners = Array.Empty<ToolItem>();
        [SerializeField] private bool open = true;
        [Tooltip("El objeto ya no se puede volver a tomar.")]
        [SerializeField] private bool lockOnPlace;
        [Tooltip("Silueta que indica el destino mientras la zona está abierta y vacía.")]
        [SerializeField] private GameObject silhouette;

        private ToolItem[] _placed;

        public event Action<DropZone, ToolItem> Placed;
        public event Action<DropZone, ToolItem> Removed;

        public bool IsOpen
        {
            get => open;
            set
            {
                open = value;
                RefreshSilhouette();
            }
        }

        public int Count { get; private set; }

        /// <summary>
        /// Opcional: una condición que se decide mientras se juega, como «solo la cantina ya registrada». Vacía, la zona
        /// recibe según <see cref="accepts"/>, como siempre.
        /// </summary>
        public Func<ToolItem, bool> Admits { get; set; }
        private ToolItem[] Occupied => _placed ??= new ToolItem[slots.Length];

        private void Awake() => RefreshSilhouette();

        public bool Contains(ToolItem item) => Array.IndexOf(Occupied, item) >= 0;

        public IEnumerable<ToolItem> Items()
        {
            foreach (ToolItem item in Occupied)
                if (item != null) yield return item;
        }

        public bool CanTake(ToolItem item) =>
            isActiveAndEnabled && open && FreeSlot(item) >= 0 && (accepts.Length == 0 || Array.IndexOf(accepts, item) >= 0)
            && (Admits == null || Admits(item));

        internal bool TryTake(ToolItem item, out Transform slot)
        {
            slot = null;
            if (!CanTake(item)) return false;
            int index = FreeSlot(item);
            Occupied[index] = item;
            Count++;
            slot = slots[index];
            return true;
        }

        internal void ConfirmPlaced(ToolItem item)
        {
            if (lockOnPlace) item.SetGrabbable(false);
            RefreshSilhouette();
            Placed?.Invoke(this, item);
        }

        internal void Remove(ToolItem item)
        {
            int index = Array.IndexOf(Occupied, item);
            if (index < 0) return;
            Occupied[index] = null;
            Count--;
            RefreshSilhouette();
            Removed?.Invoke(this, item);
        }

        /// <summary>Su propio espacio si está libre; si no, el primero libre que no tenga dueño. -1 si no hay.</summary>
        private int FreeSlot(ToolItem item)
        {
            int guest = -1;
            for (int i = 0; i < slots.Length; i++)
            {
                if (Occupied[i] != null) continue;
                ToolItem owner = i < slotOwners.Length ? slotOwners[i] : null;
                if (owner == null)
                {
                    if (guest < 0) guest = i;
                }
                else if (owner == item) return i;
            }
            return guest;
        }

        private void RefreshSilhouette()
        {
            if (silhouette != null) silhouette.SetActive(open && Count == 0);
        }
    }
}
