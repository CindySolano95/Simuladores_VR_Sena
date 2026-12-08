using Sena.Runtime;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Al apuntar a un botón suena un clic suave y vibra el control, además del borde iluminado.</summary>
    public sealed class HoverFeedback : MonoBehaviour
    {
        [SerializeField] private PlayerRig player;
        [SerializeField] private AudioSource audioSource;

        private void OnEnable() => SafeButton.Hovered += OnHovered;
        private void OnDisable() => SafeButton.Hovered -= OnHovered;

        private void OnHovered()
        {
            audioSource.Play();
            player.Vibrate(0.04f, 0.25f);
        }
    }
}
