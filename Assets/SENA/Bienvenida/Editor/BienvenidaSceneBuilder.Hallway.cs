using Sena.EditorTools;
using Sena.Runtime;
using TMPro;
using UnityEngine;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.UiKit;

namespace Sena.Bienvenida.Editor
{
    /// <summary>Pasillo: portales en un arco de 150°, todos mirando a la persona.</summary>
    public static partial class BienvenidaSceneBuilder
    {
        private const float ArcDegrees = 150f;
        private const float ArcRadius = 4.2f;
        private const float PortalWidth = 1.5f;
        private const float PortalHeight = 2.4f;
        private const float Border = 0.07f;
        private const float LabelScale = 0.0026f;

        private static PortalView[] BuildPortals(Transform parent, int count)
        {
            var portals = new PortalView[count];
            for (int i = 0; i < count; i++)
            {
                float angle = -ArcDegrees / 2f + i * ArcDegrees / (count - 1);
                Transform portal = Node(parent, $"Portal {i + 1}", Quaternion.Euler(0f, angle, 0f) * Vector3.forward * ArcRadius, new Vector3(0f, angle, 0f));
                portals[i] = BuildPortal(portal);
            }
            return portals;
        }

        private static PortalView BuildPortal(Transform root)
        {
            const string unlit = "Universal Render Pipeline/Unlit";
            Mesh arch = BienvenidaMeshes.Arch("Arco", PortalWidth, PortalHeight);
            Mesh border = BienvenidaMeshes.Arch("Arco_Marco", PortalWidth + Border * 2f, PortalHeight + Border);
            Mesh halo = BienvenidaMeshes.Arch("Arco_Brillo", PortalWidth + Border * 5f, PortalHeight + Border * 2.5f);

            PortalView view = root.gameObject.AddComponent<PortalView>();
            // Cada capa se dibuja sobre la anterior, sin depender de la distancia, y todas antes que los textos.
            Set(view, "glow", Piece(root, "Brillo", halo, 0.04f, -3, Mat("Portal_Brillo", unlit, new Color(0.31f, 0.9f, 0.98f, 0.45f), true)).gameObject);
            Set(view, "frame", Piece(root, "Marco", border, 0.02f, -2, Mat("Portal_Marco", unlit, UnityEngine.Color.white, true)));
            Set(view, "window", Piece(root, "Ventana", arch, 0f, -1, Mat("Portal_Ventana", unlit, UnityEngine.Color.white, true)));

            RectTransform labels = Canvas(root, "Rotulos", new Vector3(0f, PortalHeight / 2f, -0.05f), new Vector2(620, PortalHeight / LabelScale), default, LabelScale, false);
            Set(view, "labels", labels.gameObject.AddComponent<CanvasGroup>());
            Vector2 top = Vector2.up * labels.sizeDelta.y / 2f;
            Set(view, "badge", Panel(labels, "PA_insignia_turno_9s", top, new Vector2(340, 76)));
            Set(view, "badgeText", Label(labels, "Próximamente", top, new Vector2(230, 60), 32, TextAlignmentOptions.Center, true));
            Set(view, "check", Icon(labels, "IC_check", top + Vector2.left * 134f, 38).gameObject);
            // El nombre va como letrero sobre el arco: la tarjeta del módulo no lo tapa.
            Vector2 sign = top + Vector2.up * 96f;
            Panel(labels, "CM_pnl_etiqueta_objeto_9s", sign, new Vector2(560, 84));
            Set(view, "title", Label(labels, "Módulo", sign, new Vector2(500, 66), 34, TextAlignmentOptions.Center, true, UiAtlas.Theme.darkText));
            Set(view, "openBadge", UiAtlas.Sprite("PA_insignia_siguiente_9s"));
            Set(view, "completedBadge", UiAtlas.Sprite("PA_insignia_completado_9s"));
            Set(view, "pendingBadge", UiAtlas.Sprite("PA_insignia_turno_9s"));
            return view;
        }

        private static Renderer Piece(Transform parent, string name, Mesh mesh, float depth, int order, Material material)
        {
            Transform node = Node(parent, name, new Vector3(0f, 0f, depth));
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }
    }
}
