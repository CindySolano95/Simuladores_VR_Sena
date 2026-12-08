using System.Linq;
using Sena.EditorTools;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.UiKit;
using static Sena.EditorTools.SceneKit;
using static Sena.Modulo.Sistemas.Editor.ModelKit;
using Highlighter = Sena.Interaction.Highlighter;

namespace Sena.Modulo.Sistemas.Editor
{
    /// <summary>Estación de mantenimiento preventivo: el equipo se abre acostado, con la tapa hacia arriba.</summary>
    public static partial class SistemasSceneBuilder
    {
        private const float CaseSize = 0.48f;

        private static PreventiveMaintenanceTask BuildMaintenance(Transform station)
        {
            PreventiveMaintenanceTask task = Setup<PreventiveMaintenanceTask>(station, 3, _workshop, out Transform content);

            // Superficies para elegir.
            Model(content, "tapete antiestatico.fbx", new Vector3(0f, Top, 0.6f), 0.62f, new Vector3(0f, 90f, 0f)).localScale = new Vector3(1f, 1f, 2f);
            Shape(content, "Lamina metalica", PrimitiveType.Cube, new Vector3(0.62f, Top + 0.004f, 0.72f), new Vector3(0.4f, 0.008f, 0.46f), Color("Metal", "#B9BEC2"));
            Shape(content, "Pedestal", PrimitiveType.Cube, new Vector3(0f, 0.4f, 1.38f), new Vector3(0.56f, 0.8f, 0.56f), Color("Pedestal", "#4B5560"));
            SafeButton mat = SurfaceButton(content, "Alfombrilla antiestática", new Vector3(0f, Top + 0.32f, 0.62f));
            SafeButton metal = SurfaceButton(content, "Lámina metálica", new Vector3(0.6f, Top + 0.32f, 0.7f));

            // Equipo acostado.
            Transform computer = Node(content, "Equipo", new Vector3(0f, 0.8f, 1.38f));
            Transform model = Model(computer, "chasis.fbx", Vector3.zero, CaseSize, new Vector3(0f, 0f, -90f));
            float height = BoundsOf(model).size.y;
            Transform cover = model.GetComponentsInChildren<Transform>().First(t => t.name == "Door");
            Transform coverNode = Node(computer, "Tapa", Vector3.zero);
            coverNode.position = cover.GetComponent<Renderer>().bounds.center;
            cover.SetParent(coverNode, true);

            // Herramientas a la izquierda.
            ToolItem brush = Brush(content, new Vector3(-0.42f, Top, 0.4f), 0f);
            ToolItem air = Tool(content, "aire comprimido.fbx", "Aire comprimido", new Vector3(-0.72f, Top, 0.66f), 0.2f);
            ToolItem cloth = Tool(content, "paño.fbx", "Paño con alcohol", new Vector3(-0.62f, Top, 0.4f), 0.14f);
            ToolItem paste = PasteTube(content, new Vector3(-0.4f, Top, 0.8f));
            ToolItem screwdriver = Tool(content, "precision screwdriver.fbx", "Destornillador de precisión", new Vector3(-0.56f, Top + 0.02f, 0.68f), 0.24f, new Vector3(0f, 0f, -90f), new Vector3(0f, -0.12f, 0f));
            Shape(content, "Soporte destornillador", PrimitiveType.Cylinder, new Vector3(-0.56f, Top + 0.025f, 0.68f), new Vector3(0.06f, 0.025f, 0.06f), Color("Oscuro", "#2B3036"));

            // Polvo y tornillos sobre la tapa.
            Transform caseContent = Node(computer, "Carcasa", Vector3.zero);
            GameObject[] dirt = Dirt(caseContent, Color("Polvo", "#8A7758B0"), new Vector3(0f, height + 0.003f, 0f), new Vector2(0.34f, 0.34f), 10, false);
            RubSurface dust = Rub(caseContent, "Polvo", new Vector3(0f, height + 0.08f, 0f), new Vector3(0.46f, 0.18f, 0.46f), new[] { brush, air }, 1f, dirt);
            Vector3[] spots = { new Vector3(-0.17f, height, -0.15f), new Vector3(0.17f, height, 0.15f), new Vector3(0.17f, height, -0.15f) };
            HoldTarget[] screws = spots.Select((spot, i) => Screw(caseContent, i + 1, spot, screwdriver)).ToArray();

            // Recipiente de tornillos y cierre.
            Vector3 bin = new Vector3(0.44f, Top, 0.36f);
            Model(content, "caja de tornillos.fbx", bin, 0.16f, new Vector3(0f, 180f, 0f));
            GameObject[] stored = Enumerable.Range(0, 3).Select(i =>
                Shape(content, "Tornillo guardado", PrimitiveType.Cylinder, bin + new Vector3((i - 1) * 0.02f, 0.014f, 0f), new Vector3(0.012f, 0.008f, 0.012f), Color("Metal", "#B9BEC2"))).ToArray();
            RectTransform label = Tag(content, "PC 1 · Tornillos", bin + new Vector3(0f, 0.03f, -0.09f), new Vector3(30f, 0f, 0f));
            RectTransform closing = Canvas(content, "Cierre", new Vector3(0.6f, 1.22f, 0.62f), new Vector2(360, 190), new Vector3(0f, 40f, 0f));
            SafeButton labelButton = Button(closing, "Etiquetado de partes", new Vector2(0, 52), new Vector2(450, 92), ButtonStyle.Primary, 34);
            SafeButton finish = Button(closing, "Terminar", new Vector2(0, -52), new Vector2(450, 92), ButtonStyle.Primary, 34);

            // Memoria RAM dentro del equipo.
            ToolItem memory = Part(computer, model, "ram_LP", "Memoria RAM", out Transform memorySlot, "DDR4 · 8 GB");
            Vector3 memoryPosition = memory.transform.localPosition;
            BoxCollider memoryBox = memory.GetComponent<BoxCollider>();
            memoryBox.size = new Vector3(memoryBox.size.x * 0.8f, 0.05f, 0.03f);
            // Liberada queda flotando sobre el equipo, al alcance de la mano; la zona llega hasta allí.
            Vector3 raised = new Vector3(memoryPosition.x, height + 0.05f, memoryPosition.z);
            DropZone socket = Zone(computer, "Zona RAM", (memoryPosition + raised) / 2f, new Vector3(0.24f, raised.y - memoryPosition.y + 0.14f, 0.2f), new[] { memory }, new[] { memorySlot }, Silhouette(memory, memorySlot), true);
            GameObject mark = Node(computer, "Marca RAM", raised).gameObject;
            Tag(mark.transform, "Toca para liberar la RAM", new Vector3(0f, 0.05f, 0f), new Vector3(15f, 0f, 0f));
            Shape(mark.transform, "Esfera", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.036f, Mat("Marca", "Universal Render Pipeline/Unlit", new Color32(0xFD, 0xC3, 0x00, 0xFF)));
            SphereCollider markCollider = mark.AddComponent<SphereCollider>();
            markCollider.isTrigger = true;
            markCollider.radius = 0.045f;

            HardwareAnomaly[] anomalies =
            {
                BuildPaste(computer, model, cloth, paste),
                BuildDrive(computer, height),
                BuildCapacitor(computer)
            };

            Set(task, "computer", computer);
            Set(task, "matSpot", Node(content, "Punto alfombrilla", new Vector3(0f, Top + 0.008f, 0.6f)));
            Set(task, "matButton", mat);
            Set(task, "metalButton", metal);
            Set(task, "caseContent", caseContent.gameObject);
            Set(task, "dust", dust);
            Set(task, "screws", screws);
            Set(task, "storedScrews", stored);
            Set(task, "cover", coverNode);
            Set(task, "coverRest", Node(content, "Punto tapa", new Vector3(0f, 0.82f, 1.38f)));
            Set(task, "brushHighlight", brush.GetComponent<Highlighter>());
            Set(task, "screwdriverHighlight", screwdriver.GetComponent<Highlighter>());
            Set(task, "memory", memory);
            Set(task, "memoryHighlight", memory.GetComponent<Highlighter>());
            Set(task, "memoryMark", mark.AddComponent<TouchTarget>());
            Set(task, "memoryRaised", Node(computer, "RAM liberada", raised));
            Set(task, "memorySocket", socket);
            Set(task, "anomalies", anomalies);
            Set(task, "closingRoot", closing.gameObject);
            Set(task, "labelButton", labelButton);
            Set(task, "label", label.gameObject);
            Set(task, "finishButton", finish);
            return task;
        }

        private static SafeButton SurfaceButton(Transform content, string text, Vector3 position)
        {
            RectTransform canvas = Canvas(content, "Superficie " + text, position, new Vector2(360, 100), new Vector3(25f, position.x * 50f, 0f));
            return Button(canvas, text, Vector2.zero, new Vector2(480, 92), ButtonStyle.Primary, 32);
        }

        private static ToolItem PasteTube(Transform content, Vector3 rest)
        {
            Transform node = Node(content, "Pasta termica", Vector3.zero);
            Shape(node, "Tubo", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.026f, 0.045f, 0.026f), Color("Panel claro", "#E9E6DE"));
            Shape(node, "Punta tubo", PrimitiveType.Cylinder, new Vector3(0f, -0.055f, 0f), new Vector3(0.009f, 0.012f, 0.009f), Color("Oscuro", "#2B3036"));
            ToolItem item = Item(node, "Pasta térmica", new Vector3(0f, -0.065f, 0f));
            return At(item, rest + Vector3.up * 0.07f, Vector3.zero);
        }

        private static HoldTarget Screw(Transform parent, int number, Vector3 position, ToolItem tool)
        {
            Transform node = Node(parent, "Tornillo " + number, position);
            SphereCollider trigger = node.gameObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.06f;
            Transform head = Node(node, "Cabeza", Vector3.up * 0.004f);
            Shape(head, "Disco", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.026f, 0.004f, 0.026f), Color("Metal", "#B9BEC2"));
            Shape(head, "Ranura", PrimitiveType.Cube, Vector3.up * 0.004f, new Vector3(0.022f, 0.002f, 0.004f), Color("Oscuro", "#2B3036"));
            RectTransform canvas = Canvas(node, "Numero", new Vector3(0f, 0.012f, -0.045f), new Vector2(80, 80), new Vector3(60f, 0f, 0f), 0.0006f, false);
            Panel(canvas, "CM_marcador_numero_base", Vector2.zero, new Vector2(80, 80));
            Label(canvas, number.ToString(), Vector2.zero, new Vector2(70, 70), 50, TMPro.TextAlignmentOptions.Center, true, UiAtlas.Theme.attention);

            HoldTarget target = node.gameObject.AddComponent<HoldTarget>();
            Set(target, "tool", tool);
            Set(target, "seconds", 1.5f);
            Set(target, "requireVertical", true);
            Set(target, "spinner", head);
            return target;
        }

        /// <summary>Botón para señalar un componente, con el contenido propio de su falla.</summary>
        private static T Anomaly<T>(Transform computer, string name, Vector3 position, string instruction, out Transform fault, out Transform repair) where T : HardwareAnomaly
        {
            Transform node = Node(computer, "Falla " + name, Vector3.zero);
            fault = Node(node, "Con falla", Vector3.zero);
            repair = Node(node, "Reparacion", Vector3.zero);
            RectTransform canvas = Canvas(node, "Senalar", new Vector3(position.x, 0.26f, position.z - 0.05f), new Vector2(230, 64), new Vector3(50f, 0f, 0f), 0.0006f);
            T anomaly = node.gameObject.AddComponent<T>();
            Set(anomaly, "pointButton", Button(canvas, name, Vector2.zero, new Vector2(290, 72), ButtonStyle.Primary, 30));
            Set(anomaly, "faultVisual", fault.gameObject);
            Set(anomaly, "repairContent", repair.gameObject);
            Set(anomaly, "repairInstruction", instruction);
            return anomaly;
        }

        private static HardwareAnomaly BuildPaste(Transform computer, Transform model, ToolItem cloth, ToolItem tube)
        {
            Transform cooler = model.GetComponentsInChildren<Transform>().First(t => t.name == "cooler_LP");
            Bounds bounds = cooler.GetComponent<Renderer>().bounds;
            Vector3 center = computer.InverseTransformPoint(bounds.center);
            ThermalPasteAnomaly anomaly = Anomaly<ThermalPasteAnomaly>(computer, "Disipador", center,
                "Hay exceso de pasta térmica. Límpiala con el paño y aplica pasta nueva.", out Transform fault, out Transform repair);

            Material gray = Color("Pasta", "#D5D8DA");
            for (int i = 0; i < 7; i++)
            {
                Vector3 around = Quaternion.Euler(0f, i * 51f, 0f) * Vector3.forward * (bounds.extents.z * 1.02f);
                Shape(fault, "Exceso", PrimitiveType.Sphere, center + around + Vector3.up * 0.01f, new Vector3(0.03f, 0.016f, 0.024f), gray);
            }
            Vector3 plate = new Vector3(center.x, center.y, center.z);
            Shape(repair, "Procesador", PrimitiveType.Cube, plate, new Vector3(0.06f, 0.008f, 0.06f), Color("Metal", "#B9BEC2"));
            GameObject[] dirt = Dirt(repair, gray, plate + Vector3.up * 0.006f, new Vector2(0.03f, 0.03f), 4, false);
            foreach (GameObject spot in dirt) spot.transform.localScale = new Vector3(0.03f, 0.008f, 0.024f);
            RubSurface old = Rub(repair, "Pasta vieja", plate + Vector3.up * 0.04f, new Vector3(0.16f, 0.12f, 0.16f), new[] { cloth }, 0.4f, dirt);
            Transform point = Node(repair, "Pasta nueva", plate + Vector3.up * 0.008f);
            SphereCollider trigger = point.gameObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.07f;
            Shape(point, "Guia", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.022f, 0.006f, 0.022f), Ghost);
            HoldTarget target = point.gameObject.AddComponent<HoldTarget>();
            Set(target, "tool", tube);
            Set(target, "seconds", 1.2f);
            Set(target, "tipRadius", 0.08f);
            Set(anomaly, "oldPaste", old);
            Set(anomaly, "newPaste", target);
            Set(anomaly, "cooler", cooler.gameObject);
            return anomaly;
        }

        private static HardwareAnomaly BuildDrive(Transform computer, float height)
        {
            Vector3 place = new Vector3(0.05f, height - 0.012f, -0.14f);
            LooseDriveAnomaly anomaly = Anomaly<LooseDriveAnomaly>(computer, "Unidad SSD", place,
                "La unidad SSD está floja. Retírala, revísala y conéctala en la silueta.", out Transform fault, out Transform repair);
            ToolItem drive = Drive(fault, "Unidad SSD", "SATA · 480 GB");
            Transform slot = Node(repair, "Espacio SSD", place);
            DropZone socket = Zone(repair, "Zona SSD", place, new Vector3(0.2f, 0.16f, 0.16f), new[] { drive }, new[] { slot }, Silhouette(drive, slot), true);
            At(drive, place + new Vector3(-0.04f, 0.003f, 0.01f), new Vector3(0f, 24f, 2f));

            Transform healthy = Node(anomaly.transform, "Sin falla", place);
            DriveShape(healthy);
            Set(anomaly, "healthyVisual", healthy.gameObject);
            Set(anomaly, "drive", drive);
            Set(anomaly, "socket", socket);
            return anomaly;
        }

        private static ToolItem Drive(Transform parent, string display, string detail)
        {
            Transform node = Node(parent, display, Vector3.zero);
            DriveShape(node);
            return Item(node, display, null, detail);
        }

        private static void DriveShape(Transform node)
        {
            Shape(node, "Cuerpo", PrimitiveType.Cube, Vector3.zero, new Vector3(0.1f, 0.01f, 0.07f), Color("SSD", "#1F5FA8"));
            Shape(node, "Etiqueta", PrimitiveType.Cube, Vector3.up * 0.0055f, new Vector3(0.07f, 0.001f, 0.045f), Color("Panel claro", "#E9E6DE"));
        }

        private static HardwareAnomaly BuildCapacitor(Transform computer)
        {
            Vector3 place = new Vector3(-0.17f, 0.04f, 0.05f);
            CapacitorAnomaly anomaly = Anomaly<CapacitorAnomaly>(computer, "Condensadores", place,
                "Hay un condensador abombado. Regístralo para mantenimiento correctivo.", out Transform fault, out Transform repair);
            for (int i = 0; i < 3; i++)
            {
                Vector3 position = place + new Vector3(0f, 0f, (i - 1) * 0.032f);
                Shape(anomaly.transform, "Condensador", PrimitiveType.Cylinder, position, new Vector3(0.022f, 0.018f, 0.022f), Color("Oscuro", "#2B3036"));
                Shape(anomaly.transform, "Tope", PrimitiveType.Cylinder, position + Vector3.up * 0.0185f, new Vector3(0.02f, 0.001f, 0.02f), Color("Metal", "#B9BEC2"));
            }
            Shape(fault, "Abombado", PrimitiveType.Sphere, place + Vector3.up * 0.018f, new Vector3(0.03f, 0.028f, 0.03f), Color("Condensador abombado", "#9A5B2A"));
            RectTransform canvas = Canvas(repair, "Registro falla", place + new Vector3(0.1f, 0.2f, 0f), new Vector2(480, 90), new Vector3(30f, 0f, 0f), 0.0007f);
            Set(anomaly, "reportButton", Button(canvas, "Requiere mantenimiento correctivo", Vector2.zero, new Vector2(640, 92), ButtonStyle.Primary, 30));
            return anomaly;
        }
    }
}
