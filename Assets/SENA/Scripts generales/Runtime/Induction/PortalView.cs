using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sena.Runtime
{
    /// <summary>Portal de un módulo: abierto, completado o próximamente.</summary>
    public sealed class PortalView : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        [SerializeField] private Renderer window;
        [SerializeField] private Renderer frame;
        [SerializeField] private GameObject glow;
        [SerializeField] private CanvasGroup labels;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private Image badge;
        [SerializeField] private TextMeshProUGUI badgeText;
        [SerializeField] private GameObject check;
        [SerializeField] private Sprite openBadge;
        [SerializeField] private Sprite completedBadge;
        [SerializeField] private Sprite pendingBadge;
        [SerializeField, Range(0f, 1f)] private float pendingOpacity = 0.35f;
        [SerializeField, Range(0f, 1f)] private float pendingLabelOpacity = 0.75f;

        public void Show(PortalDefinition portal, bool isNext)
        {
            bool completed = VisitSession.IsCompleted(portal.code);
            bool solid = completed || portal.IsAvailable;
            float opacity = solid ? 1f : pendingOpacity;

            title.text = portal.title;
            badge.sprite = completed ? completedBadge : portal.IsAvailable ? openBadge : pendingBadge;
            badgeText.text = completed ? "Completado" : portal.IsAvailable ? "Disponible" : "Próximamente";
            check.SetActive(completed);
            labels.alpha = solid ? 1f : pendingLabelOpacity;
            glow.SetActive(isNext);

            bool hasView = solid && portal.preview != null;
            Paint(window, hasView ? Color.white : portal.color, opacity, hasView ? portal.preview : null);
            Paint(frame, solid ? portal.color : Color.white, opacity, null);
        }

        private static void Paint(Renderer target, Color color, float opacity, Texture texture)
        {
            var block = new MaterialPropertyBlock();
            color.a = opacity;
            block.SetColor(BaseColor, color);
            if (texture != null) block.SetTexture(BaseMap, texture);
            target.SetPropertyBlock(block);
        }
    }
}
