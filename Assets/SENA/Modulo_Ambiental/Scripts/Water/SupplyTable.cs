using System;
using System.Collections.Generic;
using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>
    /// Mesa de reposición: pone a mano lo que faltó en la maleta, lo ilumina y suena. Cuenta como tomado al agarrarlo o al
    /// escogerlo con el rayo de la asistencia. Avisa una vez cuando ya se tomó todo lo ofrecido.
    /// </summary>
    public sealed class SupplyTable : MonoBehaviour
    {
        [SerializeField] private Transform[] slots = Array.Empty<Transform>();
        [Tooltip("Opcional: el sonido que acompaña la luz. Sin él, el aviso igual se ve.")]
        [SerializeField] private AudioSource chime;
        [Tooltip("Opcional: con la asistencia, escoger con el rayo también cuenta como tomarlo.")]
        [SerializeField] private AssistedCarry carry;

        private readonly List<ToolItem> _waiting = new List<ToolItem>();
        private Transform[] _rests = Array.Empty<Transform>();

        public event Action Taken;

        public bool IsWaiting => _waiting.Count > 0;

        /// <summary>Un apoyo por espacio: sube lo justo para que cada objeto quede sobre la mesa.</summary>
        private void Awake()
        {
            _rests = new Transform[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                _rests[i] = new GameObject("Apoyo").transform;
                _rests[i].SetParent(slots[i], false);
            }
        }

        private void OnEnable()
        {
            if (carry != null) carry.ChosenChanged += OnChosen;
        }

        private void OnDisable()
        {
            if (carry != null) carry.ChosenChanged -= OnChosen;
            Clear();
        }

        public void Offer(IReadOnlyList<ToolItem> items)
        {
            for (int i = 0; i < items.Count; i++)
            {
                ToolItem item = items[i];
                item.gameObject.SetActive(true);
                Transform rest = _rests[Mathf.Min(i, _rests.Length - 1)];
                rest.localPosition = Vector3.up * RestHeight(item.transform) / rest.parent.lossyScale.y;
                item.SetHome(rest);
                item.GoHome();
                Glow(item, true);
                item.Grabbed += OnGrabbed;
                _waiting.Add(item);
            }
            if (items.Count > 0 && chime != null) chime.Play();
        }

        /// <summary>Deja de esperar sin avisar, como al terminar la tarea.</summary>
        public void Clear()
        {
            foreach (ToolItem item in _waiting.ToArray()) Release(item);
        }

        private void OnGrabbed(ToolItem item) => Take(item);

        private void OnChosen(ToolItem item)
        {
            if (item != null) Take(item);
        }

        private void Take(ToolItem item)
        {
            if (!_waiting.Contains(item)) return;
            Release(item);
            if (_waiting.Count == 0) Taken?.Invoke();
        }

        private void Release(ToolItem item)
        {
            item.Grabbed -= OnGrabbed;
            Glow(item, false);
            _waiting.Remove(item);
        }

        /// <summary>Cuánto sube el centro del objeto sobre el punto de la mesa para quedar apoyado y no hundido.</summary>
        public static float RestHeight(Transform item) =>
            item.TryGetComponent(out BoxCollider box) ? (box.size.y / 2f - box.center.y) * item.lossyScale.y : 0f;

        private static void Glow(ToolItem item, bool on)
        {
            if (item.TryGetComponent(out Highlighter highlighter)) highlighter.Show(on);
        }
    }
}
