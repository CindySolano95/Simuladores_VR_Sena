using System;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Superficie que se limpia pasando una herramienta. Solo trabaja mientras hay contacto.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class RubSurface : MonoBehaviour
    {
        [SerializeField] private ToolItem[] tools = Array.Empty<ToolItem>();
        [Tooltip("Metros de recorrido necesarios para terminar.")]
        [SerializeField, Min(0.05f)] private float requiredDistance = 1f;
        [Tooltip("Suciedad que desaparece a medida que se limpia.")]
        [SerializeField] private GameObject[] dirt = Array.Empty<GameObject>();

        private ToolItem _lastTool;
        private Vector3 _lastPosition;
        private float _lastStep;
        private float _travelled;

        public event Action<RubSurface> Cleaned;

        public bool IsClean { get; private set; }
        public float RequiredDistance => requiredDistance;

        public bool Accepts(ToolItem tool) => Array.IndexOf(tools, tool) >= 0;

        private void OnTriggerStay(Collider other)
        {
            if (IsClean || other.attachedRigidbody == null) return;
            if (!other.attachedRigidbody.TryGetComponent(out ToolItem tool) || !tool.IsHeld || !Accepts(tool)) return;
            // Una herramienta con varios colisionadores cuenta una sola vez por paso de física.
            if (tool == _lastTool && Mathf.Approximately(_lastStep, Time.fixedTime)) return;

            Vector3 position = tool.Tip.position;
            bool continuous = tool == _lastTool && Time.fixedTime - _lastStep < 0.1f;
            float moved = continuous ? Vector3.Distance(position, _lastPosition) : 0f;
            _lastTool = tool;
            _lastPosition = position;
            _lastStep = Time.fixedTime;
            if (moved > 0.0005f) Rub(Mathf.Min(moved, 0.1f));
        }

        public void Rub(float distance)
        {
            if (IsClean) return;
            _travelled += distance;
            float progress = Mathf.Clamp01(_travelled / requiredDistance);
            int hidden = Mathf.FloorToInt(progress * dirt.Length);
            for (int i = 0; i < hidden; i++) dirt[i].SetActive(false);
            if (progress < 1f) return;
            IsClean = true;
            Cleaned?.Invoke(this);
        }
    }
}
