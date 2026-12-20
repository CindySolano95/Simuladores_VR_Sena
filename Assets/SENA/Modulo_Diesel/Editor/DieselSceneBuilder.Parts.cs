using System.Linq;
using Sena.EditorTools;
using Sena.Interaction;
using Sena.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.UiKit;
using Highlighter = Sena.Interaction.Highlighter;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>Piezas que comparten las estaciones: muebles, herramientas, protección, rótulos, cables y planillas.</summary>
    public static partial class DieselSceneBuilder
    {
        // ---------- Modelos ----------

        /// <summary>Modelo fijo con el frente hacia la persona. El giro se cuenta desde esa posición.</summary>
        private static ArtModel Fixed(Transform parent, string id, Vector3 position, float yaw = 0f) =>
            _art.Model(parent, _contract.Find(id), position, new Vector3(0f, 180f + yaw, 0f));

        // Altura del entrepaño donde se deja un objeto en los estantes.
        private const float ShelfTop = 1.05f;

        /// <summary>Mueble fijo con un colisionador de su tamaño, o solo hasta la altura indicada para poder meter la mano en un estante.</summary>
        private static ArtModel Furniture(Transform parent, string id, Vector3 position, float yaw = 0f, float solidHeight = float.MaxValue)
        {
            ArtModel model = Fixed(parent, id, position, yaw);
            Vector3 size = _contract.Find(id).placeholderSize;
            BoxCollider box = model.Node.gameObject.AddComponent<BoxCollider>();
            size.y = Mathf.Min(size.y, solidHeight);
            box.center = Vector3.up * size.y / 2f;
            box.size = size;
            return model;
        }

        /// <summary>Objeto que se toma, apoyado donde se indique. La punta sale del anclaje TIP, si el modelo lo tiene.</summary>
        private static ToolItem Tool(Transform parent, string id, string display, Vector3 rest, float yaw = 0f)
        {
            ModelSpec spec = _contract.Find(id);
            ArtModel model = _art.Model(parent, spec, Vector3.zero);
            return AsTool(model.Node, display, rest, yaw, spec.anchors.Any(a => a.name == "TIP") ? model.Anchor("TIP") : null);
        }

        private static ToolItem AsTool(Transform node, string display, Vector3 rest, float yaw, Transform tip)
        {
            node.name = display;
            ToolItem item = Item(node, display);
            if (tip != null) Set(item, "tip", tip);
            node.localPosition = rest + Vector3.up * 0.002f;
            node.localEulerAngles = new Vector3(0f, yaw, 0f);
            return item;
        }

        private static Vector3 PlaceOf(Transform content, Transform anchor) => content.InverseTransformPoint(anchor.position);

        /// <summary>Tapa de válvulas y sus ocho pernos puestos: el motor completo, como llega al taller.</summary>
        private static void CloseCover(Transform content, ArtModel engine)
        {
            Fixed(content, "tapa_valvulas", PlaceOf(content, engine.Anchor("SLOT_TAPA_VALVULAS")));
            foreach (Transform anchor in Anchors(engine, "SLOT_PERNO_", 8)) Fixed(content, "perno_tapa", PlaceOf(content, anchor) + Vector3.down * ArtFittings.BoltHeadMiddle);
        }

        /// <summary>Pieza del modelo entregado, buscada por su nombre.</summary>
        private static GameObject PartOfModel(ArtModel model, string name) =>
            model.Node.GetComponentsInChildren<Transform>(true).First(t => t.name == name).gameObject;

        private static Transform[] Anchors(ArtModel model, string prefix, int count) =>
            Enumerable.Range(1, count).Select(i => model.Anchor($"{prefix}{i:00}")).ToArray();

        private static Transform PartOf(ToolItem item, string name) =>
            item.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

        /// <summary>Espacio para un objeto cuya punta entra en el anclaje: su +Z va contra el eje Y del anclaje.</summary>
        private static Transform InsertSlot(Transform content, Transform anchor, ToolItem item, string name)
        {
            Quaternion rotation = Quaternion.LookRotation(-anchor.up, Vector3.up);
            Vector3 toTip = item.transform.InverseTransformPoint(item.Tip.position);
            Transform slot = Node(content, name, Vector3.zero);
            slot.SetPositionAndRotation(anchor.position - rotation * toTip, rotation);
            return slot;
        }

        // ---------- Protección ----------

        private static WearableItem Wearable(ToolItem item, GameObject wornVisual, WearPlace place = WearPlace.OtherHand, bool attachToWearer = true)
        {
            WearableItem wearable = item.gameObject.AddComponent<WearableItem>();
            Set(wearable, "rig", _rig);
            Set(wearable, "wornVisual", wornVisual);
            Set(wearable, "place", (int)place);
            Set(wearable, "attachToWearer", attachToWearer);
            return wearable;
        }

        /// <summary>Gafas: se ponen acercándolas a la cara.</summary>
        private static WearableItem Goggles(Transform content, ToolItem item) =>
            Wearable(item, Unseen(content, "Gafas puestas"), WearPlace.Face);

        /// <summary>Guantes por ponerse: se ven en las manos desde que se acercan a la otra mano.</summary>
        private static WearableItem Gloves(Transform content, ToolItem item) =>
            Wearable(item, GlovesOn(content).gameObject, WearPlace.OtherHand, false);

        /// <summary>Guantes puestos mientras dura la estación: las manos toman su material y siguen moviendo los dedos.</summary>
        private static GlovedHands GlovesOn(Transform content)
        {
            GlovedHands gloved = Node(content, "Guantes puestos", Vector3.zero).gameObject.AddComponent<GlovedHands>();
            Set(gloved, "skins", new[] { _left, _right }.SelectMany(h => h.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                .Select(r => new HandSkin { renderer = r, bare = r.sharedMaterial }).ToArray());
            Set(gloved, "glove", Color("Guante", "#4A4742"));
            return gloved;
        }

        /// <summary>Prenda que la persona no alcanza a verse puesta.</summary>
        private static GameObject Unseen(Transform content, string name) => Node(content, name, Vector3.zero).gameObject;

        // ---------- Interfaz ----------

        private const float NameScale = 0.00045f;

        /// <summary>Rótulo del taller sobre un anclaje: +Y sale de la superficie.</summary>
        private static void Sign(Transform anchor, string sprite, string text, float textOffset, Color color, float scale)
        {
            RectTransform canvas = Canvas(anchor, "Rotulo", Vector3.up * 0.003f, new Vector2(240, 72), default, scale, false);
            canvas.rotation = Quaternion.LookRotation(-anchor.up, Vector3.up);
            Panel(canvas, sprite, Vector2.zero, canvas.sizeDelta);
            Label(canvas, text, new Vector2(textOffset, 0f), new Vector2(216f - 2f * textOffset, 60), 28, TextAlignmentOptions.Center, true, color);
        }

        /// <summary>Nombre corto sobre un objeto: siempre mira a la persona, a la altura indicada desde su base.</summary>
        private static RectTransform FloatingName(Transform node, string text, float height)
        {
            RectTransform canvas = Tag(node, text, Vector3.up * height, default, NameScale);
            Set(canvas.gameObject.AddComponent<CaptionBillboard>(), "height", height);
            return canvas;
        }

        /// <summary>Nombre que se lee mientras el objeto no está en la mano.</summary>
        private static void Named(ToolItem item, string text, float height) =>
            Set(FloatingName(item.transform, text, height).gameObject.AddComponent<NamePlate>(), "item", item);

        /// <summary>Botón suelto que solo se ve con la tarea en curso.</summary>
        private static SafeButton RunningButton(TaskController task, string field, Transform content, string text, Vector3 position, float yaw)
        {
            RectTransform canvas = Canvas(content, "Boton " + text, position, new Vector2(330, 110), new Vector3(0f, yaw, 0f));
            SafeButton button = Button(canvas, text, Vector2.zero, new Vector2(320, 96), ButtonStyle.Primary, 38);
            Set(task, field, button);
            Set(task, "runningOnly", new[] { canvas.gameObject });
            return button;
        }

        private static HintLight Hint(string eventId, Component target) =>
            new HintLight { eventId = eventId, highlight = target.GetComponent<Highlighter>() };

        private static void SetHints(TaskController task, params HintLight[] lights) => Set(task, "hints", new HintLights { lights = lights });

        /// <summary>Planilla de selección con un campo por renglón. Sin texto de botón, la tarea decide cuándo usarla.</summary>
        private static RecordForm Form(Transform content, string title, Vector3 position, float yaw, FormField[] fields, bool stamped, string buttonText)
        {
            const float rowHeight = 122f;
            float height = 150f + (stamped ? 60f : 0f) + fields.Length * rowHeight + (buttonText != null ? 110f : 0f);
            RectTransform root = Canvas(content, title, position, new Vector2(840, height), new Vector3(0f, yaw, 0f), 0.0008f);
            Panel(root, "CM_pnl_claro_9s", Vector2.zero, root.sizeDelta);
            TextMeshProUGUI Text(string text, float y, float size, bool bold) =>
                Label(root, text, new Vector2(0, y), new Vector2(680, 44), size, TextAlignmentOptions.Left, bold, bold ? UiAtlas.Theme.darkText : UiAtlas.Theme.ink);

            float top = height / 2f - 78f;
            Text(title, top, 38, true);
            RecordForm form = root.gameObject.AddComponent<RecordForm>();
            if (stamped)
            {
                top -= 56f;
                Set(form, "stampLabel", Text("", top, 30, false));
            }
            var groups = new ChoiceGroup[fields.Length];
            for (int i = 0; i < fields.Length; i++)
            {
                float y = top - 56f - i * rowHeight;
                Text(fields[i].title, y, 28, true);
                groups[i] = Choices(root, fields[i].options, fields[i].expected, new Vector2(0, y - 54f), new Vector2(680, 68));
            }
            Set(form, "fields", groups);
            if (buttonText == null) return form;

            var place = new Vector2(205, -height / 2f + 78f);
            // El botón inactivo es translúcido: sobre el panel claro necesita un fondo propio.
            Image back = Panel(root, "CM_pnl_etiqueta_objeto_9s", place, new Vector2(270, 76));
            back.color = new Color(0.45f, 0.53f, 0.58f);
            Set(form, "recordButton", Button(root, buttonText, place, new Vector2(270, 76), ButtonStyle.Primary, 32));
            return form;
        }

        // ---------- Cables y partículas ----------

        private static void Cable(Transform content, string name, Transform start, ToolItem item, Transform end, float sag, float floorHeight)
        {
            LineRenderer line = Node(content, name, Vector3.zero).gameObject.AddComponent<LineRenderer>();
            line.widthMultiplier = 0.008f;
            line.sharedMaterial = Color("Cable", "#2B3036");
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            CableLine cable = line.gameObject.AddComponent<CableLine>();
            Set(cable, "start", start);
            Set(cable, "item", item);
            Set(cable, "end", end);
            Set(cable, "sag", sag);
            Set(cable, "floor", Node(content, "Altura " + name, Vector3.up * floorHeight));
        }

        /// <summary>Partículas sencillas que salen por el eje Y del anclaje: chispas, goteo o humo.</summary>
        private static ParticleSystem Particles(Transform anchor, string name, Color color, float rate, float life, float speed, float size, float gravity, float angle)
        {
            ParticleSystem particles = Node(anchor, name, Vector3.zero, new Vector3(-90f, 0f, 0f)).gameObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize = size;
            main.gravityModifier = gravity;
            main.maxParticles = Mathf.CeilToInt(rate * life) + 5;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = 0.005f;
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Mat("Particulas " + name, "Universal Render Pipeline/Unlit", color, color.a < 1f);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            return particles;
        }
    }
}
