using System.Linq;
using Autohand;
using Sena.EditorTools;
using Sena.Interaction;
using Sena.Runtime;
using TMPro;
using UnityEditor;
using UnityEngine;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.TaskKit;
using static Sena.EditorTools.UiKit;
using Highlighter = Sena.Interaction.Highlighter;
using Object = UnityEngine.Object;

namespace Sena.Modulo.Agro.Editor
{
    /// <summary>
    /// Tarea 2 en tres paradas del lote de café. Al borde del lote, los guantes sobre una caja a la derecha y un anillo en
    /// cada zona. En el suelo suelto, con el suelo a la altura de la cintura: la cinta a la izquierda, la estaca y la
    /// plántula a la derecha, el barreno corto de pie y la tierra para tapar detrás del punto de siembra; la cinta se ancla
    /// al pie de un cafeto de la hilera, a 6 m. En el estante del diseñador: el barreno con barro y la cinta sobre una caja,
    /// el trapo colgado donde estaba y las siluetas en el travesaño de arriba. Las piezas son copias del arte del diseñador.
    /// </summary>
    public static partial class AgroSceneBuilder
    {
        // Clavado 2 cm: el barreno se sostiene solo. Del mango a la punta mide lo que hay del suelo al «Mango al empezar».
        private const float PlantAugerSink = 0.02f, PlantPlate = 0.012f;
        // La estaca entra 10 cm junto al punto y la plántula queda con su pan de tierra 6 cm bajo el suelo.
        private const float StakeSink = 0.1f, StakeAside = 0.15f, SeedlingSink = 0.06f;
        // La parte de la plántula que es bolsa, desde abajo.
        private const float BagShare = 0.34f;
        // El cafeto de la hilera más cercano a 6 m del punto, hacia la izquierda: así la cinta no cruza el cafeto de referencia.
        private const string AnchorCoffee = "Cafeto_Hilera_021";
        private const float PlantingFormScale = 0.0008f;

        private static PlantingTask BuildPlanting(StationStop zoneStop, StationStop plotStop, StationStop storeStop, PackedKit packed, TaskController kit)
        {
            PlantingTask task = Setup<PlantingTask>(zoneStop, AgroData.Task(2), out Transform zone);
            Transform plot = Beside(zoneStop, plotStop, "Contenido suelo suelto");
            Transform store = Beside(zoneStop, storeStop, "Contenido estante");
            Set(task, "content", new[] { zone.gameObject, plot.gameObject, store.gameObject });
            // El suelo suelto y el estante esperan a que la persona llegue: vistos desde el borde del lote delatarían la zona.
            Set(task, "hiddenUntilReached", new[] { plot.gameObject, store.gameObject });
            Set(task, "plotSite", plot.gameObject);
            Set(task, "storeSite", store.gameObject);
            Set(task, "parameters", AgroData.Parameters);
            // Los ajustes de la siembra son nuevos en el recurso: sin marcarlo no se guardan.
            EditorUtility.SetDirty(AgroData.Parameters);
            Set(task, "packed", packed);
            Set(task, "plotSpots", SpotsOf(plotStop));
            Set(task, "storeSpots", SpotsOf(storeStop));
            ToolItem Packed(string name) => kit.GetComponentsInChildren<ToolItem>(true).Single(i => i.DisplayName == name);
            Set(task, "glovesSource", Packed("Kit de salud animal"));
            Set(task, "augerSource", Packed("Barreno"));
            Set(task, "seedlingSource", Packed("Plántulas de café"));

            AutoHandPlayer player = Object.FindAnyObjectByType<AutoHandPlayer>();
            AutoHandRig rig = Object.FindAnyObjectByType<AutoHandRig>();

            WearableItem gloves = BuildZoneChoice(task, zone, zoneStop, rig, player);
            BuildPlot(task, plot, plotStop, rig, player, gloves, out ToolItem tape, out ToolItem stake, out ToolItem auger, out ToolItem seedling);
            BuildStore(task, store, storeStop, out ToolItem cloth, out ToolItem dirtyAuger);

            Set(task, "glovesEventId", AgroData.Id(2, "E02"));
            Set(task, "zoneEventId", AgroData.Id(2, "E01"));
            Set(task, "tapeEventId", AgroData.Id(2, "E03"));
            Set(task, "depthEventId", AgroData.Id(2, "E04"));
            Set(task, "bagEventId", AgroData.Id(2, "E05"));
            Set(task, "recordEventId", AgroData.Id(2, "E06"));
            Set(task, "storeEventId", AgroData.Id(2, "E07"));
            Set(task, "noGlovesWarning", "Tomaste una herramienta sin guantes: póntelos antes de trabajar la tierra.");
            Set(task, "stonyWarning", "Ese suelo tiene piedras: el barreno no entra y la raíz no crece. Elige otra zona.");
            Set(task, "waterloggedWarning", "Ese suelo está encharcado: el agua quieta pudre la raíz. Elige un suelo suelto que drene.");
            Set(task, "anchoredNotice", "La cinta marca 6 m desde el cafeto. Clava la estaca junto al punto.");
            Set(task, "shortTapeWarning", "La cinta aún no marca 6 m: apúntala hacia el cafeto hasta que se ancle y después clava la estaca.");
            Set(task, "tiltWarning", "El barreno se inclinó: vuelve las manos hacia el barreno y sigue en círculo.");
            Set(task, "shallowWarning", "El hoyo todavía no tiene 15 cm: sigue girando el barreno hasta que la marca roja llegue al suelo.");
            Set(task, "baggedWarning", "La plántula todavía tiene la bolsa: acerca tu otra mano a la bolsa para quitarla.");
            Set(task, "recordWarning", "Revisa la planilla: la especie, la distancia y la profundidad deben ser las de esta siembra.");
            Set(task, "storeNotice", "Ahora limpia las herramientas y guárdalas en su silueta del estante.");
            Set(task, "dirtyWarning", "El barreno tiene barro: frótalo con el trapo hasta que el borde quede verde y guárdalo.");

            SetHints(task, Hint(AgroData.Id(2, "E02"), gloves), Hint(AgroData.Id(2, "E03"), tape), Hint(AgroData.Id(2, "E03"), stake),
                Hint(AgroData.Id(2, "E04"), auger), Hint(AgroData.Id(2, "E05"), seedling), Hint(AgroData.Id(2, "E07"), cloth),
                Hint(AgroData.Id(2, "E07"), dirtyAuger));
            Finish(task, zone);
            return task;
        }

        /// <summary>Contenido de la tarea que queda en otra de sus paradas.</summary>
        private static Transform Beside(StationStop owner, StationStop site, string name)
        {
            Transform content = Node(owner.transform, name, Vector3.zero);
            content.SetPositionAndRotation(site.PlayerSpot.position, site.PlayerSpot.rotation);
            return content;
        }

        // ---------- Borde del lote ----------

        private static WearableItem BuildZoneChoice(PlantingTask task, Transform zone, StationStop stop, AutoHandRig rig, AutoHandPlayer player)
        {
            Vector3 glovesAt = Spot(stop, "Guantes");
            Transform crate = Crate(zone, "Caja de los guantes", glovesAt, new Vector2(0.34f, 0.28f), 0f);
            WearableItem gloves = Gloves(task, zone, glovesAt, rig, player);
            Set(task, "zoneSupply", SupplyOn(crate, 1));

            // Del mismo tamaño en las tres, y pequeños: el suelo de alrededor queda a la vista, que es lo que se juzga.
            const float ringSize = 0.8f;
            SafeButton stony = Ring(zone, "Anillo zona pedregosa", Spot(stop, "Anillo zona pedregosa"), ringSize);
            SafeButton waterlogged = Ring(zone, "Anillo zona encharcada", Spot(stop, "Anillo zona encharcada"), ringSize);
            SafeButton loose = Ring(zone, "Anillo zona suelta", Spot(stop, "Anillo zona suelta"), ringSize);
            Set(task, "stonyRing", stony);
            Set(task, "waterloggedRing", waterlogged);
            Set(task, "looseRing", loose);
            // Los anillos no van en runningOnly: la tarea los apaga en cuanto se elige la zona suelta.
            return gloves;
        }

        /// <summary>Guantes de nitrilo del kit: se ponen acercándolos a la otra mano, y las dos manos toman su color mientras dura la tarea.</summary>
        private static WearableItem Gloves(TaskController task, Transform zone, Vector3 onSurface, AutoHandRig rig, AutoHandPlayer player)
        {
            // Los únicos guantes de nitrilo del diseñador son los del despacho, que siguen a la vista allá.
            ToolItem item = Element(task, zone, "Guantes de nitrilo", onSurface, null, 0f, "Guantes_Nitrilo_Usados");
            KeepOriginal(Designer("Guantes_Nitrilo_Usados"));
            GlovedHands gloved = Node(zone, "Guantes puestos", Vector3.zero).gameObject.AddComponent<GlovedHands>();
            Set(gloved, "skins", new[] { player.handLeft, player.handRight }.SelectMany(h => h.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                .Select(r => new HandSkin { renderer = r, bare = r.sharedMaterial }).ToArray());
            Set(gloved, "glove", Color("Guante de nitrilo", "#5B7FC2"));
            gloved.gameObject.SetActive(false);
            WearableItem wearable = item.gameObject.AddComponent<WearableItem>();
            Set(wearable, "rig", rig);
            Set(wearable, "wornVisual", gloved.gameObject);
            Set(wearable, "place", (int)WearPlace.OtherHand);
            Set(wearable, "attachToWearer", false);
            Set(task, "gloves", wearable);
            Set(task, "glovesHand", player.handLeft);
            Set(task, "glovesAssist", Gesture(task, item.gameObject, "Gesto de los guantes", 0.09f));
            return wearable;
        }

        // ---------- Suelo suelto ----------

        private static void BuildPlot(PlantingTask task, Transform plot, StationStop stop, AutoHandRig rig, AutoHandPlayer player, WearableItem gloves,
            out ToolItem tapeItem, out ToolItem stake, out ToolItem auger, out ToolItem seedling)
        {
            PlantingSettings settings = AgroData.Parameters.planting;
            Vector3 hole = Spot(stop, "Hoyo");
            float augerLength = Spot(stop, "Mango al empezar").y - hole.y + PlantAugerSink;

            Transform ground = Node(plot, "Punto de siembra", hole);
            Highlighter groundGlow = Glow(Shape(ground, "Tierra suelta", PrimitiveType.Cylinder, Vector3.up * 0.0015f, new Vector3(0.3f, 0.0015f, 0.3f),
                Color("Tierra descubierta", "#5B4130")));
            Set(task, "holeMark", Shape(ground, "Boca del hoyo", PrimitiveType.Cylinder, Vector3.up * 0.0035f, new Vector3(0.09f, 0.001f, 0.09f),
                Color("Hoyo", "#2B1E15")));

            // Los guantes que la persona no se puso al borde del lote la esperan aquí.
            Vector3 glovesHere = Spot(stop, "Guantes en el suelo suelto");
            Set(task, "glovesPlotHome", Node(plot, "Guantes en el suelo suelto", glovesHere + Vector3.up * (BoundsOf(gloves.transform).extents.y + 0.002f)));

            tapeItem = Tape(task, plot, stop, hole, settings);
            stake = Stake(task, plot, stop, hole);
            auger = PlotAuger(task, plot, stop, hole, augerLength, player, groundGlow);
            seedling = Seedling(task, plot, stop, hole, rig, settings, groundGlow);
            Cover(task, plot, stop, hole);

            Set(task, "plotSupply", SupplyOn(Crate(plot, "Tabla de reposición", Spot(stop, "Tabla de reposición") + Vector3.up * 0.02f,
                new Vector2(0.34f, 0.3f), hole.y), 2));
            Set(task, "plotTools", new[] { tapeItem.gameObject, auger.gameObject });

            Vector3 formAt = Spot(stop, "Planilla");
            Set(task, "form", Form(plot, "Planilla de siembra", formAt, Mathf.Atan2(formAt.x, formAt.z) * Mathf.Rad2Deg, PlantingFormScale,
                ("Especie", new[] { "Café bajo sombrío permanente", "Café a libre exposición", "Plátano de sombrío transitorio" }, 0),
                ("Distancia al cafeto", new[] { "3 m", "6 m", "9 m" }, 1),
                ("Profundidad del hoyo", new[] { "10 cm", "15 cm", "25 cm" }, 1)));
        }

        /// <summary>
        /// La carcasa de la cinta, que se apunta al cafeto para extenderla. La cinta del diseñador ya está tendida en el lote:
        /// se oculta, y la nuestra sale al apuntar y queda del pie del cafeto al punto de siembra.
        /// </summary>
        private static ToolItem Tape(PlantingTask task, Transform plot, StationStop stop, Vector3 hole, PlantingSettings settings)
        {
            ToolItem item = Element(task, plot, "Cinta métrica", Spot(stop, "Cinta"), "Apúntala hacia el cafeto para extenderla.", 0f, "Cinta_Metrica_Carcasa");
            HideOriginal(plot, "Cinta_Metrica_Cinta");

            // La cinta mide exactamente la distancia de siembra: el ancla queda en la línea hacia el tronco, al pie del cafeto.
            Renderer coffee = Designer(AnchorCoffee).GetComponentInChildren<Renderer>(true);
            Transform mark = Node(plot, "Fin de la cinta", hole + Vector3.up * 0.006f);
            Vector3 toTrunk = Vector3.ProjectOnPlane(coffee.bounds.center - mark.position, Vector3.up).normalized;
            Transform anchor = Node(plot, "Pie del cafeto", plot.InverseTransformPoint(mark.position + toTrunk * settings.spacing));
            LineRenderer line = Node(plot, "Cinta extendida", Vector3.zero).gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.widthMultiplier = 0.016f;
            line.sharedMaterial = Mat("Cinta métrica", "Universal Render Pipeline/Unlit", new Color32(0xE8, 0xB9, 0x23, 0xFF));
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.enabled = false;

            Vector3 readingAt = Spot(stop, "Lectura de la cinta");
            RectTransform reading = Sign(plot, "0,00 m", readingAt);
            MeasuringTape tape = item.gameObject.AddComponent<MeasuringTape>();
            Set(tape, "anchor", anchor);
            Set(tape, "mark", mark);
            Set(tape, "line", line);
            Set(tape, "reading", reading.GetComponentInChildren<TMP_Text>(true));
            Set(tape, "aim", settings.tapeAim);
            Set(task, "tape", tape);
            Set(task, "tapeAssist", Gesture(task, item.gameObject, "Gesto de la cinta", 0.1f));
            return item;
        }

        private static ToolItem Stake(PlantingTask task, Transform plot, StationStop stop, Vector3 hole)
        {
            ToolItem stake = Element(task, plot, "Estaca", Spot(stop, "Estaca"), null, 0f, "Estaca_Siembra");
            float half = BoundsOf(stake.transform).extents.y;
            Transform driven = Node(plot, "Estaca clavada", hole + new Vector3(StakeAside, half - StakeSink, 0f));
            DropZone zone = Zone(plot, "Punto de la estaca", hole + new Vector3(StakeAside, 0.3f, 0f), new Vector3(0.2f, 0.6f, 0.2f),
                new[] { stake }, new[] { driven }, Silhouette(stake, driven));
            Droppable(task, zone);
            Set(task, "stake", stake);
            Set(task, "stakeZone", zone);
            return stake;
        }

        /// <summary>El barreno del lote, de pie sobre su base: punta abajo, mango en T arriba y la marca roja a 15 cm de la punta.</summary>
        private static ToolItem PlotAuger(PlantingTask task, Transform plot, StationStop stop, Vector3 hole, float length, AutoHandPlayer player, Highlighter groundGlow)
        {
            ToolItem auger = LotAuger(plot, length, true, out Vector3 tipLocal, out Vector3 handle);
            var caption = (GameObject)new SerializedObject(auger).FindProperty("caption").objectReferenceValue;
            Set(caption.GetComponent<CaptionBillboard>(), "height", handle.y + 0.1f);
            AugerHandle grip = Node(auger.transform, "Mango en T", handle).gameObject.AddComponent<AugerHandle>();
            Set(grip, "hands", new[] { player.handLeft, player.handRight });
            grip.enabled = false;

            Vector3 rest = Spot(stop, "Barreno");
            Shape(plot, "Base del barreno", PrimitiveType.Cube, rest + Vector3.up * PlantPlate / 2f, new Vector3(0.16f, PlantPlate, 0.16f),
                Color("Base del barreno", "#4A4F54"), default, true);
            auger.transform.localPosition = rest + Vector3.up * PlantPlate - tipLocal;
            Pickable(task, auger);

            Transform planted = Node(plot, "Barreno clavado", hole + Vector3.down * PlantAugerSink - tipLocal);
            DropZone zone = Zone(plot, "Punto de perforación", hole + Vector3.up * 0.45f, new Vector3(0.3f, 0.9f, 0.3f), new[] { auger }, new[] { planted },
                Silhouette(auger, planted));
            Droppable(task, zone, groundGlow);
            Set(task, "auger", auger);
            Set(task, "augerHome", Node(plot, "Sitio del barreno", auger.transform.localPosition));
            Set(task, "hole", zone);
            Set(task, "handle", grip);
            Set(task, "drillAssist", Gesture(task, auger.gameObject, "Gesto del barreno", 0.2f));
            return auger;
        }

        /// <summary>
        /// Copia del barreno del lote, más corta para que el mango quede a la altura de las manos: de pie (punta abajo y mango
        /// de frente) o acostada a lo ancho, para el estante. La marca roja queda a la profundidad de siembra desde la punta.
        /// </summary>
        private static ToolItem LotAuger(Transform site, float length, bool standing, out Vector3 tipLocal, out Vector3 handleLocal)
        {
            Transform node = Copy(site, "Barreno", Vector3.zero, false, 0f, Designer("Barreno_Lote"));
            Transform model = node.Find("Modelo");
            Transform shaft = Part(node, "Lote_Barreno_Vastago");
            Transform bar = Part(node, "Lote_Barreno_Mango");
            // La varilla y el mango van a lo largo de su Z local.
            model.rotation = Quaternion.FromToRotation(shaft.TransformDirection(Vector3.forward), Vector3.up) * model.rotation;
            if (BoundsOf(bar).center.y < BoundsOf(node).center.y) model.rotation = Quaternion.AngleAxis(180f, node.right) * model.rotation;
            Vector3 across = Vector3.ProjectOnPlane(bar.TransformDirection(Vector3.forward), Vector3.up);
            model.rotation = Quaternion.FromToRotation(across, node.right) * model.rotation;

            Bounds whole = BoundsOf(node);
            model.localScale *= length / (BoundsOf(bar).center.y - whole.min.y);
            whole = BoundsOf(node);
            Vector3 axis = BoundsOf(shaft).center;
            Vector3 tip = new Vector3(axis.x, whole.min.y, axis.z);
            Transform mark = Part(node, "Lote_Barreno_Marca_15cm");
            Vector3 markCenter = BoundsOf(mark).center;
            mark.position += new Vector3(axis.x, tip.y + AgroData.Parameters.planting.depth, axis.z) - markCenter;

            if (!standing)
            {
                // Acostado a lo ancho del estante, con el mango en T plano.
                Quaternion lying = Quaternion.AngleAxis(90f, node.right) * Quaternion.AngleAxis(-90f, node.forward);
                model.rotation = lying * model.rotation;
                model.position -= BoundsOf(node).center - node.position;
            }
            tipLocal = node.InverseTransformPoint(tip);
            handleLocal = node.InverseTransformPoint(BoundsOf(bar).center);
            return Item(node, "Barreno", standing ? tipLocal : (Vector3?)null);
        }

        /// <summary>
        /// La plántula del lote. La bolsa es parte de su malla: al quitarla aparece encima un pan de tierra del mismo tamaño y
        /// la bolsa cae al suelo a un lado.
        /// </summary>
        private static ToolItem Seedling(PlantingTask task, Transform plot, StationStop stop, Vector3 hole, AutoHandRig rig, PlantingSettings settings,
            Highlighter groundGlow)
        {
            Vector3 rest = Spot(stop, "Plántula");
            ToolItem item = Element(task, plot, "Plántula de café", rest, "Quítale la bolsa antes de sembrarla.", 0f, "Plantula_Cafe_Bolsa_0");
            Transform node = item.transform;
            (Vector3 bottom, float height, float radius) = BagOf(node);

            float bagHeight = height * BagShare;
            Transform bag = Node(node, "Bolsa", bottom + Vector3.up * bagHeight / 2f);
            GameObject ball = Shape(node, "Pan de tierra", PrimitiveType.Cylinder, bag.localPosition,
                new Vector3(radius * 2.12f, bagHeight * 0.52f, radius * 2.12f), Color("Pan de tierra", "#5A3E2B"));
            GameObject dropped = Shape(plot, "Bolsa retirada", PrimitiveType.Cylinder, rest + new Vector3(0.16f, 0.004f, 0.14f),
                new Vector3(0.11f, 0.004f, 0.08f), Color("Bolsa plástica", "#1F2421"), new Vector3(0f, 25f, 0f));
            SeedlingBag seedlingBag = node.gameObject.AddComponent<SeedlingBag>();
            Set(seedlingBag, "rig", rig);
            Set(seedlingBag, "bag", bag);
            Set(seedlingBag, "distance", settings.unbagDistance);
            Set(seedlingBag, "opened", new[] { ball, dropped });

            float half = BoundsOf(node).extents.y;
            Transform sown = Node(plot, "Plántula sembrada", hole + Vector3.up * (half - SeedlingSink));
            // La silueta se saca antes de que aparezca el pan de tierra.
            ball.SetActive(false);
            dropped.SetActive(false);
            DropZone zone = Zone(plot, "Hoyo de la plántula", hole + Vector3.up * 0.22f, new Vector3(0.26f, 0.45f, 0.26f), new[] { item }, new[] { sown },
                Silhouette(item, sown), true);
            Droppable(task, zone, groundGlow);

            Set(task, "seedling", item);
            Set(task, "seedlingHome", Node(plot, "Sitio de la plántula", node.localPosition));
            Set(task, "bag", seedlingBag);
            Set(task, "seedlingZone", zone);
            Set(task, "unbagAssist", Gesture(task, item.gameObject, "Gesto de la bolsa", 0.12f));
            return item;
        }

        /// <summary>El fondo de la plántula, su alto y el radio de la bolsa, medidos sobre su malla y desde el nodo.</summary>
        private static (Vector3 bottom, float height, float radius) BagOf(Transform node)
        {
            Vector3[] points = node.GetComponentsInChildren<MeshFilter>(true)
                .SelectMany(f => f.sharedMesh.vertices.Select(v => node.InverseTransformPoint(f.transform.TransformPoint(v)))).ToArray();
            float low = points.Min(p => p.y), high = points.Max(p => p.y);
            Vector3[] bag = points.Where(p => p.y < low + (high - low) * BagShare).ToArray();
            var center = new Vector3(bag.Average(p => p.x), 0f, bag.Average(p => p.z));
            float radius = bag.Max(p => new Vector2(p.x - center.x, p.z - center.z).magnitude);
            return (new Vector3(center.x, low, center.z), high - low, radius);
        }

        /// <summary>El montón de tierra que se toca para tapar el hoyo, y la tierra tapada alrededor de la plántula.</summary>
        private static void Cover(PlantingTask task, Transform plot, StationStop stop, Vector3 hole)
        {
            Vector3 at = Spot(stop, "Tierra para tapar");
            // La misma tierra del lote, del diseñador: el montón sale del suelo y no se ve como una pieza aparte.
            Material soil = DesignerMaterial("M_Suelo_Suelto");
            GameObject heap = Shape(plot, "Tierra para tapar", PrimitiveType.Sphere, at + Vector3.up * 0.03f, new Vector3(0.2f, 0.07f, 0.16f), soil);
            GroundKit.ContactShadow(plot, "Sombra de la tierra", new Vector3(at.x, at.y + 0.003f, at.z), new Vector2(0.3f, 0.25f), 0.45f);
            Highlighter glow = Glow(heap);
            Transform touch = Node(plot, "Toque de la tierra", at + Vector3.up * 0.1f);
            BoxCollider area = touch.gameObject.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.size = new Vector3(0.3f, 0.25f, 0.28f);
            TouchTarget cover = touch.gameObject.AddComponent<TouchTarget>();
            AssistTarget assist = Target(task, touch.gameObject, glow);
            assist.enabled = false;
            Set(task, "cover", cover);
            Set(task, "coverHeap", heap);
            Set(task, "coverAssist", assist);
            Set(task, "coveredMound", Shape(plot, "Tierra tapada", PrimitiveType.Sphere, hole + Vector3.up * 0.015f, new Vector3(0.24f, 0.05f, 0.24f), soil));
        }

        // ---------- Estante ----------

        /// <summary>El barreno con barro y la cinta sobre una caja a la izquierda, lejos de la parada de las zonas; el trapo colgado; las siluetas en el travesaño de arriba.</summary>
        private static void BuildStore(PlantingTask task, Transform store, StationStop stop, out ToolItem cloth, out ToolItem dirtyAuger)
        {
            Vector3 top = Spot(stop, "Tabla de apoyo");
            Crate(store, "Caja de apoyo", top, new Vector2(0.8f, 0.45f), 0f);
            dirtyAuger = LotAuger(store, Spot(Stops(task, "T2 Siembra"), "Mango al empezar").y - Spot(Stops(task, "T2 Siembra"), "Hoyo").y + PlantAugerSink,
                false, out _, out _);
            dirtyAuger.transform.localPosition = top + new Vector3(0f, BoundsOf(dirtyAuger.transform).extents.y + 0.002f, 0.08f);
            Pickable(task, dirtyAuger);
            ToolItem tape = Element(task, store, "Cinta métrica", top + new Vector3(0.24f, 0f, -0.1f), null, 0f, "Cinta_Metrica_Carcasa");

            Transform clothNode = Copy(store, "Trapo", Spot(stop, "Trapo"), false, 0f, Designer("Lote_Trapo"));
            cloth = Item(clothNode, "Trapo");
            Pickable(task, cloth);

            // Las siluetas se sacan del equipo limpio; después se le pone el barro.
            Vector3 shelf = Spot(stop, "Estante arriba");
            ShelfEntry[] equipment =
            {
                Shelved(task, store, dirtyAuger, shelf + new Vector3(-0.14f, 0f, 0f)),
                Shelved(task, store, tape, shelf + new Vector3(0.36f, 0f, 0f))
            };
            (equipment[0].dirt, equipment[0].cleanBorder) = Soil(task, dirtyAuger, cloth);
            Set(task, "equipment", equipment);
        }

        /// <summary>Una parada de la tarea por su nombre, para medir desde ella.</summary>
        private static StationStop Stops(TaskController task, string name) =>
            task.transform.parent.GetComponentsInChildren<StationStop>(true).Single(s => s.name == name);

        // ---------- Apoyos ----------

        /// <summary>Caja de madera de apoyo, desde el piso hasta la altura de trabajo. Devuelve su tapa.</summary>
        private static Transform Crate(Transform parent, string name, Vector3 top, Vector2 footprint, float floor)
        {
            float height = Mathf.Max(0.02f, top.y - floor);
            // Las tablas del estante del diseñador, y su sombra en el suelo: la caja se asienta en el lote.
            Shape(parent, name, PrimitiveType.Cube, new Vector3(top.x, top.y - height / 2f, top.z), new Vector3(footprint.x, height, footprint.y),
                DesignerMaterial("M_Madera_Tablas"), default, true);
            GroundKit.ContactShadow(parent, name + " (sombra)", new Vector3(top.x, floor + 0.004f, top.z), footprint * 1.35f, 0.55f);
            return Node(parent, name + " (tapa)", top);
        }

        private static Material DesignerMaterial(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>($"Assets/SENA/Modulo_Agro/Models/Materials/{name}.mat")
            ?? throw new MissingReferenceException($"No está el material del diseñador {name}.");

        /// <summary>La tabla de reposición: pone a mano lo que faltó en la maleta, en espacios sobre la tapa.</summary>
        private static SupplyTable SupplyOn(Transform top, int places)
        {
            SupplyTable supply = top.gameObject.AddComponent<SupplyTable>();
            Set(supply, "slots", Slots(top, places, 1, new Vector2(0.15f, 0f), 0f));
            return supply;
        }

        /// <summary>Oculta una pieza del diseñador mientras dura la tarea sin dejar copia: la copia registra el original y se borra.</summary>
        private static void HideOriginal(Transform content, string name) =>
            Object.DestroyImmediate(Copy(content, name, Vector3.zero, false, 0f, Designer(name)).gameObject);

        private static Transform Part(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name)
            ?? throw new MissingReferenceException($"No está «{name}» en {root.name}.");
    }
}
