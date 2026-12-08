using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sena.Runtime
{
    /// <summary>Hace palpitar una imagen para llamar la atención. Solo trabaja mientras está visible.</summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class PulseGraphic : MonoBehaviour
    {
        [SerializeField] private float speed = 1.2f;
        [SerializeField, Range(0f, 1f)] private float lowest = 0.35f;
        [SerializeField] private float growth = 0.12f;

        private void OnEnable() => StartCoroutine(Pulse());

        private IEnumerator Pulse()
        {
            var graphic = GetComponent<Graphic>();
            while (true)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(Time.unscaledTime * speed, 1f));
                graphic.canvasRenderer.SetAlpha(Mathf.Lerp(lowest, 1f, t));
                transform.localScale = Vector3.one * (1f + growth * t);
                yield return null;
            }
        }
    }
}
