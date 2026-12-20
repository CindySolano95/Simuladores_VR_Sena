using System.Linq;
using Sena.EditorTools;
using Sena.Interaction;
using Sena.Runtime;
using TMPro;
using UnityEngine;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.UiKit;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>Estación 2: motor sobre la mesa elevadora, materiales en el carro y estante de limpieza a la izquierda.</summary>
    public static partial class DieselSceneBuilder
    {
        private static TechnicalInspectionTask BuildInspection(Transform station)
        {
            InspectionParameters settings = DieselData.Parameters.inspection;
            // El motor es alto: el panel queda delante y los avisos, por encima.
            TechnicalInspectionTask task = Setup<TechnicalInspectionTask>(station, 2, out Transform content, 0.5f);
            ArtModel bench = Furniture(content, "banco_pruebas", new Vector3(0f, 0f, 0.95f));
            ArtModel engine = Furniture(content, "motor_diesel", PlaceOf(content, bench.Anchor("SLOT_MOTOR")));
            CloseCover(content, engine);
            // Los materiales esperan sobre el carro que se preparó en la estación anterior.
            ArtModel cart = Furniture(content, "carro_herramientas", new Vector3(0.82f, 0f, 0f), 90f);
            float cartTop = PlaceOf(content, cart.Anchor("ANC_ZONA_CARGA")).y;
            foreach (Transform pulley in engine.Node.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("PZ_polea_")))
                pulley.gameObject.AddComponent<Spin>();

            // Revisión visual y elección de la zona de trabajo.
            string[] parts = { "Suministro", "Conexión del riel", "Retorno" };
            InspectionPoint[] points = parts.Select((part, i) => Point(content, engine.Anchor($"ANC_INSP_{i + 1:00}"), part)).ToArray();
            Transform zones = Node(content, "Zonas", Vector3.zero);
            Transform railAnchor = engine.Anchor("ANC_ZONA_INYECTORES");
            WorkZone[] workZones =
            {
                Area(zones, engine.Anchor("ANC_ZONA_POLEAS"), "Poleas", "¡Alto! Las poleas están girando y pueden atraparte la mano. Elige otra zona."),
                Area(zones, engine.Anchor("ANC_ZONA_ESCAPE"), "Escape", "¡Alto! El escape está caliente y puede quemarte. Elige otra zona."),
                Area(zones, railAnchor, "Riel de inyección", string.Empty)
            };
            // El riel de inyección del motor se ilumina al elegir la zona correcta.
            Set(workZones[2], "safe", true);
            Set(workZones[2], "highlight", Glow(PartOfModel(engine, "injeccion")));

            // Materiales, en el borde cercano del carro.
            Vector3 OnSide(float x, float z) => new Vector3(x, cartTop, z);
            ToolItem glasses = Tool(content, "gafas_seguridad", "Gafas de seguridad", OnSide(0.66f, 0.33f), -90f);
            ToolItem gloves = Tool(content, "guantes_nitrilo", "Guantes de nitrilo", OnSide(0.72f, 0.1f), 90f);
            Named(glasses, "Gafas", 0.11f);
            Named(gloves, "Guantes", 0.09f);
            ToolItem gauge = Gauge(content, OnSide(0.72f, -0.12f), out Transform threadVisual);
            ToolItem connector = Tool(content, "conector_obd2", "Conector OBD-II", OnSide(0.68f, -0.24f), -90f);

            // Válvula de prueba: tapón, acople, rosca y fuga.
            Transform valve = engine.Anchor("SLOT_TAPON_SCHRADER");
            ToolItem cap = Tool(content, "tapon_schrader", "Tapón de la válvula", Vector3.zero);
            cap.transform.SetPositionAndRotation(valve.position, valve.rotation);
            BoxCollider capBox = cap.GetComponent<BoxCollider>();
            capBox.size = Vector3.Max(capBox.size, Vector3.one * 0.04f);
            Transform coupleSlot = InsertSlot(content, engine.Anchor("SLOT_ACOPLE"), gauge, "Espacio acople");
            DropZone coupling = Zone(content, "Zona acople", coupleSlot.localPosition, new Vector3(0.2f, 0.22f, 0.22f), new[] { gauge }, new[] { coupleSlot }, Silhouette(gauge, coupleSlot));
            TwistRing thread = Thread(gauge.transform, threadVisual);
            // El combustible cae: el eje Y del punto mira hacia abajo.
            Transform leak = Node(content, "Goteo", PlaceOf(content, engine.Anchor("ANC_VFX_GOTEO")), new Vector3(180f, 0f, 0f));
            Particles(leak, "Combustible", new Color32(0xC9, 0x8A, 0x1B, 0xFF), 9f, 0.7f, 0.05f, 0.012f, 0.5f, 4f);

            // Escáner y puerto del banco.
            ArtModel port = Fixed(content, "puerto_obd2", PlaceOf(content, bench.Anchor("SLOT_PUERTO_OBD2")));
            Transform portSlot = InsertSlot(content, port.Anchor("SLOT_CONECTOR"), connector, "Espacio conector");
            DropZone scannerPort = Zone(content, "Zona OBD", portSlot.localPosition, new Vector3(0.18f, 0.16f, 0.2f), new[] { connector }, new[] { portSlot }, Silhouette(connector, portSlot));
            Tag(content, "Puerto OBD-II", port.Node.localPosition + new Vector3(0f, 0.06f, 0f), new Vector3(0f, 35f, 0f), 0.0005f);
            ScannerScreen scanner = Scanner(content, OnSide(0.93f, 0.3f), connector, out ArtModel scannerModel);

            ArtModel shelfModel = Furniture(content, "estante_limpieza", new Vector3(-0.975f, 0f, 0.2f), -90f, ShelfTop);
            Transform shelfSlot = shelfModel.Anchor("SLOT_MANOMETRO");
            DropZone shelf = Zone(content, "Zona estante", PlaceOf(content, shelfSlot) + Vector3.up * 0.1f, new Vector3(0.5f, 0.3f, 0.42f), new[] { gauge }, new[] { shelfSlot }, Silhouette(gauge, shelfSlot), true);
            Tag(content, "Estante de limpieza", PlaceOf(content, shelfSlot) + new Vector3(0.18f, 0.27f, 0f), new Vector3(0f, -90f, 0f), 0.0009f);

            FormField[] fields = { settings.component, settings.pressure };
            RecordForm form = Form(content, "Registro de la medición", new Vector3(-0.52f, 1.12f, 0.4f), -50f, fields, true, "Registrar");

            RunningButton(task, "finishButton", content, "Finalizar", new Vector3(0.62f, 1.32f, 0.62f), 45f);
            Set(task, "parameters", DieselData.Parameters);
            Set(task, "points", points);
            Set(task, "zonesRoot", zones.gameObject);
            Set(task, "zones", workZones);
            Set(task, "protection", new[] { Goggles(content, glasses), Gloves(content, gloves) });
            Set(task, "cap", cap);
            Set(task, "capRest", Node(content, "Lugar del tapon", OnSide(0.68f, -0.33f)));
            Set(task, "gauge", gauge);
            Set(task, "coupling", coupling);
            Set(task, "thread", thread);
            Set(task, "engine", engine.Node);
            Set(task, "hands", new[] { _left, _right });
            Set(task, "leak", leak.gameObject);
            Set(task, "connector", connector);
            Set(task, "scannerPort", scannerPort);
            Set(task, "scanner", scanner);
            Set(task, "form", form);
            Set(task, "shelf", shelf);
            Set(task, "storeInstruction", "Lleva el manómetro al estante de limpieza, a tu izquierda.");
            Set(task, "shelfHighlight", Glow(shelfModel.Node.gameObject));
            SetHints(task,
                Hint("MOT.T2.E03", glasses), Hint("MOT.T2.E03", gloves),
                Hint("MOT.T2.E04", cap), Hint("MOT.T2.E04", gauge),
                Hint("MOT.T2.E06", connector), Hint("MOT.T2.E07", Glow(scannerModel.Node.gameObject)), Hint("MOT.T2.E08", gauge));
            return task;
        }

        private static InspectionPoint Point(Transform content, Transform anchor, string part)
        {
            Transform node = Node(content, "Revisar " + part, PlaceOf(content, anchor) + new Vector3(0f, 0.02f, -0.04f));
            RectTransform canvas = Canvas(node, "Senalar", Vector3.zero, new Vector2(300, 130), default, 0.0006f);
            Panel(canvas, "CM_pnl_etiqueta_objeto_9s", new Vector2(0, 48), new Vector2(300, 50));
            Label(canvas, part, new Vector2(0, 48), new Vector2(260, 40), 26, TextAlignmentOptions.Center, true, UiAtlas.Theme.darkText);
            SafeButton button = Button(canvas, "Revisar", new Vector2(0, -22), new Vector2(230, 72), ButtonStyle.Primary, 30);
            RectTransform mark = Rect(canvas, "Revisado", new Vector2(0, -22), new Vector2(230, 72));
            Panel(mark, "CM_pnl_etiqueta_objeto_9s", Vector2.zero, new Vector2(230, 64));
            Icon(mark, "CM_marcador_revisado", new Vector2(-76, 0), 46);
            Label(mark, "Revisado", new Vector2(24, 0), new Vector2(140, 48), 28, TextAlignmentOptions.Left, true, UiAtlas.Theme.darkText);
            InspectionPoint point = node.gameObject.AddComponent<InspectionPoint>();
            Set(point, "button", button);
            Set(point, "checkedMark", mark.gameObject);
            return point;
        }

        private static WorkZone Area(Transform zones, Transform anchor, string name, string warning)
        {
            Transform node = Node(zones, "Zona " + name, PlaceOf(zones, anchor));
            // La zona se toca en la marca que se ve: más adentro, el motor detiene la mano antes de llegar.
            Vector3 mark = new Vector3(0f, 0f, -0.04f);
            SphereCollider trigger = node.gameObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = mark;
            trigger.radius = 0.09f;
            Tag(node, name, new Vector3(0f, 0.07f, -0.05f), default, 0.0005f);
            Shape(node, "Marca", PrimitiveType.Sphere, mark, Vector3.one * 0.04f, Ghost);
            WorkZone zone = node.gameObject.AddComponent<WorkZone>();
            Set(zone, "warning", warning);
            return zone;
        }

        /// <summary>Manómetro con su acople: un solo objeto con la punta en el acople.</summary>
        private static ToolItem Gauge(Transform content, Vector3 rest, out Transform threadVisual)
        {
            Transform node = Node(content, "Manometro", Vector3.zero);
            ArtModel coupler = _art.Model(node, _contract.Find("acople_manometro"), Vector3.zero);
            _art.Model(node, _contract.Find("manometro_combustible"), new Vector3(0f, 0.065f, -0.02f));
            threadVisual = coupler.Anchor("PZ_rosca_seguridad");
            return AsTool(node, "Manómetro con acople", rest, -90f, coupler.Anchor("TIP"));
        }

        private static TwistRing Thread(Transform gauge, Transform visual)
        {
            Transform node = Node(gauge, "Rosca de seguridad", Vector3.zero);
            node.SetPositionAndRotation(visual.position, visual.rotation);
            GripPoint grip = node.gameObject.AddComponent<GripPoint>();
            Set(grip, "hands", new[] { _left, _right });
            Set(grip, "radius", 0.13f);
            TwistRing ring = node.gameObject.AddComponent<TwistRing>();
            Set(ring, "visual", visual);
            Set(ring, "guide", TurnGuide(node, gauge));
            return ring;
        }

        /// <summary>Rótulo junto a la perilla y estela que da vueltas a su alrededor hacia donde se gira.</summary>
        private static GameObject TurnGuide(Transform ring, Transform gauge)
        {
            const float edge = 0.045f;
            Transform guide = Node(ring, "Guia de giro", Vector3.zero);
            // Acoplado, el manómetro queda sin giro: el rótulo mira a la persona.
            RectTransform sign = Tag(guide, "Agarra y gira", Vector3.zero, default, 0.0005f);
            float half = sign.sizeDelta.x * sign.localScale.x / 2f;
            sign.SetPositionAndRotation(ring.position + gauge.rotation * new Vector3(edge + 0.015f + half, 0f, -0.02f), gauge.rotation);

            Transform orbit = Node(guide, "Sentido", Vector3.up * 0.014f);
            Set(orbit.gameObject.AddComponent<Spin>(), "degreesPerSecond", 120f);
            for (int i = 0; i < 7; i++)
                Shape(orbit, "Estela", PrimitiveType.Sphere, Quaternion.Euler(0f, -14f * i, 0f) * Vector3.forward * edge, Vector3.one * (0.013f - 0.0014f * i), Ghost);
            return guide.gameObject;
        }

        /// <summary>Escáner de pie sobre el carro, con la pantalla hacia la persona y el conector con su cable.</summary>
        private static ScannerScreen Scanner(Transform content, Vector3 position, ToolItem connector, out ArtModel model)
        {
            Vector3 toPerson = new Vector3(-position.x, 0.45f, -position.z).normalized;
            model = _art.Model(content, _contract.Find("escaner_obd2"), position + Vector3.up * 0.11f);
            // El lado largo del equipo queda vertical y la pantalla (+Y) mira a la persona.
            model.Node.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.up, toPerson), toPerson);
            RectTransform canvas = ScannerDisplay(model.Anchor("ANC_PANTALLA"));
            ScannerScreen screen = canvas.gameObject.AddComponent<ScannerScreen>();
            Set(screen, "message", Label(canvas, "", Vector2.zero, new Vector2(200, 130), 40, TextAlignmentOptions.Center, true, UiAtlas.Theme.ink));
            GameObject spinner = Icon(canvas, "CM_spinner_estabilizando", new Vector2(0, -48), 34).gameObject;
            Set(screen, "spinner", spinner);
            Set(spinner.AddComponent<Spin>(), "axis", Vector3.back);
            Cable(content, "Cable del escaner", model.Anchor("ANC_CABLE"), connector, PartOf(connector, "ANC_CABLE"), 0.12f, position.y * 0.75f);
            return screen;
        }

        private static RectTransform ScannerDisplay(Transform anchor)
        {
            RectTransform canvas = Canvas(anchor, "Pantalla", Vector3.up * 0.002f, new Vector2(240, 160), default, 0.0004f, false);
            canvas.rotation = Quaternion.LookRotation(-anchor.up, anchor.forward);
            Panel(canvas, "M4_pantalla_escaner_obd", Vector2.zero, canvas.sizeDelta);
            return canvas;
        }
    }
}
