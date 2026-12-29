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

namespace Sena.Modulo.Ambiental.Editor
{
    /// <summary>
    /// Tarea 2: en la orilla, tres anillos sobre las zonas del diseñador; junto al agua, dos tablas de apoyo con los guantes,
    /// el frasco, el soporte y el multiparámetro a la izquierda, y la mesa de reposición y la nevera a la derecha.
    /// La tapa, la sonda, el soporte y las tablas son piezas generadas: el arte del diseñador no trae ninguna de ellas.
    /// </summary>
    public static partial class AmbientalSceneBuilder
    {
        // Las tablas quedan 7 cm sobre el agua: lo que se apoya en ellas no se moja y el frasco baja al agua con poco gesto.
        private const float Board = 0.97f, BoardThickness = 0.03f;
        // La caja de reposición va al fondo de su tabla, que es más honda que la mesa: adelante queda la nevera. Escalada para
        // caber detrás de ella; lo repuesto queda sobre su piso.
        private static readonly Vector3 CrateOffset = new Vector3(0.06f, 0f, 0.05f);
        private const float CrateSize = 0.45f, CrateFloor = 0.012f;
        // La sonda, del tamaño de la real para un frasco de 7,5 cm.
        private const float ProbeHandle = 0.06f, ProbeRod = 0.2f;
        private const float RingSize = 1f;
        private const float FormScale = 0.0005f;
        private const float BankHudSide = -0.2f;

        private static WaterSampleTask BuildWater(StationStop bank, StationStop water, FieldKitRecord record)
        {
            // El tablero va más al centro que en las demás paradas: a su lado de siempre tapaba el anillo de la zona plana.
            WaterSampleTask task = Setup<WaterSampleTask>(bank, 2, out Transform shore, BankHudSide);
            // Lo de junto al agua cuelga de la tarea, como todo su contenido, pero queda donde está la parada del agua.
            Transform content = Node(bank.transform, "Contenido junto al agua", Vector3.zero);
            content.SetPositionAndRotation(water.PlayerSpot.position, water.PlayerSpot.rotation);
            Set(task, "content", new[] { shore.gameObject, content.gameObject });
            // Las tablas y el kit no se ven desde la orilla: la zona segura se reconoce por el terreno, no por lo que espera en ella.
            Set(task, "hiddenUntilReached", new[] { content.gameObject });
            Set(task, "waterSite", content.gameObject);
            Set(task, "waterSpots", SpotsOf(water));
            Set(task, "parameters", AmbientalData.Parameters);
            Set(task, "record", record);

            Highlighter flatGlow = Bank(task, bank, shore);
            Planks(content, water);

            WearableItem gloves = WaterGloves(task, content, water);
            SampleBottle bottle = Bottle(task, content, Spot(water, "Guantes y frasco", Board) + new Vector3(0.09f, 0f, 0.09f));
            Set(task, "gloves", gloves);
            Set(task, "glovesHand", _left);
            Set(task, "glovesAssist", Gesture(task, gloves.gameObject, "Gesto de los guantes", 0.09f));
            Set(task, "bottle", bottle);
            ToolItem bottleItem = bottle.GetComponent<ToolItem>();
            Set(task, "fillAssist", Gesture(task, bottle.gameObject, "Gesto de llenar", 0.11f));
            Set(task, "probeAssist", Gesture(task, bottle.gameObject, "Gesto de la sonda", 0.11f));
            Set(task, "waterSurface", Node(content, "Superficie del agua", Spot(water, "Superficie del agua")));
            // El río corre hacia +X del mundo: río arriba queda a la izquierda vista desde la orilla.
            Transform upstream = Node(content, "Río arriba", Spot(water, "Superficie del agua"));
            upstream.rotation = Quaternion.LookRotation(Vector3.left, Vector3.up);
            Set(task, "upstream", upstream);

            DropZone stand = Stand(task, content, water, bottleItem, out Highlighter standGlow);
            ToolItem meter = Meter(task, content, water, out ProbeScreen screen, out Transform connector);
            ToolItem probe = Probe(content, Spot(water, "Multiparámetro", Board) + new Vector3(0.15f, 0f, 0.03f));
            GameObject cable = Cable(content, connector, probe);
            Set(task, "stand", stand);
            Set(task, "probe", probe);
            Pickable(task, probe);
            Set(task, "probeKit", new[] { probe.gameObject, cable });
            Set(task, "screen", screen);
            // La guía de la medición enciende, de a uno, los contornos que ya tienen el soporte, la sonda y el frasco.
            Set(task, "standGlow", standGlow);
            Set(task, "probeGlow", probe.GetComponent<Highlighter>());
            Set(task, "bottleGlow", bottle.GetComponent<Highlighter>());

            RecordForm form = WaterForm(content, Spot(water, "Planilla"));
            Set(task, "form", form);
            ToolItem cooler = Cooler(task, content, water, bottleItem, out DropZone coolerZone, out HingedLid coolerLid);
            Set(task, "cooler", coolerZone);
            Set(task, "coolerLid", coolerLid);
            Set(task, "coolerGlow", cooler.GetComponent<Highlighter>());
            Set(task, "coolerChime", Sound(cooler.transform, "Aviso de la nevera", "MON_aviso.wav", 0.6f, 1f, 8f));

            SupplyTable supply = Supply(content, water, out Vector3[] places);
            ToolItem forms = Element(task, content, "Planillas", places[0], null, 0f, "Planilla_Tabla", "Planilla_Hojas", "Planilla_Clip");
            ToolItem pen = Element(task, content, "Esfero", places[1], null, 0f, "Esfero_Cuerpo");
            Set(task, "supply", supply);
            Set(task, "supplies", new[]
            {
                new KitSupply { item = gloves.GetComponent<ToolItem>(), element = KitElement.Gloves, workSpot = HomeOf(content, gloves.transform) },
                new KitSupply { item = bottleItem, element = KitElement.Bottle, workSpot = HomeOf(content, bottle.transform) },
                new KitSupply { item = meter, element = KitElement.Multiparameter, workSpot = HomeOf(content, meter.transform) },
                new KitSupply { item = forms, element = KitElement.Forms },
                new KitSupply { item = pen, element = KitElement.Pen },
                new KitSupply { item = cooler, element = KitElement.Cooler, workSpot = HomeOf(content, cooler.transform) }
            });

            Set(task, "bankEventId", AmbientalData.Id(2, "E01"));
            Set(task, "glovesEventId", AmbientalData.Id(2, "E02"));
            Set(task, "fillEventId", AmbientalData.Id(2, "E03"));
            Set(task, "bubblesEventId", AmbientalData.Id(2, "E04"));
            Set(task, "probeEventId", AmbientalData.Id(2, "E05"));
            Set(task, "recordEventId", AmbientalData.Id(2, "E06"));
            Set(task, "storeEventId", AmbientalData.Id(2, "E07"));
            Set(task, "wrongBankWarning", "Ese sitio no es seguro para acercarte al agua. Elige otro.");
            Set(task, "noGlovesWarning", "Tomaste el frasco sin guantes: póntelos antes de tocar la muestra.");
            Set(task, "wrongEntryWarning", "El frasco entró con la boca hacia arriba: sácalo y mételo boca abajo.");
            Set(task, "bubblesWarning", "Quedaron burbujas porque lo tapaste fuera del agua. Llénalo otra vez y tápalo sumergido.");
            Set(task, "touchWarning", "La sonda tocó el frasco: sepárala del fondo y de las paredes.");
            Set(task, "recordWarning", "Revisa la planilla: el tipo de muestra o la temperatura no coinciden con lo medido.");
            // Las burbujas no tienen pista: decir que hay que taparlo bajo el agua es la respuesta.
            SetHints(task, Hint(AmbientalData.Id(2, "E01"), flatGlow), Hint(AmbientalData.Id(2, "E02"), gloves),
                Hint(AmbientalData.Id(2, "E03"), bottle), Hint(AmbientalData.Id(2, "E05"), standGlow), Hint(AmbientalData.Id(2, "E07"), cooler));

            // Todo lo de esta tarea son copias del laboratorio: los originales ya se ocultan en el alistamiento, aquí no hay nada que ocultar.
            Originals.Clear();
            Finish(task, content);
            Set(supply, "carry", content.GetComponent<AssistedCarry>());
            return task;
        }

        // ---------- Orilla ----------

        /// <summary>Un anillo sobre cada zona del diseñador. Devuelve el contorno de la zona plana, que es la pista.</summary>
        private static Highlighter Bank(WaterSampleTask task, StationStop bank, Transform shore)
        {
            SafeButton[] rings =
            {
                Ring(shore, "Anillo zona plana", Spot(bank, "Anillo zona plana")),
                Ring(shore, "Anillo zona rocosa", Spot(bank, "Anillo zona rocosa")),
                Ring(shore, "Anillo zona lodosa", Spot(bank, "Anillo zona lodosa"))
            };
            Set(task, "banks", rings);
            Set(task, "safeBank", rings[0]);
            Set(task, "runningOnly", rings.Select(r => r.GetComponentInParent<Canvas>().gameObject).ToArray());

            Transform outline = Node(shore, "Contorno zona plana", Vector3.zero);
            Highlighter glow = Glow(outline.gameObject);
            Set(glow, "targets", Scenery("Orilla_Zona_Plana").GetComponentsInChildren<MeshFilter>(true));
            return glow;
        }

        /// <summary>Anillo acostado sobre el suelo que se elige con el puntero. No dice cuál es la zona: eso se juzga mirando.</summary>
        private static SafeButton Ring(Transform shore, string name, Vector3 position)
        {
            const float pixels = 400f;
            RectTransform canvas = Canvas(shore, name, position, new Vector2(pixels, pixels), new Vector3(90f, 0f, 0f), RingSize / pixels);
            Image ring = Panel(canvas, "PA_circulo_estacion_M1", Vector2.zero, canvas.sizeDelta);
            ring.raycastTarget = true;
            // Translúcido: el suelo de cada zona se sigue viendo, y es lo que hay que juzgar.
            ring.color = new Color(1f, 1f, 1f, 0.45f);
            Button button = ring.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.colors = new ColorBlock
            {
                normalColor = UnityEngine.Color.white, highlightedColor = new Color(0.8f, 0.95f, 1f), pressedColor = new Color(0.7f, 0.7f, 0.7f),
                selectedColor = UnityEngine.Color.white, disabledColor = new Color(1f, 1f, 1f, 0.5f), colorMultiplier = 1f, fadeDuration = 0.08f
            };
            return ring.gameObject.AddComponent<SafeButton>();
        }

        // ---------- Junto al agua ----------

        /// <summary>Dos tablas de apoyo: la de trabajo a la izquierda y la de la reposición y la nevera a la derecha.</summary>
        private static void Planks(Transform content, StationStop water)
        {
            Material wood = Color("Tabla de apoyo", "#8A6A48");
            float y = Board - BoardThickness / 2f;
            Shape(content, "Tabla de trabajo", PrimitiveType.Cube, new Vector3(-0.42f, y, 0.46f), new Vector3(0.6f, BoardThickness, 0.62f), wood, default, true);
            Shape(content, "Tabla de reposición", PrimitiveType.Cube, new Vector3(0.56f, y, 0.4f), new Vector3(0.48f, BoardThickness, 0.6f), wood, default, true);
        }

        /// <summary>Guantes de nitrilo: se ponen acercándolos a la otra mano, y las dos manos toman su color mientras dura la tarea.</summary>
        private static WearableItem WaterGloves(WaterSampleTask task, Transform content, StationStop water)
        {
            ToolItem item = Element(task, content, "Guantes de nitrilo", Spot(water, "Guantes y frasco", Board) + new Vector3(-0.05f, 0f, -0.06f), null, 0f,
                "Kit_04_Guantes_Nitrilo");
            GlovedHands gloved = Node(content, "Guantes puestos", Vector3.zero).gameObject.AddComponent<GlovedHands>();
            Set(gloved, "skins", new[] { _left, _right }.SelectMany(h => h.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                .Select(r => new HandSkin { renderer = r, bare = r.sharedMaterial }).ToArray());
            Set(gloved, "glove", Color("Guante de nitrilo", "#5B7FC2"));
            gloved.gameObject.SetActive(false);
            WearableItem wearable = item.gameObject.AddComponent<WearableItem>();
            Set(wearable, "rig", _rig);
            Set(wearable, "wornVisual", gloved.gameObject);
            Set(wearable, "place", (int)WearPlace.OtherHand);
            Set(wearable, "attachToWearer", false);
            return wearable;
        }

        /// <summary>
        /// Frasco ámbar con su tapa y el agua que se ve al llenarlo, piezas que trae el modelo; su boca, donde empieza la tapa;
        /// su fondo interior y las burbujas que salen si se tapa fuera del agua.
        /// </summary>
        private static SampleBottle Bottle(WaterSampleTask task, Transform content, Vector3 onSurface)
        {
            Transform node = Copy(content, "Frasco ámbar", Vector3.zero, false, 0f, Designer("Kit_03_Frasco_Ambar"));
            float half = BoundsOf(node).extents.y;
            GameObject modeled = ModelPart(node, "_Tapa");
            GameObject cap = modeled != null ? modeled : SplitTop(node, "Frasco ámbar", BottleCut);
            Bounds capBounds = MeshBounds(cap.GetComponent<MeshFilter>(), node);
            Transform mouth = Node(node, "Boca", Vector3.up * capBounds.min.y);
            Transform innerBottom = Node(node, "Fondo interior", Vector3.up * (0.01f - half));
            ToolItem item = Item(node, "Frasco ámbar");
            node.localPosition = onSurface + Vector3.up * (half + 0.002f);
            Pickable(task, item);

            SampleBottle bottle = node.gameObject.AddComponent<SampleBottle>();
            Set(bottle, "mouth", mouth);
            Set(bottle, "innerBottom", innerBottom);
            Set(bottle, "cap", cap);
            Set(bottle, "bubbles", Bubbles(mouth));
            GameObject water = ModelPart(node, "_Agua");
            if (water != null)
            {
                Set(bottle, "water", water);
                // El agua y el vidrio son transparentes en la misma cola: sin prioridad, el vidrio se dibuja encima y la tapa.
                // Es un ajuste del renderizador de la copia; los materiales del diseñador no cambian.
                water.GetComponent<Renderer>().rendererPriority = 1;
            }
            // El frasco partido no tiene cuello por dentro: destapado, por la boca se vería a través del vidrio. Lleva un fondo
            // sin luz un poco dentro del cuello, después del contorno para que no brille.
            if (modeled == null)
                Shape(mouth, "Interior por la boca", PrimitiveType.Cylinder, Vector3.down * 0.008f, new Vector3(0.032f, 0.0005f, 0.032f),
                    Mat("Boca del frasco", "Universal Render Pipeline/Unlit", new Color32(0x12, 0x0E, 0x0A, 0xFF)));

            // La otra mano destapa y tapa con solo tocar la tapa.
            Transform touch = Node(node, "Toque de la tapa", capBounds.center);
            touch.gameObject.layer = node.gameObject.layer;
            SphereCollider area = touch.gameObject.AddComponent<SphereCollider>();
            area.isTrigger = true;
            area.radius = 0.035f;
            Set(touch.gameObject.AddComponent<CapTouch>(), "bottle", bottle);
            return bottle;
        }

        private static ParticleSystem Bubbles(Transform mouth)
        {
            ParticleSystem bubbles = Node(mouth, "Burbujas", Vector3.zero, new Vector3(-90f, 0f, 0f)).gameObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = bubbles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.2f;
            main.startLifetime = 0.8f;
            main.startSpeed = 0.12f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.004f, 0.01f);
            main.gravityModifier = -0.05f;
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = bubbles.emission;
            emission.rateOverTime = 30f;
            ParticleSystem.ShapeModule shape = bubbles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 20f;
            shape.radius = 0.01f;
            ParticleSystemRenderer view = bubbles.GetComponent<ParticleSystemRenderer>();
            view.sharedMaterial = Mat("Particulas burbujas", "Universal Render Pipeline/Unlit", new Color32(0xE8, 0xF4, 0xFF, 0xB0), true);
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.renderMode = ParticleSystemRenderMode.Mesh;
            view.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            return bubbles;
        }

        /// <summary>
        /// Destino de un gesto asistido sobre un objeto que también se escoge con el rayo: va en una esfera propia, un poco
        /// más grande que el objeto, para que el rayo la encuentre primero mientras el gesto esté disponible.
        /// </summary>
        private static AssistTarget Gesture(TaskController task, GameObject host, string name, float radius)
        {
            Transform node = Node(host.transform, name, Vector3.zero);
            SphereCollider area = node.gameObject.AddComponent<SphereCollider>();
            area.isTrigger = true;
            area.radius = radius;
            AssistTarget target = Target(task, node.gameObject, host.GetComponent<Highlighter>());
            target.enabled = false;
            return target;
        }

        /// <summary>Soporte del frasco: al dejarlo ahí se destapa para meter la sonda.</summary>
        private static DropZone Stand(WaterSampleTask task, Transform content, StationStop water, ToolItem bottle, out Highlighter glow)
        {
            Vector3 place = Spot(water, "Soporte del frasco", Board);
            const float baseHeight = 0.012f;
            GameObject holder = Shape(content, "Soporte del frasco", PrimitiveType.Cylinder, place + Vector3.up * baseHeight / 2f,
                new Vector3(0.1f, baseHeight / 2f, 0.1f), Color("Soporte", "#5F676E"), default, true);
            glow = Glow(holder);
            float half = SupplyTable.RestHeight(bottle.transform);
            Transform slot = Node(content, "Frasco en el soporte", place + Vector3.up * (baseHeight + half));
            DropZone zone = Zone(content, "Zona soporte", slot.localPosition, new Vector3(0.14f, half * 2f + 0.06f, 0.14f), new[] { bottle }, new[] { slot },
                Silhouette(bottle, slot));
            Droppable(task, zone, holder.GetComponent<Highlighter>());
            return zone;
        }

        // La pantalla del multiparámetro del kit de interfaz es clara: el texto va oscuro, como el del resto del kit.
        private static readonly Color MeterText = new Color32(0x13, 0x21, 0x2B, 0xFF);

        /// <summary>El multiparámetro cargado, con su pantalla de temperatura encima y el conector del cable.</summary>
        private static ToolItem Meter(WaterSampleTask task, Transform content, StationStop water, out ProbeScreen screen, out Transform connector)
        {
            ToolItem meter = Element(task, content, "Multiparámetro", Spot(water, "Multiparámetro", Board), "Batería: 100 %", 0f, "Kit_09_Multiparametro_Cargado");
            Vector3 place = meter.transform.localPosition;
            float yaw = Mathf.Atan2(place.x, place.z) * Mathf.Rad2Deg;
            float half = SupplyTable.RestHeight(meter.transform);
            connector = Node(meter.transform, "Conector", new Vector3(0.04f, half, -0.08f));

            // Más grande que la del modelo, para leerse sin acercarse: el paso que falta ocupa dos renglones. Mide 16 × 9 cm.
            var size = new Vector2(260, 150);
            RectTransform canvas = Canvas(meter.transform, "Pantalla del multiparámetro", new Vector3(0f, half + 0.06f, 0.02f), size,
                new Vector3(-20f, yaw, 0f), 0.0006f, false);
            Panel(canvas, "M1_pantalla_multiparametro", Vector2.zero, size);
            TextMeshProUGUI status = Label(canvas, "Listo para medir", new Vector2(0f, 36f), new Vector2(236f, 62f), 26f, TextAlignmentOptions.Center, false, MeterText);
            Icon(canvas, "IC_temperatura", new Vector2(-96f, -36f), 34f, MeterText);
            // La cifra va entre el termómetro y el giro de «estabilizando»: en ese hueco cabe «18,4 °C» en un renglón.
            TextMeshProUGUI value = Label(canvas, "-- °C", new Vector2(0f, -36f), new Vector2(156f, 56f), 38f, TextAlignmentOptions.Center, true, MeterText);
            Image spinner = Icon(canvas, "CM_spinner_estabilizando", new Vector2(96f, -36f), 32f);
            screen = canvas.gameObject.AddComponent<ProbeScreen>();
            Set(screen, "status", status);
            Set(screen, "value", value);
            Set(screen, "spinner", spinner.gameObject);
            spinner.gameObject.SetActive(false);
            return meter;
        }

        /// <summary>Sonda de temperatura acostada junto al multiparámetro. Solo el mango choca: la varilla entra al frasco.</summary>
        private static ToolItem Probe(Transform content, Vector3 onSurface)
        {
            Transform node = Node(content, "Sonda de temperatura", Vector3.zero);
            Shape(node, "Mango", PrimitiveType.Cylinder, Vector3.up * ProbeHandle / 2f, new Vector3(0.024f, ProbeHandle / 2f, 0.024f), Color("Mango de la sonda", "#2B3036"));
            Shape(node, "Varilla", PrimitiveType.Cylinder, Vector3.down * ProbeRod / 2f, new Vector3(0.007f, ProbeRod / 2f, 0.007f), Color("Varilla de la sonda", "#C9CED3"));
            ToolItem probe = Item(node, "Sonda de temperatura", Vector3.down * ProbeRod);
            BoxCollider box = node.GetComponent<BoxCollider>();
            box.center = Vector3.up * ProbeHandle / 2f;
            box.size = new Vector3(0.03f, ProbeHandle, 0.03f);
            Node(node, "Salida del cable", Vector3.up * ProbeHandle);
            // Acostada: el mango hacia el multiparámetro y la varilla hacia la persona.
            node.localPosition = onSurface + Vector3.up * 0.013f;
            node.localEulerAngles = new Vector3(0f, 0f, 90f);
            return probe;
        }

        private static GameObject Cable(Transform content, Transform connector, ToolItem probe)
        {
            LineRenderer line = Node(content, "Cable de la sonda", Vector3.zero).gameObject.AddComponent<LineRenderer>();
            line.widthMultiplier = 0.005f;
            line.sharedMaterial = Color("Cable", "#2B3036");
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            CableLine cable = line.gameObject.AddComponent<CableLine>();
            Set(cable, "start", connector);
            Set(cable, "item", probe);
            Set(cable, "end", probe.transform.Find("Salida del cable"));
            Set(cable, "sag", 0.08f);
            Set(cable, "floor", Node(content, "Altura del cable", Vector3.up * (Board + 0.004f)));
            return line.gameObject;
        }

        /// <summary>Planilla con fecha y hora: tipo de muestra y temperatura. Aparece después de que la sonda fija la lectura.</summary>
        private static RecordForm WaterForm(Transform content, Vector3 position)
        {
            float t = AmbientalData.Parameters.water.temperature;
            RecordForm form = Form(content, "Muestra de agua", position, Mathf.Atan2(position.x, position.z) * Mathf.Rad2Deg, FormScale,
                ("Tipo de muestra", new[] { "Agua", "Suelo", "Aire" }, 0),
                ("Temperatura", new[] { ProbeScreen.Format(t - 2.2f), ProbeScreen.Format(t), ProbeScreen.Format(t + 2.6f) }, 1));
            form.gameObject.SetActive(false);
            return form;
        }

        /// <summary>Nevera de icopor con su tapa sobre bisagra: también se repone si no se llevó, y el frasco se guarda adentro.</summary>
        private static ToolItem Cooler(WaterSampleTask task, Transform content, StationStop water, ToolItem bottle, out DropZone zone, out HingedLid lid)
        {
            ToolItem cooler = Element(task, content, "Nevera de icopor", Spot(water, "Nevera", Board), null, 0f, "Kit_08_Nevera_Icopor");
            lid = CoolerLid(cooler, out Bounds inside);
            BoxCollider box = cooler.GetComponent<BoxCollider>();
            // De pie no cabe bajo la tapa: va acostado a lo largo, sobre el fondo del forro.
            BoxCollider bottleBox = bottle.GetComponent<BoxCollider>();
            float radius = Mathf.Max(bottleBox.size.x, bottleBox.size.z) / 2f;
            bool alongX = inside.size.x >= inside.size.z;
            Transform slot = Node(cooler.transform, "Frasco en la nevera", new Vector3(inside.center.x, inside.min.y + radius + 0.002f, inside.center.z),
                alongX ? new Vector3(0f, 0f, 90f) : new Vector3(90f, 0f, 0f));
            zone = Zone(cooler.transform, "Zona nevera", Vector3.up * 0.05f, box.size + new Vector3(0.04f, 0.14f, 0.04f), new[] { bottle }, new[] { slot });
            Droppable(task, zone, cooler);
            return cooler;
        }

        /// <summary>
        /// La mesa de reposición: la caja verde del diseñador al fondo de la tabla de la derecha, con el rótulo hacia la
        /// persona y tres espacios en su piso, y su aviso sonoro.
        /// </summary>
        private static SupplyTable Supply(Transform content, StationStop water, out Vector3[] places)
        {
            Transform table = Node(content, "Mesa de reposición", Spot(water, "Mesa de reposición", Board));
            Copy(table, "Caja de reposición", CrateOffset, true, CrateSize, Prop(Props + "PF_Caja_Reposicion.prefab", "Repo_Caja"));
            Transform[] slots = Slots(Node(table, "Piso de la caja", CrateOffset + Vector3.up * CrateFloor), 3, 1, new Vector2(0.13f, 0f), 0f);
            SupplyTable supply = table.gameObject.AddComponent<SupplyTable>();
            Set(supply, "slots", slots);
            Set(supply, "chime", Sound(table, "Aviso de reposición", "MON_aviso.wav", 0.6f, 1f, 8f));
            places = slots.Select(s => content.InverseTransformPoint(s.position)).ToArray();
            return supply;
        }

        /// <summary>Sitio de trabajo de un objeto: adonde vuelve si se repuso desde la mesa.</summary>
        private static Transform HomeOf(Transform content, Transform item) => Node(content, "Sitio " + item.name, item.localPosition);

        /// <summary>Planilla de selección con un campo por renglón, sellada con la fecha y la hora, y su botón de registrar.</summary>
        private static RecordForm Form(Transform content, string title, Vector3 position, float yaw, float scale,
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
            back.color = new Color(0.45f, 0.53f, 0.58f);
            Set(form, "recordButton", Button(root, "Registrar", place, new Vector2(270, 76), ButtonStyle.Primary, 32));
            return form;
        }
    }
}
