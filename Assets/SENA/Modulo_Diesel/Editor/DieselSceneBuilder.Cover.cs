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
    /// <summary>Estación 3: motor bajo e inclinado hacia la persona, llaves a la izquierda y bandeja de piezas a la derecha.</summary>
    public static partial class DieselSceneBuilder
    {
        // La tapa queda a la altura del pecho y se ve de frente.
        private const float BlockTilt = -20f;
        // Pasar la llave por encima de un perno no es apoyarla.
        private const float ContactSettleSeconds = 0.3f;
        // La copa encaja bajando la llave sobre el perno, de arriba hacia abajo, como en el taller.
        private const float BoltSeatDepth = 0.03f;
        // Mientras gira, el perno va saliendo.
        private const float BoltRise = 0.012f;

        private static ValveCoverTask BuildCover(Transform station)
        {
            ValveCoverTask task = Setup<ValveCoverTask>(station, 3, out Transform content, 0.5f);
            GlovesOn(content);
            Transform block = TiltedEngine(content, out ArtModel engine);
            Vector3 seat = PlaceOf(block, engine.Anchor("SLOT_TAPA_VALVULAS"));
            Fixed(block, "junta_tapa", seat);
            ToolItem cover = Tool(content, "tapa_valvulas", "Tapa de válvulas", Vector3.zero);
            cover.transform.SetParent(block, false);
            cover.transform.localPosition = seat + Vector3.up * 0.004f;
            cover.transform.localEulerAngles = new Vector3(0f, 180f, 0f);

            // Llaves, paño y aire, en el borde cercano del carro.
            ArtModel cart = Furniture(content, "carro_herramientas", new Vector3(-0.82f, 0f, 0f), -90f);
            float cartTop = PlaceOf(content, cart.Anchor("ANC_ZONA_CARGA")).y;
            Vector3 OnLeft(float x, float z) => new Vector3(-x, cartTop, z);
            ToolItem wrench = Tool(content, "llave_mm", "Llave 13 mm", OnLeft(0.68f, 0.14f), 90f);
            ToolItem wrongWrench = Tool(content, "llave_pulgadas", "Llave 1/2 pulgada", OnLeft(0.68f, 0.28f), 90f);
            ToolItem cloth = Tool(content, "pano_taller", "Paño", OnLeft(0.7f, -0.04f), 90f);
            ToolItem airGun = Tool(content, "pistola_aire", "Aire comprimido", OnLeft(0.7f, -0.24f), 90f);
            Tag(content, "13 mm", OnLeft(0.68f, 0.09f) + Vector3.up * 0.015f, new Vector3(60f, -90f, 0f), 0.0004f);
            Tag(content, "1/2 in", OnLeft(0.68f, 0.23f) + Vector3.up * 0.015f, new Vector3(60f, -90f, 0f), 0.0004f);
            ParticleSystem airJet = Particles(airGun.Tip, "Aire", new Color32(0xE6, 0xF4, 0xFA, 0x60), 40f, 0.25f, 1.2f, 0.012f, 0f, 6f);

            // La suciedad va pegada a la tapa.
            float top = seat.y + 0.074f;
            GameObject[] dirt = Grime(cover.transform, new Vector2(0.44f, 0.16f), 0.066f, 14);
            RubSurface cleaning = Rub(block, "Suciedad", new Vector3(0f, top + 0.02f, seat.z), new Vector3(0.54f, 0.12f, 0.28f), new[] { cloth, airGun }, 1f, dirt);

            Vector3[] boltPlaces = Anchors(engine, "SLOT_PERNO_", 8).Select(a => PlaceOf(block, a)).ToArray();
            float tipRadius = BoltTipRadius(boltPlaces);
            HoldTarget[] bolts = boltPlaces.Select(p => Bolt(block, p, NumberPlace(p, boltPlaces), wrench, tipRadius)).ToArray();
            HoldTarget wrongContact = WrongWrenchContact(block, boltPlaces, wrongWrench);

            ArtModel trayCart = Furniture(content, "carro_herramientas", new Vector3(0.82f, 0f, 0f), 90f);
            Vector3 trayPlace = new Vector3(0.74f, PlaceOf(content, trayCart.Anchor("ANC_ZONA_CARGA")).y, 0f);
            ArtModel trayModel = Fixed(content, "bandeja_piezas", trayPlace, 90f);
            Transform coverSlot = trayModel.Anchor("SLOT_PIEZA");
            DropZone tray = Zone(content, "Zona bandeja", trayPlace + Vector3.up * 0.12f, new Vector3(0.36f, 0.3f, 0.62f), new[] { cover }, new[] { coverSlot }, Silhouette(cover, coverSlot), true);
            GameObject[] stored = Anchors(trayModel, "SLOT_PERNO_", 8)
                .Select(a => _art.Model(a, _contract.Find("perno_tapa"), Vector3.zero, new Vector3(90f, 0f, 0f)).Node.gameObject).ToArray();
            Transform hinge = trayModel.Anchor("PZ_tapa_bandeja");
            hinge.localEulerAngles = new Vector3(-100f, 0f, 0f);

            Transform spots = Node(block, "Revisar la junta", seat);
            RectTransform closing = Canvas(content, "Cierre", trayPlace + new Vector3(0.1f, 0.56f, 0f), new Vector2(560, 280), new Vector3(0f, 90f, 0f), 0.0008f);
            Panel(closing, "CM_pnl_tablero_9s", Vector2.zero, closing.sizeDelta);

            Set(task, "parameters", DieselData.Parameters);
            Set(task, "hands", new[] { _left, _right });
            Set(task, "engine", engine.Node);
            Set(task, "wrench", wrench);
            Set(task, "wrongWrench", wrongWrench);
            Set(task, "wrongContact", wrongContact);
            Set(task, "dirt", cleaning);
            Set(task, "cloth", cloth);
            Set(task, "airGun", airGun);
            Set(task, "airJet", airJet.gameObject);
            Set(task, "bolts", bolts);
            Set(task, "numbers", bolts.Select(b => b.GetComponentInChildren<TextMeshProUGUI>(true)).ToArray());
            Set(task, "boltHeads", bolts.Select(b => b.transform.Find("Cabeza")).ToArray());
            Set(task, "storedBolts", stored);
            Set(task, "guide", WrenchGuide(block, wrench));
            Set(task, "cover", cover);
            Set(task, "tray", tray);
            Set(task, "gasketRoot", spots.gameObject);
            // La marca roja está a la derecha de la persona.
            Set(task, "gasketSpots", new[] { -0.17f, 0f, 0.17f }.Select(x => Spot(spots, new Vector3(x, 0.05f, -0.1f))).ToArray());
            Set(task, "wornSpot", 2);
            Set(task, "lidHinge", hinge);
            Set(task, "closingRoot", closing.gameObject);
            Set(task, "labelButton", Button(closing, "Etiquetado de piezas", new Vector2(0, 62), new Vector2(500, 104), ButtonStyle.Primary, 36));
            Set(task, "finishButton", Button(closing, "Finalizar", new Vector2(0, -62), new Vector2(500, 104), ButtonStyle.Secondary, 36));
            Set(task, "label", Tag(content, "Motor diésel · Tapa y 8 pernos", trayPlace + new Vector3(-0.17f, 0.06f, 0f), new Vector3(30f, 90f, 0f), 0.0007f).gameObject);
            SetHints(task,
                Hint("MOT.T3.E01", wrench), Hint("MOT.T3.E02", cloth), Hint("MOT.T3.E02", airGun),
                Hint("MOT.T3.E03", wrench), Hint("MOT.T3.E06", cover), Hint("MOT.T3.E07", Glow(hinge.gameObject)));
            return task;
        }

        /// <summary>El motor se apoya en su borde cercano y atrás lo levantan dos soportes.</summary>
        private static Transform TiltedEngine(Transform content, out ArtModel engine)
        {
            ArtModel bench = Furniture(content, "banco_bajo", new Vector3(0f, 0f, 0.79f));
            float benchTop = PlaceOf(content, bench.Anchor("SLOT_MOTOR")).y;
            Transform block = Node(content, "Motor inclinado", new Vector3(0f, benchTop, 0.48f), new Vector3(BlockTilt, 0f, 0f));
            engine = Furniture(block, "motor_diesel", new Vector3(0f, 0f, 0.3f));
            foreach (float x in new[] { -0.25f, 0.25f })
                Shape(content, "Soporte del motor", PrimitiveType.Cube, new Vector3(x, benchTop + 0.085f, 0.98f), new Vector3(0.06f, 0.17f, 0.06f), Color("Cable", "#2B3036"));
            return block;
        }

        // La punta de la llave solo cuenta sobre un perno si está más cerca de él que de su vecino.
        private static float BoltTipRadius(Vector3[] places)
        {
            float spacing = places.SelectMany((a, i) => places.Skip(i + 1).Select(b => Vector3.Distance(a, b))).Min();
            return Mathf.Min(0.06f, spacing * 0.45f);
        }

        // La llave de otra medida se detecta en cualquiera de los pernos: una caja que los abarca a todos.
        private static HoldTarget WrongWrenchContact(Transform block, Vector3[] boltPlaces, ToolItem wrongWrench)
        {
            var area = new Bounds(boltPlaces[0], Vector3.zero);
            foreach (Vector3 place in boltPlaces) area.Encapsulate(place);
            Vector3 size = area.size + Vector3.one * 0.08f;
            return Contact(Node(block, "Llave de otra medida", area.center), wrongWrench, size, size.magnitude * 0.5f);
        }

        // Los pernos van por parejas muy juntas: cada número se aparta del vecino y queda por encima de la tapa.
        private static Vector3 NumberPlace(Vector3 bolt, Vector3[] places)
        {
            Vector3 neighbour = places.Where(p => p != bolt).OrderBy(p => (p - bolt).sqrMagnitude).First();
            return new Vector3(0.034f, 0.042f, 0.01f * Mathf.Sign(bolt.z - neighbour.z));
        }

        private static HoldTarget Bolt(Transform block, Vector3 position, Vector3 numberPlace, ToolItem wrench, float tipRadius)
        {
            CoverParameters settings = DieselData.Parameters.cover;
            Transform node = Node(block, "Perno", position);
            Transform head = Node(node, "Cabeza", Vector3.down * ArtFittings.BoltHeadMiddle);
            _art.Model(head, _contract.Find("perno_tapa"), Vector3.zero);
            RectTransform canvas = Canvas(node, "Numero", numberPlace, new Vector2(80, 80), new Vector3(75f, 0f, 0f), 0.00045f, false);
            Panel(canvas, "CM_marcador_numero_base", Vector2.zero, new Vector2(80, 80));
            Label(canvas, "", Vector2.zero, new Vector2(70, 70), 50, TextAlignmentOptions.Center, true, UiAtlas.Theme.attention);

            // La zona sube por encima del perno para ver llegar la llave desde arriba.
            HoldTarget target = Contact(node, wrench, new Vector3(0.08f, 0.13f, 0.08f), tipRadius, Vector3.up * 0.035f);
            Set(target, "seatDepth", BoltSeatDepth);
            Set(target, "seconds", settings.secondsPerBolt);
            Set(target, "requireVertical", true);
            Set(target, "maxTilt", settings.maxTilt);
            Set(target, "axis", node);
            Set(target, "spinner", head);
            Set(target, "spinnerRise", BoltRise);
            return target;
        }

        private static HoldTarget Contact(Transform node, ToolItem tool, Vector3 size, float tipRadius, Vector3 center = default)
        {
            BoxCollider trigger = node.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = size;
            trigger.center = center;
            HoldTarget target = node.gameObject.AddComponent<HoldTarget>();
            Set(target, "tool", tool);
            Set(target, "tipRadius", tipRadius);
            Set(target, "settleSeconds", ContactSettleSeconds);
            return target;
        }

        /// <summary>Silueta de la llave sobre el perno que sigue: baja hasta encajar y gira en el sentido en que se afloja.</summary>
        private static Transform WrenchGuide(Transform block, ToolItem wrench)
        {
            Transform guide = Node(block, "Guia de la llave", Vector3.zero);
            Transform lowering = Node(guide, "Bajada", Vector3.zero);
            Set(lowering.gameObject.AddComponent<Plunge>(), "height", BoltSeatDepth + 0.03f);
            Transform turn = Node(lowering, "Giro", Vector3.zero);
            Set(turn.gameObject.AddComponent<Spin>(), "degreesPerSecond", -60f);
            Silhouette(wrench, Node(turn, "Llave", -wrench.transform.InverseTransformPoint(wrench.Tip.position)));
            return guide;
        }

        private static SafeButton Spot(Transform parent, Vector3 position)
        {
            RectTransform canvas = Canvas(parent, "Zona de la junta", position, new Vector2(240, 80), new Vector3(35f, 0f, 0f), 0.0005f);
            return Button(canvas, "Señalar", Vector2.zero, new Vector2(230, 76), ButtonStyle.Primary, 32);
        }

        /// <summary>Manchas de polvo y aceite repartidas siempre igual sobre una superficie.</summary>
        private static GameObject[] Grime(Transform parent, Vector2 area, float height, int count, float smallest = 0.03f)
        {
            Transform node = Node(parent, "Manchas", Vector3.zero);
            Material dust = Color("Polvo", "#8A7758C0"), oil = Color("Aceite", "#2A2118D0");
            return Enumerable.Range(0, count).Select(i =>
            {
                // Una fila a cada lado, con un corrimiento fijo para que no se vean alineadas.
                float x = ((i / 2 + 0.5f) / (count / 2f) - 0.5f) * area.x;
                float z = (i % 2 == 0 ? -0.5f : 0.5f) * area.y * (0.6f + 0.35f * Mathf.Abs(Mathf.Sin(i * 2.4f)));
                float size = smallest * (1f + 0.83f * Mathf.Abs(Mathf.Sin(i * 1.7f)));
                return Shape(node, "Mancha", PrimitiveType.Cylinder, new Vector3(x, height, z), new Vector3(size * 1.4f, 0.001f, size), i % 3 == 0 ? oil : dust, new Vector3(0f, i * 40f, 0f));
            }).ToArray();
        }
    }
}
