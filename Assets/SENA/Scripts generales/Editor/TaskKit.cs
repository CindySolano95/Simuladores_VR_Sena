using System.Collections.Generic;
using System.Linq;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.UiKit;
using Highlighter = Sena.Interaction.Highlighter;
using Object = UnityEngine.Object;

namespace Sena.EditorTools
{
    /// <summary>
    /// Piezas para armar las tareas de un módulo sobre el arte del diseñador. El arte es parte de su modelo y no se mueve: se
    /// usa una copia en el punto de trabajo y el original se oculta al empezar la tarea. Sale del armador de Monitoreo, ya
    /// probado en el visor; cada armador fija antes <see cref="ArtRoots"/>.
    /// </summary>
    public static class TaskKit
    {
        // El tablero va a la izquierda y un poco más lejos que el trabajo. Los avisos van al frente y por encima de su borde
        // superior, para que ninguno tape al otro sentado ni de pie.
        public const float HudDistance = 1.15f, HudSide = -0.55f, HudHeight = 1.3f;
        private static readonly Vector3 NoticePlace = new Vector3(0f, 1.75f, 1.1f);
        public const float GestureSeconds = 1f;
        private const float PourSeconds = 60f;
        private const float PointerReach = 4f;
        // Lo que hay que recorrer frotando, y lo que dura el mismo gesto con la asistencia.
        public const float RubDistance = 0.5f, RubSeconds = 3f, RubAbove = 0.08f;

        private static readonly List<GameObject> Originals = new List<GameObject>();
        private static readonly List<AssistedPick> Picks = new List<AssistedPick>();
        private static readonly List<AssistedDrop> Drops = new List<AssistedDrop>();

        /// <summary>Los objetos del diseñador que contienen el arte de este módulo, en el orden en que se buscan.</summary>
        public static Transform[] ArtRoots { get; set; } = new Transform[0];

        /// <summary>La tarea va en el mismo objeto que su parada; su contenido, en un hijo que el flujo enciende y apaga.</summary>
        public static T Setup<T>(StationStop stop, TaskDefinition definition, out Transform content, float hudSide = HudSide) where T : TaskController
        {
            Transform node = stop.transform;
            content = Node(node, "Contenido", Vector3.zero);
            T task = node.gameObject.AddComponent<T>();
            Set(task, "definition", definition);
            TaskSpots spots = SpotsOf(stop, hudSide);
            Set(task, "playerSpot", spots.player);
            Set(task, "panelSpot", spots.panel);
            Set(task, "hudSpot", spots.hud);
            Set(task, "noticeSpot", spots.notice);
            Set(task, "content", new[] { content.gameObject });
            Originals.Clear();
            Picks.Clear();
            Drops.Clear();
            return task;
        }

        /// <summary>Dónde quedan la persona, el panel, el tablero y los avisos en una parada.</summary>
        public static TaskSpots SpotsOf(StationStop stop, float hudSide = HudSide)
        {
            Vector3 hud = new Vector3(hudSide, HudHeight, Mathf.Sqrt(HudDistance * HudDistance - hudSide * hudSide));
            return new TaskSpots(stop.PlayerSpot, stop.PanelSpot,
                Node(stop.transform, "Tablero", hud, new Vector3(0f, Mathf.Atan2(hud.x, hud.z) * Mathf.Rad2Deg, 0f)),
                Node(stop.transform, "Avisos", NoticePlace));
        }

        /// <summary>Al terminar de armar una tarea: oculta los originales copiados y deja lista la asistencia.</summary>
        public static void Finish(TaskController task, Transform content)
        {
            if (Originals.Count > 0) Set(content.gameObject.AddComponent<ArtStandIn>(), "originals", Originals.Distinct().ToArray());
            AssistedCarry carry = content.gameObject.AddComponent<AssistedCarry>();
            Set(carry, "items", Picks.ToArray());
            Set(carry, "zones", Drops.ToArray());
            // Las tareas de varias paradas tienen superficies en otros contenidos, que cuelgan de la parada de la tarea.
            foreach (AssistedRub rub in content.GetComponentsInChildren<AssistedRub>(true).Union(task.GetComponentsInChildren<AssistedRub>(true)))
                Set(rub, "carry", carry);
            // Los vertidos asistidos también vierten lo escogido.
            foreach (AssistedPour pour in content.GetComponentsInChildren<AssistedPour>(true).Union(task.GetComponentsInChildren<AssistedPour>(true)))
                Set(pour, "carry", carry);
        }

        /// <summary>Un punto de trabajo de la parada, desde los pies de la persona. Así el objeto queda donde las pruebas de alcance lo revisan.</summary>
        public static Vector3 Spot(StationStop stop, string name) =>
            stop.PlayerSpot.InverseTransformPoint(stop.GetComponentsInChildren<WorkPoint>(true).Single(p => p.name == name).transform.position);

        /// <summary>El mismo punto, apoyado sobre una superficie de la altura indicada desde los pies.</summary>
        public static Vector3 Spot(StationStop stop, string name, float surface)
        {
            Vector3 point = Spot(stop, name);
            return new Vector3(point.x, surface, point.z);
        }

        // ---------- Arte del diseñador ----------

        public static Transform Designer(string name) =>
            (ArtRoots.Length > 0 ? ArtRoots : throw new MissingReferenceException("Falta fijar la raíz del arte del módulo."))
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == name)
            ?? throw new MissingReferenceException($"No está «{name}» en el arte del diseñador.");

        public static Transform[] Designer(params string[] names) => names.Select(Designer).ToArray();

        /// <summary>
        /// Copia piezas del diseñador en un nodo nuevo, juntas como estaban. Sus ejes del mundo pasan a ser los de la parada,
        /// así lo que miraba al diseñador queda mirando a la persona, salvo que se pida conservar el giro del mundo.
        /// El nodo queda en el centro de su base o de su caja.
        /// </summary>
        public static Transform Copy(Transform parent, string name, Vector3 position, bool onBase, float size, params Transform[] sources)
        {
            Bounds bounds = WorldBounds(sources);
            Vector3 pivot = onBase ? new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) : bounds.center;
            Transform node = Node(parent, name, Vector3.zero);
            Transform model = Node(node, "Modelo", Vector3.zero);
            foreach (Transform source in sources)
            {
                GameObject copy = Object.Instantiate(source.gameObject, model);
                copy.name = source.name;
                copy.transform.localPosition = source.position - pivot;
                copy.transform.localRotation = source.rotation;
                copy.transform.localScale = source.lossyScale;
                foreach (Collider collider in copy.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
                foreach (MonoBehaviour behaviour in copy.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(behaviour);
                foreach (Renderer renderer in copy.GetComponentsInChildren<Renderer>(true)) renderer.shadowCastingMode = ShadowCastingMode.Off;
                Originals.Add(source.gameObject);
            }
            if (size > 0f) model.localScale = Vector3.one * size / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            node.localPosition = position;
            return node;
        }

        /// <summary>La pieza original sigue a la vista: la copia solo le agrega lo que se usa encima.</summary>
        public static void KeepOriginal(Transform source) => Originals.Remove(source.gameObject);

        public static Bounds WorldBounds(IEnumerable<Transform> sources)
        {
            Renderer[] renderers = sources.SelectMany(s => s.GetComponentsInChildren<Renderer>(true)).ToArray();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        /// <summary>Elemento que se toma: copia apoyada sobre la superficie, con su nombre al tomarlo y, si lo tiene, su detalle.</summary>
        public static ToolItem Element(TaskController task, Transform content, string display, Vector3 onSurface, string detail, float size, params string[] sources)
        {
            Transform node = Copy(content, display, Vector3.zero, false, size, Designer(sources));
            float half = BoundsOf(node).extents.y;
            ToolItem item = Item(node, display, null, detail);
            node.localPosition = onSurface + Vector3.up * (half + 0.002f);
            Pickable(task, item);
            return item;
        }

        // ---------- Asistencia ----------

        /// <summary>Con la asistencia, el elemento se escoge con el rayo en lugar de agarrarlo.</summary>
        public static void Pickable(TaskController task, ToolItem item) =>
            Picks.Add(new AssistedPick { item = item, target = Target(task, item.gameObject, item.GetComponent<Highlighter>()), mark = Glow(item.gameObject) });

        /// <summary>Con la asistencia, lo escogido se deja en la zona señalándola.</summary>
        public static void Droppable(TaskController task, DropZone zone, Component glow = null) =>
            Drops.Add(new AssistedDrop { zone = zone, target = Target(task, zone.gameObject, glow != null ? glow.GetComponent<Highlighter>() : null) });

        public static AssistTarget Target(TaskController task, GameObject host, Highlighter highlight, float seconds = GestureSeconds)
        {
            AssistTarget target = host.AddComponent<AssistTarget>();
            Set(target, "task", task);
            Set(target, "seconds", seconds);
            if (highlight != null) Set(target, "highlight", highlight);
            return target;
        }

        /// <summary>Un rayo por mano. Sale del mismo puntero de los paneles y se ve solo con la asistencia encendida.</summary>
        public static void AssistPointers(TaskController[] tasks)
        {
            Material beam = Mat("Rayo de asistencia", "Universal Render Pipeline/Unlit", UiAtlas.Theme.guide);
            // Solo las manos que usa el jugador: el prefab trae otra apagada.
            foreach (Autohand.HandCanvasPointer panels in Object.FindObjectsByType<Autohand.HandCanvasPointer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                Transform host = Node(panels.transform, "Rayo de asistencia", Vector3.zero);
                LineRenderer line = host.gameObject.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.positionCount = 2;
                line.SetPositions(new[] { Vector3.zero, Vector3.forward * PointerReach });
                line.widthMultiplier = 0.006f;
                line.sharedMaterial = beam;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.enabled = false;
                AssistPointer pointer = host.gameObject.AddComponent<AssistPointer>();
                Set(pointer, "panels", panels);
                Set(pointer, "leftHand", panels.GetComponentInParent<Autohand.Hand>(true).left);
                Set(pointer, "tasks", tasks);
                Set(pointer, "reach", PointerReach);
                Set(pointer, "beam", line);
            }
        }

        // ---------- Interfaz de la tarea ----------

        /// <summary>Botón suelto que solo se ve con la tarea en curso. Mira a la persona desde donde esté.</summary>
        public static SafeButton RunningButton(TaskController task, string field, Transform content, string text, Vector3 position, params GameObject[] alsoRunningOnly)
        {
            float yaw = Mathf.Atan2(position.x, position.z) * Mathf.Rad2Deg;
            RectTransform canvas = Canvas(content, "Boton " + text, position, new Vector2(400, 110), new Vector3(0f, yaw, 0f));
            SafeButton button = Button(canvas, text, Vector2.zero, new Vector2(390, 96), ButtonStyle.Primary, 38);
            Set(task, field, button);
            Set(task, "runningOnly", alsoRunningOnly.Prepend(canvas.gameObject).ToArray());
            return button;
        }

        /// <summary>Rótulo fijo que mira a la persona.</summary>
        public static RectTransform Sign(Transform content, string text, Vector3 position, float scale = 0.0008f) =>
            Tag(content, text, position, new Vector3(0f, Mathf.Atan2(position.x, position.z) * Mathf.Rad2Deg, 0f), scale);

        public static HintLight Hint(string eventId, Component target) =>
            new HintLight { eventId = eventId, highlight = target.GetComponent<Highlighter>() };

        public static void SetHints(TaskController task, params HintLight[] lights) => Set(task, "hints", new HintLights { lights = lights });

        /// <summary>Espacios en rejilla sobre una superficie, de izquierda a derecha y de adelante hacia atrás.</summary>
        public static Transform[] Slots(Transform parent, int columns, int rows, Vector2 spacing, float height)
        {
            var slots = new Transform[columns * rows];
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
                slots[r * columns + c] = Node(parent, $"Espacio {r * columns + c + 1}",
                    new Vector3((c - (columns - 1) / 2f) * spacing.x, height, (r - (rows - 1) / 2f) * spacing.y));
            return slots;
        }

        // ---------- Elegir, gestos y planillas ----------

        /// <summary>
        /// Anillo acostado sobre el suelo que se elige con el puntero. No dice cuál es la zona correcta: eso se juzga mirando.
        /// Sale de Monitoreo, probado en el visor.
        /// </summary>
        public static SafeButton Ring(Transform parent, string name, Vector3 position, float size = 1f)
        {
            const float pixels = 400f;
            RectTransform canvas = Canvas(parent, name, position, new Vector2(pixels, pixels), new Vector3(90f, 0f, 0f), size / pixels);
            Image ring = Panel(canvas, "PA_circulo_estacion_M1", Vector2.zero, canvas.sizeDelta);
            ring.raycastTarget = true;
            // Translúcido: el suelo de cada zona se sigue viendo, y es lo que hay que juzgar.
            ring.color = new UnityEngine.Color(1f, 1f, 1f, 0.45f);
            Button button = ring.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.colors = new ColorBlock
            {
                normalColor = UnityEngine.Color.white, highlightedColor = new UnityEngine.Color(0.8f, 0.95f, 1f), pressedColor = new UnityEngine.Color(0.7f, 0.7f, 0.7f),
                selectedColor = UnityEngine.Color.white, disabledColor = new UnityEngine.Color(1f, 1f, 1f, 0.5f), colorMultiplier = 1f, fadeDuration = 0.08f
            };
            return ring.gameObject.AddComponent<SafeButton>();
        }

        /// <summary>
        /// Destino de un gesto asistido sobre un objeto que también se escoge con el rayo: va en una esfera propia, un poco
        /// más grande que el objeto, para que el rayo la encuentre primero mientras el gesto esté disponible.
        /// </summary>
        public static AssistTarget Gesture(TaskController task, GameObject host, string name, float radius)
        {
            Transform node = Node(host.transform, name, Vector3.zero);
            SphereCollider area = node.gameObject.AddComponent<SphereCollider>();
            area.isTrigger = true;
            area.radius = radius;
            AssistTarget target = Target(task, node.gameObject, host.GetComponent<Highlighter>());
            target.enabled = false;
            return target;
        }

        /// <summary>
        /// Vertido asistido: una caja fija sobre la abertura que recibe, en el sitio y no en lo que se agarra. Con lo que
        /// vierte escogido, sostener el rayo sobre ella vierte y soltarlo deja de verter. Con <paramref name="onlyIn"/>, solo
        /// responde con el recipiente puesto en esa zona. Lo escogido lo fija <see cref="Finish"/>.
        /// </summary>
        public static AssistedPour Pour(TaskController task, Transform site, string name, Vector3 center, Vector3 size,
            PourSpout spout, PourTarget into, DropZone onlyIn = null)
        {
            Transform node = Node(site, name, center);
            BoxCollider area = node.gameObject.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.size = size;
            // El gesto dura lo que el vertido: no se completa mientras se sostiene.
            AssistTarget target = Target(task, node.gameObject, null, PourSeconds);
            target.enabled = false;
            AssistedHold hold = node.gameObject.AddComponent<AssistedHold>();
            Set(hold, "target", target);
            AssistedPour pour = node.gameObject.AddComponent<AssistedPour>();
            Set(pour, "spout", spout);
            Set(pour, "into", into);
            Set(pour, "hold", hold);
            if (onlyIn != null) Set(pour, "onlyIn", onlyIn);
            return pour;
        }

        /// <summary>Planilla de selección con un campo por renglón, sellada con la fecha y la hora, y su botón de registrar.</summary>
        public static RecordForm Form(Transform content, string title, Vector3 position, float yaw, float scale,
            params (string title, string[] options, int expected)[] fields)
        {
            const float rowHeight = 122f;
            float height = 150f + 60f + fields.Length * rowHeight + 110f;
            RectTransform root = Canvas(content, title, position, new Vector2(840, height), new Vector3(0f, yaw, 0f), scale);
            Panel(root, "CM_pnl_claro_9s", Vector2.zero, root.sizeDelta);
            TextMeshProUGUI Text(string text, float y, float size, bool bold) =>
                Label(root, text, new Vector2(0, y), new Vector2(680, 44), size, TextAlignmentOptions.Left, bold, bold ? UiAtlas.Theme.darkText : UiAtlas.Theme.ink);

            float top = height / 2f - 78f;
            Text(title, top, 38, true);
            RecordForm form = root.gameObject.AddComponent<RecordForm>();
            top -= 56f;
            Set(form, "stampLabel", Text("", top, 30, false));
            var groups = new ChoiceGroup[fields.Length];
            for (int i = 0; i < fields.Length; i++)
            {
                float y = top - 56f - i * rowHeight;
                Text(fields[i].title, y, 28, true);
                groups[i] = Choices(root, fields[i].options, fields[i].expected, new Vector2(0, y - 54f), new Vector2(680, 68));
            }
            Set(form, "fields", groups);

            var place = new Vector2(205, -height / 2f + 78f);
            // El botón inactivo es translúcido: sobre el panel claro necesita un fondo propio.
            Image back = Panel(root, "CM_pnl_etiqueta_objeto_9s", place, new Vector2(270, 76));
            back.color = new UnityEngine.Color(0.45f, 0.53f, 0.58f);
            Set(form, "recordButton", Button(root, "Registrar", place, new Vector2(270, 76), ButtonStyle.Primary, 32));
            return form;
        }

        // ---------- Cierre ----------

        /// <summary>Paño o trapo que se toma para frotar.</summary>
        public static ToolItem Cloth(TaskController task, Transform content, string display, Vector3 onSurface, string colorHex)
        {
            Transform node = Node(content, display, Vector3.zero);
            Shape(node, "Tela", PrimitiveType.Cube, Vector3.zero, new Vector3(0.16f, 0.01f, 0.14f), Color(display, colorHex));
            ToolItem item = Item(node, display);
            node.localPosition = onSurface + Vector3.up * 0.007f;
            Pickable(task, item);
            return item;
        }

        /// <summary>Manchas sobre el equipo y su borde naranja, que es la última en irse. Al quedar limpio aparece el verde.</summary>
        public static (RubSurface dirt, GameObject clean) Soil(TaskController task, ToolItem item, params ToolItem[] tools)
        {
            Bounds bounds = BoundsOf(item.transform);
            Vector3 top = item.transform.InverseTransformPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
            Transform stains = Node(item.transform, "Manchas", Vector3.zero);
            Material mud = Color("Barro", "#6B5134");
            GameObject[] patches = Enumerable.Range(0, 6).Select(i =>
                Shape(stains, "Mancha", PrimitiveType.Cylinder,
                    top + new Vector3(((i % 3) - 1) * bounds.size.x * 0.28f, 0.001f, ((i / 3) - 0.5f) * bounds.size.z * 0.4f),
                    new Vector3(0.035f, 0.0008f, 0.03f), mud, new Vector3(0f, i * 50f, 0f))).ToArray();
            GameObject dirty = Border(item, "Borde sucio", Mat("Borde sucio", "SENA/Outline", new Color32(0xFF, 0x8A, 0x1F, 0xFF)));
            GameObject clean = Border(item, "Borde limpio", Mat("Borde limpio", "SENA/Outline", new Color32(0x3C, 0xD2, 0x6E, 0xFF)));
            clean.SetActive(false);

            // La zona sube unos centímetros sobre el equipo: entre la tela y la carcasa quedan los dedos que la sostienen, y la
            // mano no puede atravesar el equipo para llegar más abajo.
            Vector3 zone = bounds.size + new Vector3(0.03f, RubAbove + 0.015f, 0.03f);
            Vector3 middle = bounds.center + Vector3.up * (RubAbove - 0.015f) * 0.5f;
            RubSurface surface = Rub(item.transform, "Suciedad", item.transform.InverseTransformPoint(middle),
                zone, tools, RubDistance, patches.Append(dirty).ToArray());
            AssistTarget target = Target(task, surface.gameObject, null, RubSeconds);
            AssistedRub rub = surface.gameObject.AddComponent<AssistedRub>();
            Set(rub, "surface", surface);
            Set(rub, "target", target);
            return (surface, clean);
        }

        /// <summary>Contorno fijo de un color, hecho con las mismas mallas del equipo.</summary>
        private static GameObject Border(ToolItem item, string name, Material outline)
        {
            Transform border = Node(item.transform, name, Vector3.zero);
            foreach (MeshFilter source in item.GetComponentsInChildren<MeshFilter>(true)
                         .Where(f => f.GetComponentsInParent<Transform>(true).All(t => t.name != "Manchas" && !t.name.StartsWith("Borde"))).ToArray())
            {
                var copy = new GameObject(source.name);
                copy.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                copy.AddComponent<MeshRenderer>().sharedMaterials = Enumerable.Repeat(outline, source.sharedMesh.subMeshCount).ToArray();
                copy.transform.SetParent(source.transform, false);
                copy.transform.SetParent(border, true);
            }
            return border.gameObject;
        }

        /// <summary>Silueta del equipo en la repisa: solo lo recibe a él.</summary>
        public static ShelfEntry Shelved(TaskController task, Transform content, ToolItem item, Vector3 place)
        {
            Transform slot = Node(content, "Silueta " + item.DisplayName, place + Vector3.up * BoundsOf(item.transform).extents.y);
            DropZone zone = Zone(content, "Zona " + item.DisplayName, slot.localPosition, BoundsOf(item.transform).size + Vector3.one * 0.06f,
                new[] { item }, new[] { slot }, Silhouette(item, slot));
            Droppable(task, zone);
            return new ShelfEntry { item = item, place = zone };
        }
    }
}
