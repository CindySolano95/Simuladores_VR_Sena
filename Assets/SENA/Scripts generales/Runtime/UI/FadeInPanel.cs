using System.Collections;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Al mostrarse, el panel aparece suavemente.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class FadeInPanel : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float seconds = 0.35f;

        private CanvasGroup _group;

        private void Awake() => _group = GetComponent<CanvasGroup>();
        private void OnEnable() => StartCoroutine(Appear());

        private IEnumerator Appear()
        {
            for (float time = 0f; time < seconds; time += Time.unscaledDeltaTime)
            {
                _group.alpha = time / seconds;
                yield return null;
            }
            _group.alpha = 1f;
        }
    }
}
