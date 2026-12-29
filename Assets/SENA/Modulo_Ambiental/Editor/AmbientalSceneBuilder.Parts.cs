using System.Collections.Generic;
using System.Linq;
using Sena.EditorTools;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;
using UnityEngine.Rendering;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.UiKit;
using Highlighter = Sena.Interaction.Highlighter;

namespace Sena.Modulo.Ambiental.Editor
{
    /// <summary>
    /// Piezas que usan todas las tareas. El arte del diseñador es parte de su modelo y no se puede mover sin tocarlo:
    /// se usa una copia en el punto de trabajo y el original se oculta al empezar la tarea (D2 del plan).
    /// </summary>
    public static partial class AmbientalSceneBuilder
    {
        private const string Laboratory = "ENV-M01_Laboratorio";
        // El tablero va a la izquierda y un poco más lejos que el trabajo: a la derecha quedan la maleta y la nevera, que lo
        // taparían. Los avisos van al frente y por encima de su borde superior, para que ninguno tape al otro sentado ni de pie.
        private const float HudDistance = 1.15f, HudSide = -0.55f, HudHeight = 1.3f;
        private static readonly Vector3 NoticePlace = new Vector3(0f, 1.75f, 1.1f);
        private const float GestureSeconds = 1f;
        // Lo que el centro del rótulo de un elemento queda, como mínimo, por encima de su modelo.
        private const float TagClearance = 0.04f;
        // Piezas del laboratorio que el diseñador rehízo abribles, fuera de la escena: se copia esa versión y en la escena se
        // oculta la de siempre, como cualquier original copiado.
        private const string Props = "Assets/SENA_Ambiental/Props_Interactivos/Prefabs/";
        private static readonly Dictionary<string, string> Remakes = new Dictionary<string, string>
        {
            { "Kit_08_Nevera_Icopor", Props + "PF_Nevera_Abrible.prefab" },
            { "Kit_03_Frasco_Ambar", Props + "PF_Frasco_Muestra.prefab" }
        };
        // Lo que se puso un momento en la escena para copiarlo, con la pieza de la escena que reemplaza (ninguna si es nueva).
        private static readonly Dictionary<Transform, Transform> Placed = new Dictionary<Transform, Transform>();
        private static readonly List<GameObject> Loose = new List<GameObject>();

        private static readonly List<GameObject> Originals = new List<GameObject>();
        private static readonly List<AssistedPick> Picks = new List<AssistedPick>();
        private static readonly List<AssistedDrop> Drops = new List<AssistedDrop>();

        /// <summary>La tarea va en el mismo objeto que su parada; su contenido, en un hijo que el flujo enciende y apaga.</summary>
        private static T Setup<T>(StationStop stop, int number, out Transform content, float hudSide = HudSide) where T : TaskController
        {
            Transform node = stop.transform;
            content = Node(node, "Contenido", Vector3.zero);
            T task = node.gameObject.AddComponent<T>();
            Set(task, "definition", AmbientalData.Task(number));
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
        private static TaskSpots SpotsOf(StationStop stop, float hudSide = HudSide)
        {
            Vector3 hud = new Vector3(hudSide, HudHeight, Mathf.Sqrt(HudDistance * HudDistance - hudSide * hudSide));
            return new TaskSpots(stop.PlayerSpot, stop.PanelSpot,
                Node(stop.transform, "Tablero", hud, new Vector3(0f, Mathf.Atan2(hud.x, hud.z) * Mathf.Rad2Deg, 0f)),
                Node(stop.transform, "Avisos", NoticePlace));
        }

        /// <summary>Al terminar de armar una tarea: oculta los originales copiados y deja lista la asistencia.</summary>
        private static void Finish(TaskController task, Transform content)
        {
            // Si la tarea usa el arte donde está, no hay nada que ocultar.
            if (Originals.Count > 0) Set(content.gameObject.AddComponent<ArtStandIn>(), "originals", Originals.Distinct().ToArray());
            AssistedCarry carry = content.gameObject.AddComponent<AssistedCarry>();
            Set(carry, "items", Picks.ToArray());
            Set(carry, "zones", Drops.ToArray());
            foreach (AssistedRub rub in content.GetComponentsInChildren<AssistedRub>(true)) Set(rub, "carry", carry);
        }

        /// <summary>Un punto de trabajo de la parada, desde los pies de la persona. Así el objeto queda donde las pruebas de alcance lo revisan.</summary>
        private static Vector3 Spot(StationStop stop, string name) =>
            stop.PlayerSpot.InverseTransformPoint(stop.GetComponentsInChildren<WorkPoint>(true).Single(p => p.name == name).transform.position);

        /// <summary>El mismo punto, apoyado sobre una superficie de la altura indicada.</summary>
        private static Vector3 Spot(StationStop stop, string name, float surface)
        {
            Vector3 point = Spot(stop, name);
            return new Vector3(point.x, surface, point.z);
        }

        // ---------- Arte del diseñador ----------

        private static Transform InLaboratory(string name)
        {
            Transform lab = Roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == Laboratory)
                            ?? throw new MissingReferenceException($"No está «{Laboratory}» en la escena del diseñador.");
            return lab.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name)
                   ?? throw new MissingReferenceException($"No está «{name}» en el laboratorio del diseñador.");
        }

        /// <summary>La pieza del laboratorio, o su versión abrible si el diseñador la hizo.</summary>
        private static Transform Designer(string name)
        {
            Transform original = InLaboratory(name);
            if (!Remakes.TryGetValue(name, out string path)) return original;
            Transform made = Placed.FirstOrDefault(s => s.Value == original).Key;
            return made != null ? made : Prop(path, name, original);
        }

        /// <summary>
        /// Una pieza de un prefab del diseñador, puesta un momento en la escena para copiarla. Al copiarla se oculta la que
        /// reemplaza; el prefab no se toca y lo puesto se borra antes de guardar.
        /// </summary>
        private static Transform Prop(string path, string name, Transform replaces = null)
        {
            GameObject asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path)
                               ?? throw new MissingReferenceException($"No está el prefab «{path}».");
            GameObject placed = Object.Instantiate(asset);
            placed.name = asset.name;
            Loose.Add(placed);
            Transform part = placed.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name)
                             ?? throw new MissingReferenceException($"No está «{name}» en «{path}».");
            Placed[part] = replaces;
            return part;
        }

        /// <summary>Borra lo que se puso para copiar: no se guarda en la escena.</summary>
        private static void ClearProps()
        {
            foreach (GameObject placed in Loose) if (placed != null) Object.DestroyImmediate(placed);
            Loose.Clear();
            Placed.Clear();
        }

        private static Transform[] Designer(params string[] names) => names.Select(Designer).ToArray();

        /// <summary>
        /// Copia piezas del diseñador en un nodo nuevo, juntas como estaban. Sus ejes del mundo pasan a ser los de la parada,
        /// así lo que miraba al laboratorio queda mirando a la persona. El nodo queda en el centro de su base o de su caja.
        /// </summary>
        private static Transform Copy(Transform parent, string name, Vector3 position, bool onBase, float size, params Transform[] sources)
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
                if (!Placed.TryGetValue(source, out Transform original)) original = source;
                if (original != null) Originals.Add(original.gameObject);
            }
            if (size > 0f) model.localScale = Vector3.one * size / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            node.localPosition = position;
            return node;
        }

        private static Bounds WorldBounds(IEnumerable<Transform> sources)
        {
            Renderer[] renderers = sources.SelectMany(s => s.GetComponentsInChildren<Renderer>(true)).ToArray();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        /// <summary>Elemento que se toma: copia apoyada sobre la superficie, con su nombre al tomarlo y, si lo tiene, su detalle.</summary>
        private static ToolItem Element(TaskController task, Transform content, string display, Vector3 onSurface, string detail, float size, params string[] sources)
        {
            Transform node = Copy(content, display, Vector3.zero, false, size, Designer(sources));
            float half = BoundsOf(node).extents.y;
            ToolItem item = Item(node, display, null, detail);
            // El rótulo va a una altura fija sobre el centro: en lo que es más alto, sube hasta quedar por encima del modelo.
            Transform tag = node.Find("Etiqueta " + display);
            if (tag != null && tag.localPosition.y < half + TagClearance)
            {
                tag.localPosition = new Vector3(tag.localPosition.x, half + TagClearance, tag.localPosition.z);
                Set(tag.GetComponent<CaptionBillboard>(), "height", half + TagClearance);
            }
            node.localPosition = onSurface + Vector3.up * (half + 0.002f);
            Pickable(task, item);
            return item;
        }

        /// <summary>Gira el modelo de un elemento sobre su centro, en vertical; la caja para agarrarlo gira con él.</summary>
        private static void TurnModel(ToolItem item, float yaw)
        {
            Transform node = item.transform;
            Transform model = node.Find("Modelo");
            model.localRotation = Quaternion.AngleAxis(yaw, Vector3.up) * model.localRotation;
            MeshFilter[] parts = node.GetComponentsInChildren<MeshFilter>();
            Bounds all = MeshBounds(parts[0], node);
            foreach (MeshFilter part in parts) all.Encapsulate(MeshBounds(part, node));
            BoxCollider box = item.GetComponent<BoxCollider>();
            box.center = all.center;
            box.size = all.size;
        }

        // ---------- Asistencia ----------

        /// <summary>Con la asistencia, el elemento se escoge con el rayo en lugar de agarrarlo.</summary>
        private static void Pickable(TaskController task, ToolItem item) =>
            Picks.Add(new AssistedPick { item = item, target = Target(task, item.gameObject, item.GetComponent<Highlighter>()), mark = Glow(item.gameObject) });

        /// <summary>Con la asistencia, lo escogido se deja en la zona señalándola.</summary>
        private static void Droppable(TaskController task, DropZone zone, Component glow = null) =>
            Drops.Add(new AssistedDrop { zone = zone, target = Target(task, zone.gameObject, glow != null ? glow.GetComponent<Highlighter>() : null) });

        private static AssistTarget Target(TaskController task, GameObject host, Highlighter highlight)
        {
            AssistTarget target = host.AddComponent<AssistTarget>();
            Set(target, "task", task);
            Set(target, "seconds", GestureSeconds);
            if (highlight != null) Set(target, "highlight", highlight);
            return target;
        }

        /// <summary>Un rayo por mano. Sale del mismo puntero de los paneles y se ve solo con la asistencia encendida.</summary>
        private static void AssistPointers(TaskController[] tasks)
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

        private const float PointerReach = 4f;

        // ---------- Interfaz de la tarea ----------

        /// <summary>Botón suelto que solo se ve con la tarea en curso. Mira a la persona desde donde esté.</summary>
        private static SafeButton RunningButton(TaskController task, string field, Transform content, string text, Vector3 position)
        {
            float yaw = Mathf.Atan2(position.x, position.z) * Mathf.Rad2Deg;
            RectTransform canvas = Canvas(content, "Boton " + text, position, new Vector2(400, 110), new Vector3(0f, yaw, 0f));
            SafeButton button = Button(canvas, text, Vector2.zero, new Vector2(390, 96), ButtonStyle.Primary, 38);
            Set(task, field, button);
            Set(task, "runningOnly", new[] { canvas.gameObject });
            return button;
        }

        /// <summary>Rótulo fijo que mira a la persona.</summary>
        private static void Sign(Transform content, string text, Vector3 position, float scale = 0.0008f) =>
            Tag(content, text, position, new Vector3(0f, Mathf.Atan2(position.x, position.z) * Mathf.Rad2Deg, 0f), scale);

        private static HintLight Hint(string eventId, Component target) =>
            new HintLight { eventId = eventId, highlight = target.GetComponent<Highlighter>() };

        private static void SetHints(TaskController task, params HintLight[] lights) => Set(task, "hints", new HintLights { lights = lights });

        /// <summary>Espacios en rejilla sobre una superficie, de izquierda a derecha y de adelante hacia atrás.</summary>
        private static Transform[] Slots(Transform parent, int columns, int rows, Vector2 spacing, float height)
        {
            var slots = new Transform[columns * rows];
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
                slots[r * columns + c] = Node(parent, $"Espacio {r * columns + c + 1}",
                    new Vector3((c - (columns - 1) / 2f) * spacing.x, height, (r - (rows - 1) / 2f) * spacing.y));
            return slots;
        }
    }
}
