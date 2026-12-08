using System.Linq;
using Sena.Core;
using Sena.EditorTools;
using Sena.Interaction;
using Sena.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.UiKit;
using static Sena.EditorTools.SceneKit;
using static Sena.Modulo.Sistemas.Editor.ModelKit;
using Highlighter = Sena.Interaction.Highlighter;

namespace Sena.Modulo.Sistemas.Editor
{
    /// <summary>Herramientas compartidas y estaciones de alistamiento, prueba de conexión y cierre.</summary>
    public static partial class SistemasSceneBuilder
    {
        private static ToolItem Screwdriver(Transform parent, Vector3 rest, float yaw = 0f) =>
            Tool(parent, "precision screwdriver.fbx", "Destornillador de precisión", rest, 0.22f, default, null, yaw);

        private static ToolItem Crimper(Transform parent, Vector3 rest, float yaw = 0f) =>
            Tool(parent, "ponchador.fbx", "Ponchadora", rest, 0.21f, new Vector3(90f, 0f, 0f), null, yaw);

        private static ToolItem Usb(Transform parent, Vector3 rest) => Tool(parent, "Flashdrive.prefab", "Memoria USB", rest, 0.075f);

        private static ToolItem Brush(Transform parent, Vector3 rest, float yaw = 0f) =>
            Tool(parent, "PaintBrush3.fbx", "Brocha", rest, 0.24f, new Vector3(90f, -30f, 0f), new Vector3(0f, 0f, 0.11f), yaw, "PaintBrush3v2");

        private static Transform Toolbox(Transform content, Vector3 position, float size, float yaw) =>
            Model(content, "caja de herramientas.fbx", position, size, new Vector3(0f, yaw, 0f));

        private static Transform[] Slots(Transform parent, Vector3 center, int count, float spacing, Vector3 euler) =>
            Enumerable.Range(0, count)
                .Select(i => Node(parent, $"Espacio {i + 1}", center + Vector3.right * ((i - (count - 1) / 2f) * spacing), euler))
                .ToArray();

        private static KitTask BuildKit(Transform station)
        {
            KitTask task = Setup<KitTask>(station, 1, _workshop, out Transform content);
            Transform box = Toolbox(content, new Vector3(0f, Top, 0.78f), 0.46f, 180f);

            ToolItem strap = Tool(content, "manilla.fbx", "Pulsera antiestática", new Vector3(-0.36f, Top, 0.38f), 0.19f);
            WearableItem wearable = strap.gameObject.AddComponent<WearableItem>();
            GameObject worn = Model(content, "manilla.fbx", Vector3.zero, 0.15f, default, false).gameObject;
            worn.name = "Pulsera puesta";
            Set(wearable, "rig", _rig);
            Set(wearable, "wornVisual", worn);

            (ToolItem item, string id, bool required, ErrorType type)[] table =
            {
                (Crimper(content, new Vector3(0.36f, Top, 0.36f)), "SIS.T1.E02", true, ErrorType.EquipmentUse),
                (Tool(content, "Conectores RJ45.fbx", "Conectores RJ45", new Vector3(-0.12f, Top, 0.34f), 0.07f), "SIS.T1.E03", true, ErrorType.EquipmentUse),
                (Usb(content, new Vector3(0.6f, Top, 0.6f)), "SIS.T1.E04", true, ErrorType.EquipmentUse),
                (Brush(content, new Vector3(-0.62f, Top, 0.64f)), "SIS.T1.E05", true, ErrorType.EquipmentUse),
                (Screwdriver(content, new Vector3(0.64f, Top, 0.36f), 25f), "SIS.T1.E06", true, ErrorType.EquipmentUse),
                (Tool(content, "ScrewdriverLP roto.fbx", "Destornillador con punta rota", new Vector3(-0.64f, Top, 0.36f), 0.24f, default, null, -20f), "SIS.T1.X01", false, ErrorType.EquipmentUse),
                (Tool(content, "gloves.fbx", "Guantes gruesos", new Vector3(0.12f, Top, 0.36f), 0.2f), "SIS.T1.X02", false, ErrorType.Safety),
                (Tool(content, "cable dañado.fbx", "Cable de red mordido", new Vector3(-0.4f, Top, 0.66f), 0.19f), "SIS.T1.X03", false, ErrorType.EquipmentUse),
                (Tool(content, "gafas de sol.fbx", "Gafas de sol", new Vector3(0.4f, Top, 0.66f), 0.15f), "SIS.T1.X04", false, ErrorType.Safety)
            };

            Transform[] slots = Slots(content, new Vector3(0f, Top + 0.09f, 0.72f), table.Length, 0.04f, new Vector3(0f, 90f, 0f));
            DropZone kit = Zone(content, "Zona kit", new Vector3(0f, Top + 0.15f, 0.74f), new Vector3(0.48f, 0.32f, 0.32f), new ToolItem[0], slots);

            RectTransform canvas = Canvas(content, "Boton kit", new Vector3(0.6f, 1.28f, 0.98f), new Vector2(330, 110), new Vector3(0f, 28f, 0f));
            Set(task, "closeButton", Button(canvas, "Cerrar kit", Vector2.zero, new Vector2(320, 96), ButtonStyle.Primary, 40));
            Set(task, "runningOnly", new[] { canvas.gameObject });
            Set(task, "protection", wearable);
            Set(task, "protectionEventId", "SIS.T1.E01");
            Set(task, "sequenceEventId", "SIS.T1.E07");
            Set(task, "entries", table.Select(t => new KitEntry { item = t.item, eventId = t.id, required = t.required, errorType = t.type }).ToArray());
            Set(task, "kit", kit);
            Set(task, "kitHighlight", Glow(box.gameObject));
            Set(task, "sequenceWarning", "Recuerda: primero tu protección y después las herramientas.");
            Set(task, "reviewWarning", "Revisa tu kit antes de salir.");
            return task;
        }

        private static CaptureTask BuildCapture(Transform station)
        {
            CaptureTask task = Setup<CaptureTask>(station, 4, _office, out Transform content);
            Model(content, "chasis.fbx", new Vector3(-0.62f, Top, 0.76f), CaseSize);
            Model(content, "Keyboard_02.prefab", new Vector3(0f, Top, 0.5f));
            RectTransform screen = Monitor(content, new Vector3(0f, Top, 0.82f), "M5_pantalla_senal");
            TextMeshProUGUI counter = Label(screen, "", new Vector2(0, 172), new Vector2(600, 44), 32, TextAlignmentOptions.Left, true);
            TextMeshProUGUI status = Label(screen, "", new Vector2(0, 122), new Vector2(600, 44), 29, TextAlignmentOptions.Left);
            // Ocupa la cuadrícula del fondo.
            SignalGraph graph = Rect(screen, "Senal", new Vector2(0, -10), new Vector2(600, 190)).gameObject.AddComponent<SignalGraph>();
            graph.color = UiAtlas.Theme.guide;
            graph.raycastTarget = false;
            Set(task, "graph", graph);
            Set(task, "status", status);
            Set(task, "counter", counter);
            Set(task, "startButton", Button(screen, "Iniciar", new Vector2(-204, -152), new Vector2(194, 66), ButtonStyle.Secondary, 30, "IC_reanudar"));
            Set(task, "pauseButton", Button(screen, "Pausar", new Vector2(0, -152), new Vector2(194, 66), ButtonStyle.Secondary, 30, "IC_pausa"));
            Set(task, "saveButton", Button(screen, "Guardar", new Vector2(204, -152), new Vector2(194, 66), ButtonStyle.Primary, 30, "IC_check"));
            Set(task, "anomalyEventId", "SIS.T4.E01");
            Set(task, "validEventIds", new[] { "SIS.T4.E02", "SIS.T4.E03" });
            Set(task, "saveWarning", "Revisa la condición antes de continuar.");
            return task;
        }

        private static ClosingTask BuildClosing(Transform station)
        {
            ClosingTask task = Setup<ClosingTask>(station, 5, _workshop, out Transform content);

            // Equipo con el lado abierto hacia la persona.
            Transform tower = Model(content, "chasis.fbx", new Vector3(-0.58f, Top, 0.86f), CaseSize, new Vector3(0f, -90f, 0f));
            ToolItem cover = Part(content, tower, "Door", "Tapa del equipo", out Transform coverSlot);

            ToolItem usb = Usb(content, new Vector3(-0.22f, Top, 0.34f));
            Shape(content, "Estuche USB", PrimitiveType.Cube, new Vector3(-0.22f, Top + 0.012f, 0.62f), new Vector3(0.14f, 0.024f, 0.1f), Color("Estuche", "#007832"));
            Transform usbSlot = Node(content, "Espacio USB", new Vector3(-0.22f, Top + 0.032f, 0.62f));

            ToolItem cable = Tool(content, "cable de red.fbx", "Cable de red", new Vector3(0.02f, Top, 0.38f), 0.17f);
            Model(content, "soporte cables.fbx", new Vector3(0.05f, Top, 0.74f), 0.27f, new Vector3(0f, 90f, 0f));
            Transform cableSlot = Node(content, "Espacio cable", new Vector3(0.05f, Top + 0.05f, 0.72f));

            ToolItem cloth = Tool(content, "paño.fbx", "Paño de limpieza", new Vector3(0.22f, Top, 0.34f), 0.16f);
            ToolItem brush = Brush(content, new Vector3(0.36f, Top, 0.36f));
            Transform monitor = Model(content, "Monitor.prefab", new Vector3(0.6f, Top + 0.06f, 0.92f), 0.62f, new Vector3(0f, 180f, 0f));
            Shape(content, "Base pantalla", PrimitiveType.Cube, new Vector3(0.6f, Top + 0.03f, 0.92f), new Vector3(0.2f, 0.06f, 0.14f), Color("Oscuro", "#2B3036"));
            Transform keyboard = Model(content, "Keyboard_02.prefab", new Vector3(0.58f, Top, 0.6f));
            Material dirtMaterial = Color("Polvo", "#8A7758B0");
            GameObject[] screenDirt = Dirt(content, dirtMaterial, new Vector3(0.6f, Top + 0.235f, 0.885f), new Vector2(0.46f, 0.22f), 8, true);
            GameObject[] keyDirt = Dirt(content, dirtMaterial, new Vector3(0.58f, Top + 0.02f, 0.6f), new Vector2(0.28f, 0.1f), 5, false);
            RubSurface screenRub = Rub(content, "Limpiar pantalla", new Vector3(0.6f, Top + 0.235f, 0.87f), new Vector3(0.62f, 0.37f, 0.12f), new[] { cloth }, 0.8f, screenDirt);
            RubSurface keyRub = Rub(content, "Limpiar teclado", new Vector3(0.58f, Top + 0.04f, 0.6f), new Vector3(0.36f, 0.1f, 0.17f), new[] { cloth, brush }, 0.6f, keyDirt);

            // Tablero de herramientas con siluetas.
            Shape(content, "Tablero herramientas", PrimitiveType.Cube, new Vector3(0f, Top + 0.36f, 1.0f), new Vector3(0.56f, 0.32f, 0.02f), Color("Tablero", "#39607A"));
            ToolItem screwdriver = Screwdriver(content, new Vector3(0.62f, Top, 0.44f));
            ToolItem crimper = Crimper(content, new Vector3(0.62f, Top, 0.32f));
            Transform screwdriverSlot = Node(content, "Espacio destornillador", new Vector3(0f, Top + 0.44f, 0.975f));
            Transform crimperSlot = Node(content, "Espacio ponchadora", new Vector3(0f, Top + 0.3f, 0.97f), new Vector3(-90f, 0f, 0f));

            DropZone coverZone = Home(content, cover, coverSlot, new Vector3(0.46f, 0.46f, 0.26f));
            At(cover, new Vector3(-0.58f, Top + 0.015f, 0.47f), new Vector3(90f, 0f, 0f));
            (string id, DropZone zone, RubSurface surface, Highlighter glow)[] steps =
            {
                ("SIS.T5.E01", coverZone, null, cover.GetComponent<Highlighter>()),
                ("SIS.T5.E02", Home(content, usb, usbSlot, new Vector3(0.18f, 0.16f, 0.14f)), null, usb.GetComponent<Highlighter>()),
                ("SIS.T5.E03", Home(content, cable, cableSlot, new Vector3(0.28f, 0.2f, 0.2f)), null, cable.GetComponent<Highlighter>()),
                ("SIS.T5.E04", null, screenRub, Glow(monitor.gameObject)),
                ("SIS.T5.E05", null, keyRub, Glow(keyboard.gameObject)),
                ("SIS.T5.E06", Home(content, screwdriver, screwdriverSlot, new Vector3(0.34f, 0.13f, 0.2f)), null, screwdriver.GetComponent<Highlighter>()),
                ("SIS.T5.E07", Home(content, crimper, crimperSlot, new Vector3(0.34f, 0.13f, 0.2f)), null, crimper.GetComponent<Highlighter>())
            };
            Set(task, "steps", steps.Select(s => new ClosingStep { eventId = s.id, zone = s.zone, surface = s.surface, highlight = s.glow }).ToArray());

            RectTransform canvas = Canvas(content, "Boton finalizar", new Vector3(0.58f, 1.42f, 1.02f), new Vector2(330, 110), new Vector3(0f, 26f, 0f));
            Set(task, "finishButton", Button(canvas, "Finalizar", Vector2.zero, new Vector2(320, 96), ButtonStyle.Primary, 40));
            Set(task, "runningOnly", new[] { canvas.gameObject });
            Set(task, "pendingWarning", "Aún quedan cosas por ordenar. Mira lo que brilla.");
            return task;
        }

        private static DropZone Home(Transform content, ToolItem item, Transform slot, Vector3 size) =>
            Zone(content, "Zona " + item.name, slot.localPosition, size, new[] { item }, new[] { slot }, Silhouette(item, slot), true);

        /// <summary>Separa una pieza del modelo para poder tomarla y guarda el lugar donde encaja.</summary>
        private static ToolItem Part(Transform parent, Transform model, string pieceName, string display, out Transform slot, string detail = null)
        {
            Transform piece = model.GetComponentsInChildren<Transform>().First(t => t.name == pieceName);
            Transform node = Node(parent, display, Vector3.zero);
            node.position = piece.GetComponent<Renderer>().bounds.center;
            piece.SetParent(node, true);
            slot = Node(parent, "Espacio " + display, node.localPosition);
            return Item(node, display, null, detail);
        }

        private static GameObject[] Dirt(Transform parent, Material material, Vector3 center, Vector2 area, int count, bool vertical)
        {
            var random = new System.Random(7);
            return Enumerable.Range(0, count).Select(i =>
            {
                float a = (float)(random.NextDouble() - 0.5) * area.x;
                float b = (float)(random.NextDouble() - 0.5) * area.y;
                float size = 0.06f + (float)random.NextDouble() * 0.06f;
                Vector3 offset = vertical ? new Vector3(a, b, 0f) : new Vector3(a, 0f, b);
                Vector3 scale = vertical ? new Vector3(size, size * 0.7f, 0.004f) : new Vector3(size, 0.004f, size * 0.7f);
                return Shape(parent, "Suciedad", PrimitiveType.Sphere, center + offset, scale, material);
            }).ToArray();
        }
    }
}
