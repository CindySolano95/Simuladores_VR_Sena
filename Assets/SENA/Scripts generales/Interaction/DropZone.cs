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
        private ToolItem[] Occupied => _placed ??= new ToolItem[slots.Length];

        private void Awake() => RefreshSilhouette();

        public bool Contains(ToolItem item) => Array.IndexOf(Occupied, item) >= 0;

        public IEnumerable<ToolItem> Items()
        {
            foreach (ToolItem item in Occupied)
                if (item != null) yield return item;
        }

        public bool CanTake(ToolItem item) =>
            isActiveAndEnabled && open && Count < slots.Length && (accepts.Length == 0 || Array.IndexOf(accepts, item) >= 0);

        internal bool TryTake(ToolItem item, out Transform slot)
        {
            slot = null;
            if (!CanTake(item)) return false;
            int index = Array.IndexOf(Occupied, null);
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

        private void RefreshSilhouette()
        {
            if (silhouette != null) silhouette.SetActive(open && Count == 0);
        }
    }
}
