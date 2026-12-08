using System.Collections;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Funde la vista a negro con una superficie pegada a la cámara.</summary>
    public sealed class ScreenFader : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Renderer cover;
        [SerializeField, Min(0.05f)] private float seconds = 0.4f;

        private MaterialPropertyBlock _block;
        private float _alpha;

        public void SetBlack() => Apply(1f);
        public IEnumerator FadeOut() => FadeTo(1f, seconds);
        
        /// <param name="duration">Cero: la duración normal.</param>
        public IEnumerator FadeIn(float duration = 0f) => FadeTo(0f, duration > 0f ? duration : seconds);

        private IEnumerator FadeTo(float target, float duration)
        {
            while (!Mathf.Approximately(_alpha, target))
            {
                Apply(Mathf.MoveTowards(_alpha, target, Time.unscaledDeltaTime / duration));
                yield return null;
            }
        }

        private void Apply(float alpha)
        {
            _alpha = alpha;
            _block ??= new MaterialPropertyBlock();
            _block.SetColor(BaseColor, new Color(0f, 0f, 0f, alpha));
            cover.SetPropertyBlock(_block);
            cover.enabled = alpha > 0f;
        }
    }
}
