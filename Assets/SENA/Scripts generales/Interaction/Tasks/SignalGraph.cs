using UnityEngine;
using UnityEngine.UI;

namespace Sena.Interaction
{
    /// <summary>Línea de señal que se dibuja de izquierda a derecha.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SignalGraph : MaskableGraphic
    {
        [SerializeField, Min(2)] private int samples = 40;
        [SerializeField, Min(1f)] private float thickness = 6f;

        private float[] _values;
        private int _used;

        public int Count => samples;

        public void Clear()
        {
            _used = 0;
            SetVerticesDirty();
        }

        public void Set(int index, float value)
        {
            _values ??= new float[samples];
            _values[index] = value;
            _used = index + 1;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for (int i = 1; i < _used; i++) AddSegment(mesh, Point(i - 1), Point(i));
        }

        private Vector2 Point(int index)
        {
            Rect area = rectTransform.rect;
            return new Vector2(area.xMin + area.width * index / (samples - 1f), area.yMin + area.height * Mathf.Clamp01(_values[index]));
        }

        private void AddSegment(VertexHelper mesh, Vector2 from, Vector2 to)
        {
            Vector2 along = (to - from).normalized * (thickness / 2f);
            var side = new Vector2(-along.y, along.x);
            // Cada tramo se alarga un poco para que las uniones no queden abiertas.
            from -= along;
            to += along;
            int start = mesh.currentVertCount;
            mesh.AddVert(from - side, color, Vector2.zero);
            mesh.AddVert(from + side, color, Vector2.zero);
            mesh.AddVert(to + side, color, Vector2.zero);
            mesh.AddVert(to - side, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start + 2, start + 3, start);
        }
    }
}
