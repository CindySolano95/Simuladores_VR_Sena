using System;
using System.Collections;
using Sena.Interaction;
using TMPro;
using UnityEngine;

namespace Sena.Modulo.Agro
{
    /// <summary>
    /// Cinta métrica que sale mientras la persona la sostiene y apunta con la mano hacia el cafeto. No mide por su cuenta:
    /// avisa cuánto tiempo se apuntó y la tarea le dice cuánto mostrar. Solo revisa la mano mientras la cinta está en ella.
    /// </summary>
    [RequireComponent(typeof(ToolItem))]
    public sealed class MeasuringTape : MonoBehaviour
    {
        [Tooltip("Donde se ancla la cinta: el pie del cafeto.")]
        [SerializeField] private Transform anchor;
        [Tooltip("Donde termina la cinta anclada: el punto de siembra, a la distancia de siembra del cafeto.")]
        [SerializeField] private Transform mark;
        [SerializeField] private LineRenderer line;
        [Tooltip("Lo que marca la cinta.")]
        [SerializeField] private TMP_Text reading;
        [Tooltip("Grados entre los dedos y la dirección al cafeto que todavía cuentan como apuntarle.")]
        [SerializeField, Range(10f, 80f)] private float aim = 45f;

        private ToolItem _item;
        private float _fraction;
        private float _meters;
        private bool _anchored;

        /// <summary>Segundos que se apuntó al cafeto en este cuadro.</summary>
        public event Action<float> Pulled;

        private void Awake()
        {
            _item = GetComponent<ToolItem>();
            _item.Grabbed += OnGrabbed;
            _item.Released += OnReleased;
            Show(0f, 0f, false);
        }

        private void OnDestroy()
        {
            _item.Grabbed -= OnGrabbed;
            _item.Released -= OnReleased;
        }

        /// <summary>Lo que se ve: la parte del camino al cafeto que ya salió y su medida. Anclada, va del cafeto al punto de siembra.</summary>
        public void Show(float fraction, float meters, bool anchored)
        {
            (_fraction, _meters, _anchored) = (Mathf.Clamp01(fraction), meters, anchored);
            Draw();
        }

        private void OnGrabbed(ToolItem item)
        {
            StopAllCoroutines();
            if (!_anchored) StartCoroutine(Follow());
        }

        private void OnReleased(ToolItem item)
        {
            StopAllCoroutines();
            Draw();
        }

        private IEnumerator Follow()
        {
            while (_item.IsHeld && !_anchored)
            {
                if (IsAimed()) Pulled?.Invoke(Time.deltaTime);
                Draw();
                yield return null;
            }
        }

        private bool IsAimed()
        {
            Transform hand = _item.HoldingHand != null ? _item.HoldingHand.transform : null;
            if (hand == null) return false;
            Vector3 toAnchor = anchor.position - _item.Tip.position;
            return Vector3.Angle(hand.forward, toAnchor) <= aim;
        }

        private void Draw()
        {
            if (line == null) return;
            if (_anchored)
            {
                line.enabled = true;
                line.SetPosition(0, anchor.position);
                line.SetPosition(1, mark.position);
            }
            else
            {
                line.enabled = _fraction > 0f;
                Vector3 start = _item.Tip.position;
                line.SetPosition(0, start);
                line.SetPosition(1, Vector3.Lerp(start, anchor.position, _fraction));
            }
            if (reading == null) return;
            reading.gameObject.SetActive(_meters > 0f);
            reading.text = $"{_meters:0.00} m";
        }
    }
}
