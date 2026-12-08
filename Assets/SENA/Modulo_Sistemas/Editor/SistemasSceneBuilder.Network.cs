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
    /// <summary>Estación de instalación en la oficina: energía, descarga a tierra, USB, BIOS, red y planilla.</summary>
    public static partial class SistemasSceneBuilder
    {
        private static NetworkSetupTask BuildNetwork(Transform station)
        {
            NetworkSetupTask task = Setup<NetworkSetupTask>(station, 2, _office, out Transform content);

            // Equipo del cliente, con el frente hacia la persona.
            Transform tower = Model(content, "chasis.fbx", new Vector3(-0.62f, Top, 0.76f), CaseSize);
            ToolItem usb = Usb(content, new Vector3(-0.16f, Top, 0.4f));
            ToolItem clip = Tool(content, "manilla.fbx", "Pinza de la pulsera", new Vector3(-0.36f, Top, 0.4f), 0.17f);
            ToolItem crimper = Crimper(content, new Vector3(0.06f, Top, 0.36f));
            ToolItem screwdriver = Screwdriver(content, new Vector3(0.06f, Top, 0.5f));

            Bounds body = BoundsOf(tower);
            Vector3 front = content.InverseTransformPoint(new Vector3(body.center.x, body.center.y, body.min.z));
            Transform clipSlot = Node(content, "Punto chasis", front + new Vector3(0.02f, -0.04f, -0.05f), new Vector3(-70f, 0f, 0f));
            DropZone ground = Zone(content, "Zona chasis", front + new Vector3(0f, -0.06f, -0.03f), new Vector3(0.22f, 0.2f, 0.18f), new[] { clip }, new[] { clipSlot }, Silhouette(clip, clipSlot), true);
            Transform usbSlot = Node(content, "Puerto USB", front + new Vector3(-0.02f, 0.14f, -0.035f), new Vector3(0f, 90f, 0f));
            DropZone port = Zone(content, "Zona USB", usbSlot.localPosition, new Vector3(0.18f, 0.14f, 0.16f), new[] { usb }, new[] { usbSlot }, Silhouette(usb, usbSlot));

            ToolItem plug = Plug(content);
            DropZone safe = Outlet(content, "Zona regulada", new Vector3(0.52f, Top + 0.17f, 0.8f), new Vector3(0.52f, Top + 0.193f, 0.828f), default, plug, true);
            DropZone noGround = Outlet(content, "Zona sin tierra", new Vector3(0.73f, Top + 0.17f, 0.8f), new Vector3(0.73f, Top + 0.17f, 0.8425f), default, plug, false);
            DropZone strip = Outlet(content, "Zona multitoma", new Vector3(0.72f, Top + 0.07f, 0.69f), new Vector3(0.71f, Top + 0.054f, 0.7f), new Vector3(90f, 0f, 0f), plug, false);
            OutletVisuals(content);

            Transform box = Toolbox(content, new Vector3(0.64f, Top, 0.4f), 0.33f, -90f);
            DropZone toolbox = Zone(content, "Zona caja", new Vector3(0.62f, Top + 0.12f, 0.4f), new Vector3(0.28f, 0.26f, 0.34f), new[] { usb, crimper, screwdriver },
                Slots(content, new Vector3(0.6f, Top + 0.07f, 0.4f), 3, 0.05f, new Vector3(0f, 90f, 0f)), null, true);

            RectTransform order = Canvas(content, "Orden de servicio", new Vector3(0.62f, 1.46f, 1.0f), new Vector2(500, 340), new Vector3(0f, 30f, 0f));
            Panel(order, "M5_orden_servicio", Vector2.zero, order.sizeDelta);
            Label(order, "<b>Orden de servicio</b>\nEquipo: PC 1\nIP: 192.168.1.10\nArranque: memoria USB", Vector2.zero, new Vector2(370, 230), 34, TextAlignmentOptions.Left, false, UiAtlas.Theme.darkText);
            SafeButton finish = Button(order, "Finalizar", new Vector2(0, -225), new Vector2(300, 88), ButtonStyle.Primary, 36);

            RectTransform screen = Monitor(content, new Vector3(0f, Top, 0.88f), "M5_pantalla_bios");
            TextMeshProUGUI message = Label(screen, "", new Vector2(0, 150), new Vector2(640, 90), 32);
            Image status = Icon(screen, "M5_estado_red_validando", new Vector2(0, 20), 110);
            RectTransform progressRoot = Rect(screen, "Instalacion", Vector2.zero, new Vector2(600, 60));
            Panel(progressRoot, "CM_barra_base_9s", Vector2.zero, new Vector2(600, 32));
            Image progress = Fill(progressRoot, "CM_barra_relleno_9s", Vector2.zero, new Vector2(600, 32), false);
            progress.color = UiAtlas.Theme.kicker;

            Set(task, "runningOnly", new[] { order.gameObject });
            Set(task, "plug", plug);
            Set(task, "strapClip", clip);
            Set(task, "usb", usb);
            Set(task, "safeOutlet", safe);
            Set(task, "unsafeOutlets", new[] { noGround, strip });
            Set(task, "chassisGround", ground);
            Set(task, "usbPort", port);
            Set(task, "toolbox", toolbox);
            Set(task, "toolboxHighlight", Glow(box.gameObject));
            Set(task, "plugHighlight", plug.GetComponent<Highlighter>());
            Set(task, "clipHighlight", clip.GetComponent<Highlighter>());
            Set(task, "usbHighlight", usb.GetComponent<Highlighter>());
            Set(task, "screenMessage", message);
            Set(task, "networkStatus", status);
            Set(task, "validatingIcon", status.sprite);
            Set(task, "connectedIcon", UiAtlas.Sprite("M5_estado_red_conectado"));
            Set(task, "progressRoot", progressRoot.gameObject);
            Set(task, "progress", progress);
            Set(task, "bootView", BootScreen(screen));
            Set(task, "addressView", AddressPanel(content));
            Set(task, "recordView", RecordPanel(content));
            Set(task, "finishButton", finish);
            return task;
        }

        private static ToolItem Plug(Transform content)
        {
            Transform node = Node(content, "Enchufe", Vector3.zero);
            // Clavija con polo a tierra, a la medida de la toma.
            Material dark = Color("Oscuro", "#2B3036");
            Material metal = Color("Metal", "#B9BEC2");
            Vector3 along = new Vector3(90f, 0f, 0f);
            Shape(node, "Cuerpo", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.034f, 0.018f, 0.032f), dark, along);
            Shape(node, "Cuello", PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.026f), new Vector3(0.021f, 0.009f, 0.021f), dark, along);
            Shape(node, "Salida", PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.043f), new Vector3(0.013f, 0.009f, 0.013f), dark, along);
            foreach (float x in new[] { -0.0068f, 0.0068f })
                Shape(node, "Pata", PrimitiveType.Cube, new Vector3(x, 0.002f, 0.026f), new Vector3(0.002f, 0.008f, 0.018f), metal);
            Shape(node, "Polo a tierra", PrimitiveType.Cylinder, new Vector3(0f, -0.009f, 0.027f), new Vector3(0.005f, 0.01f, 0.005f), metal, along);
            ToolItem plug = Item(node, "Enchufe del equipo");
            At(plug, new Vector3(0.3f, Top + 0.02f, 0.4f), Vector3.zero);

            LineRenderer line = Node(content, "Cable de energia", Vector3.zero).gameObject.AddComponent<LineRenderer>();
            line.widthMultiplier = 0.008f;
            line.sharedMaterial = Color("Oscuro", "#2B3036");
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            CableLine cable = line.gameObject.AddComponent<CableLine>();
            Set(cable, "start", Node(content, "Salida cable", new Vector3(-0.52f, Top + 0.04f, 0.74f)));
            Set(cable, "item", plug);
            Set(cable, "end", Node(plug.transform, "Union cable", new Vector3(0f, 0f, -0.05f)));
            Set(cable, "sag", 0.16f);
            Set(cable, "floor", Node(content, "Altura mesa", Vector3.up * (Top + 0.006f)));
            return plug;
        }

        /// <summary>Tres puntos eléctricos: solo el regulado es seguro.</summary>
        private static void OutletVisuals(Transform content)
        {
            Shape(content, "Panel electrico", PrimitiveType.Cube, new Vector3(0.62f, Top + 0.15f, 0.88f), new Vector3(0.42f, 0.3f, 0.02f), Color("Panel claro", "#E9E6DE"));
            Shape(content, "Marca regulada", PrimitiveType.Cube, new Vector3(0.52f, Top + 0.17f, 0.859f), new Vector3(0.1f, 0.15f, 0.022f), Color("Naranja", "#F07F1A"));
            Model(content, "Toma eléctrica regulada.fbx", new Vector3(0.52f, Top + 0.17f, 0.86f), 0.11f, default, false, new Vector3(0f, 180f, 0f));
            Shape(content, "Toma sin tierra", PrimitiveType.Cube, new Vector3(0.73f, Top + 0.17f, 0.866f), new Vector3(0.07f, 0.11f, 0.01f), Color("Toma vieja", "#CFC7AE"));
            foreach (float x in new[] { -0.011f, 0.011f })
                Shape(content, "Ranura", PrimitiveType.Cube, new Vector3(0.73f + x, Top + 0.17f, 0.8605f), new Vector3(0.005f, 0.016f, 0.004f), Color("Oscuro", "#2B3036"));
            Model(content, "multitoma.fbx", new Vector3(0.64f, Top, 0.7f), 0.27f);
            for (int i = 0; i < 4; i++)
                Shape(content, "Clavija", PrimitiveType.Cube, new Vector3(0.54f + i * 0.04f, Top + 0.05f, 0.7f), new Vector3(0.026f, 0.035f, 0.026f), Color("Oscuro", "#2B3036"));
            RectTransform mark = Canvas(content, "Rotulo regulada", new Vector3(0.52f, Top + 0.272f, 0.865f), new Vector2(200, 72), default, 0.0008f, false);
            Panel(mark, "M5_rotulo_toma_regulada", Vector2.zero, mark.sizeDelta);
            Label(mark, "Regulada", Vector2.zero, new Vector2(180, 60), 34, TextAlignmentOptions.Center, true, UiAtlas.Theme.ink);
            Tag(content, "Sin polo a tierra", new Vector3(0.725f, Top + 0.272f, 0.865f), default, 0.00055f);
            Tag(content, "Multitoma sobrecargada", new Vector3(0.56f, Top + 0.095f, 0.66f), default, 0.00045f);
        }

        private static DropZone Outlet(Transform content, string name, Vector3 position, Vector3 plugged, Vector3 euler, ToolItem plug, bool lockItem) =>
            Zone(content, name, position, new Vector3(0.12f, 0.16f, 0.14f), new[] { plug }, new[] { Node(content, "Punto " + name, plugged, euler) }, null, lockItem);

        private static BootOrderView BootScreen(RectTransform screen)
        {
            RectTransform root = Rect(screen, "BIOS", new Vector2(0, -50), new Vector2(680, 300));
            var rows = new TextMeshProUGUI[3];
            var frames = new Image[3];
            var up = new SafeButton[3];
            var down = new SafeButton[3];
            for (int i = 0; i < 3; i++)
            {
                float y = 106 - i * 70;
                frames[i] = Panel(root, "M5_bios_item_normal_9s", new Vector2(-100, y), new Vector2(410, 62));
                rows[i] = Label(root, "", new Vector2(-100, y), new Vector2(340, 50), 32, TextAlignmentOptions.Left);
                up[i] = ArrowButton(root, new Vector2(161, y), new Vector2(84, 62), true);
                down[i] = ArrowButton(root, new Vector2(257, y), new Vector2(84, 62), false);
            }
            BootOrderView view = root.gameObject.AddComponent<BootOrderView>();
            Set(view, "rows", rows);
            Set(view, "frames", frames);
            Set(view, "normalFrame", frames[0].sprite);
            Set(view, "movedFrame", UiAtlas.Sprite("M5_bios_item_arrastrando_9s"));
            Set(view, "upButtons", up);
            Set(view, "downButtons", down);
            Set(view, "saveButton", Button(root, "Guardar y reiniciar", new Vector2(0, -106), new Vector2(430, 66), ButtonStyle.Primary, 32));
            return view;
        }

        /// <summary>Panel que flota delante del monitor, al alcance del rayo.</summary>
        private static RectTransform Floating(Transform content, string name, string background, Vector2 size)
        {
            RectTransform root = Canvas(content, name, new Vector3(-0.1f, 1.2f, 0.72f), size, default, 0.0008f);
            Panel(root, background, Vector2.zero, size);
            return root;
        }

        private static AddressView AddressPanel(Transform content)
        {
            const string symbols = "123456789.0";
            RectTransform root = Floating(content, "Teclado IP", "CM_pnl_tablero_9s", new Vector2(500, 680));
            Label(root, "Dirección IP", new Vector2(0, 264), new Vector2(350, 44), 34, TextAlignmentOptions.Left, true);
            Panel(root, "CM_campo_foco_9s", new Vector2(0, 196), new Vector2(350, 68));
            TextMeshProUGUI display = Label(root, "", new Vector2(0, 196), new Vector2(294, 54), 36, TextAlignmentOptions.Left, true);
            var size = new Vector2(110, 76);
            Vector2 Place(int index) => new Vector2(-120 + index % 3 * 120, 108 - index / 3 * 84);
            var keys = new SafeButton[symbols.Length];
            for (int i = 0; i < symbols.Length; i++) keys[i] = Button(root, symbols[i].ToString(), Place(i), size, ButtonStyle.Key, 40);
            SafeButton delete = Button(root, string.Empty, Place(symbols.Length), size, ButtonStyle.Key, 40, "IC_borrar");
            delete.name = "Boton borrar";
            AddressView view = root.gameObject.AddComponent<AddressView>();
            Set(view, "display", display);
            Set(view, "keys", keys);
            Set(view, "symbols", symbols);
            Set(view, "deleteButton", delete);
            Set(view, "confirmButton", Button(root, "Aceptar", new Vector2(60, -250), new Vector2(230, 74), ButtonStyle.Primary, 32));
            return view;
        }

        private static ServiceRecordView RecordPanel(Transform content)
        {
            RectTransform root = Floating(content, "Planilla", "CM_pnl_claro_9s", new Vector2(760, 660));
            TextMeshProUGUI Text(string text, float x, float y, float width, float size, bool bold) =>
                Label(root, text, new Vector2(x, y), new Vector2(width, 44), size, TextAlignmentOptions.Left, bold, bold ? UiAtlas.Theme.darkText : UiAtlas.Theme.ink);

            Text("Planilla de servicio", 0, 258, 580, 38, true);
            Text("Fecha", -149, 198, 282, 28, true);
            Panel(root, "CM_campo_claro_normal_9s", new Vector2(-149, 148), new Vector2(282, 64));
            TextMeshProUGUI date = Text("", -149, 148, 220, 30, false);
            Text("Hora", 149, 198, 282, 28, true);
            Panel(root, "CM_campo_claro_normal_9s", new Vector2(149, 148), new Vector2(282, 64));
            TextMeshProUGUI time = Text("", 149, 148, 220, 30, false);

            ServiceRecordView view = root.gameObject.AddComponent<ServiceRecordView>();
            Set(view, "dateLabel", date);
            Set(view, "timeLabel", time);
            Text("Nombre del equipo", 0, 84, 580, 28, true);
            Set(view, "device", Choices(root, new[] { "PC 7", "PC 1" }, 1, new Vector2(0, 30), new Vector2(580, 72)));
            Text("Dirección IP", 0, -38, 580, 28, true);
            Set(view, "address", Choices(root, new[] { "192.168.1.10", "192.168.1.100" }, 0, new Vector2(0, -92), new Vector2(580, 72)));
            // El botón inactivo es translúcido: sobre el panel claro necesita un fondo propio.
            Panel(root, "CM_pnl_etiqueta_objeto_9s", new Vector2(155, -230), new Vector2(270, 80)).color = new Color(0.45f, 0.53f, 0.58f);
            Set(view, "recordButton", Button(root, "Registrar", new Vector2(155, -230), new Vector2(270, 80), ButtonStyle.Primary, 32));
            return view;
        }
    }
}
