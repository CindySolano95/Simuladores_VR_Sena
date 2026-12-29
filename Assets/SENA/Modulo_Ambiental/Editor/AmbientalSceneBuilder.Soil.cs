using System.Linq;
using Sena.EditorTools;
using Sena.Interaction;
using Sena.Runtime;
using UnityEditor;
using UnityEngine;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.UiKit;
using Highlighter = Sena.Interaction.Highlighter;

namespace Sena.Modulo.Ambiental.Editor
{
    /// <summary>
    /// Tarea 3: dos anillos sobre el terreno abierto; en el suelo blando, la hojarasca sobre el punto de perforación, el barreno
    /// de pie a la izquierda y la bolsa sobre una caja a la derecha; en el suelo rocoso, el mismo barreno frente a la roca.
    /// El barreno y la bolsa son copias del laboratorio. El montón del diseñador se oculta y se reemplaza por copias suyas más
    /// pequeñas: las del centro se apartan con la mano y las demás lo rodean como estaba.
    /// </summary>
    public static partial class AmbientalSceneBuilder
    {
        // El terreno está en la altura 0 del mundo y los pies de las paradas del suelo, medio metro más abajo.
        private const float SoilGround = -SoilFeet;
        // Clavado 2 cm: el barreno se sostiene solo y el mango queda a 1,46 m de los pies; a los 20 cm llega a 1,26 m.
        private const float AugerSink = 0.02f;
        private const float PlateHeight = 0.012f, CrateTop = 0.98f;
        private const float PileWidth = 0.3f, PileStretch = 3f, AroundWidth = 0.55f, AroundStretch = 2f, SweepDistance = 0.4f;
        private const float LabelScale = 0.0008f;
        // El rótulo del barreno va sobre el mango: a la mitad quedaría detrás de su propia varilla.
        private const float CaptionAboveHandle = 0.1f;
        // Al elegir terreno, el anillo rocoso queda abajo a la izquierda: el tablero se arrima al frente para no taparlo.
        private const float ChooseHudSide = -0.2f;

        // Montones sobre el punto de perforación (derecha, adelante) y alrededor del suelo blando, lejos del barreno y la bolsa.
        private static readonly Vector2[] PileOffsets = { new Vector2(0f, 0f), new Vector2(0.17f, 0.07f), new Vector2(-0.16f, 0.09f), new Vector2(0.09f, -0.15f), new Vector2(-0.11f, -0.13f) };
        private static readonly Vector2[] AroundPlaces = { new Vector2(-0.8f, 1.2f), new Vector2(0.1f, 1.5f), new Vector2(0.85f, 1.15f), new Vector2(-0.3f, 1.95f), new Vector2(0.65f, 1.85f), new Vector2(-1.0f, 0.65f) };

        private static SoilSampleTask BuildSoil(StationStop choose, StationStop soft, StationStop rocky)
        {
            SoilSampleTask task = Setup<SoilSampleTask>(choose, 3, out Transform terrain, ChooseHudSide);
            Transform softSite = Beside(choose, soft, "Contenido suelo blando");
            Transform rockySite = Beside(choose, rocky, "Contenido suelo rocoso");
            // El barreno va al sitio que se elija, y la hojarasca de alrededor es del terreno: se ve desde el principio.
            Transform augerSite = Beside(choose, soft, "Barreno del suelo");
            Transform scenery = Beside(choose, soft, "Hojarasca del suelo blando");
            Set(task, "content", new[] { terrain.gameObject, scenery.gameObject, softSite.gameObject, rockySite.gameObject, augerSite.gameObject });
            // Mientras se elige no se ve el barreno, la bolsa ni la base de ningún sitio: se juzga mirando el suelo.
            Set(task, "hiddenUntilReached", new[] { softSite.gameObject, rockySite.gameObject, augerSite.gameObject });
            Set(task, "softSite", softSite.gameObject);
            Set(task, "rockySite", rockySite.gameObject);
            Set(task, "augerSite", augerSite.gameObject);
            Set(task, "parameters", AmbientalData.Parameters);
            // Los ajustes del suelo son nuevos en el recurso: sin marcarlo no se guardan.
            EditorUtility.SetDirty(AmbientalData.Parameters);
            Set(task, "terrainSpots", new TaskSpots(task.PlayerSpot, task.PanelSpot, task.HudSpot, task.NoticeSpot));
            Set(task, "softSpots", SpotsOf(soft));
            Set(task, "rockySpots", SpotsOf(rocky));

            SafeButton softRing = Ring(terrain, "Anillo suelo blando", Spot(choose, "Anillo suelo blando"));
            SafeButton rockyRing = Ring(terrain, "Anillo suelo rocoso", Spot(choose, "Anillo suelo rocoso"));
            Set(task, "softRing", softRing);
            Set(task, "rockyRing", rockyRing);

            Vector3 hole = OnSoil(Spot(soft, "Mango al empezar"));
            Transform ground = Ground(softSite, hole, out Highlighter groundGlow);
            ToolItem auger = Auger(augerSite, softSite, OnSoil(Spot(soft, "Barreno guardado")) + Vector3.up * PlateHeight, out Vector3 tipLocal, out GameObject augerSoil);
            Pickable(task, auger);
            Set(task, "auger", auger);
            Set(task, "augerSoil", augerSoil);
            Set(task, "softHome", Node(softSite, "Barreno guardado", auger.transform.localPosition));
            Set(task, "handle", auger.GetComponentInChildren<AugerHandle>(true));
            Set(task, "drill", Sound(auger.transform, "Raspado del barreno", "MON_barreno.wav", 0.6f, 1f, 8f));
            Set(task, "drillAssist", Gesture(task, auger.gameObject, "Gesto del barreno", 0.2f));
            Set(task, "holeMark", Shape(ground, "Hoyo", PrimitiveType.Cylinder, Vector3.up * 0.0035f, new Vector3(0.08f, 0.001f, 0.08f), Color("Hoyo", "#2B1E15")));

            Transform planted = Node(softSite, "Barreno clavado", hole + Vector3.down * AugerSink - tipLocal);
            DropZone holeZone = Zone(softSite, "Punto de perforación", hole + Vector3.up * 0.45f, new Vector3(0.3f, 0.9f, 0.3f), new[] { auger }, new[] { planted },
                Silhouette(auger, planted));
            Droppable(task, holeZone, groundGlow);
            Set(task, "hole", holeZone);

            LeafPile[] piles = Leaves(softSite, hole, out Highlighter leafGlow);
            Around(scenery);
            Set(task, "leaves", piles);
            Set(task, "sweepAssist", Gesture(task, leafGlow.gameObject, "Gesto de la hojarasca", 0.3f));

            Transform bag = Bag(task, softSite, soft, auger, out Highlighter bagGlow);
            Set(task, "bagAssist", Gesture(task, bag.gameObject, "Gesto de la bolsa", 0.14f));
            SafeButton labelButton = LabelButton(softSite, Spot(soft, "Etiquetado rápido"));
            Set(task, "labelButton", labelButton);
            Set(task, "runningOnly", new[] { softRing, rockyRing, labelButton }.Select(b => b.GetComponentInParent<Canvas>(true).gameObject).ToArray());

            // Suelo rocoso: el mismo barreno espera frente a la piedra; al clavarlo ahí, golpea.
            Vector3 rock = OnSoil(Spot(rocky, "Mango al empezar"));
            Vector3 rockyStand = OnSoil(Spot(rocky, "Barreno guardado"));
            Plate(rockySite, rockyStand);
            Set(task, "rockyHome", Node(rockySite, "Barreno guardado", rockyStand + Vector3.up * PlateHeight - tipLocal));
            Transform struck = Node(rockySite, "Barreno en la roca", rock - tipLocal);
            DropZone rockZone = Zone(rockySite, "Punto de perforación rocoso", rock + Vector3.up * 0.45f, new Vector3(0.3f, 0.9f, 0.3f), new[] { auger }, new[] { struck },
                Silhouette(auger, struck));
            Droppable(task, rockZone);
            Set(task, "rockPoint", rockZone);
            Set(task, "thud", Sound(struck, "Golpe en la roca", "MON_golpe_roca.wav", 0.9f, 1f, 10f));

            Set(task, "siteEventId", AmbientalData.Id(3, "E01"));
            Set(task, "leavesEventId", AmbientalData.Id(3, "E02"));
            Set(task, "uprightEventId", AmbientalData.Id(3, "E03"));
            Set(task, "depthEventId", AmbientalData.Id(3, "E04"));
            Set(task, "labelEventId", AmbientalData.Id(3, "E05"));
            Set(task, "rockWarning", "El barreno golpeó una roca: aquí no se puede perforar. Elige otro sitio.");
            Set(task, "leavesWarning", "Quedan hojas secas sobre el punto: pasa la mano sobre las hojas que brillan para apartarlas.");
            Set(task, "tiltWarning", "El barreno se inclinó porque tiraste del mango hacia un lado: vuelve la mano hacia el barreno y sigue en círculo.");
            SetHints(task, Hint(AmbientalData.Id(3, "E01"), leafGlow), Hint(AmbientalData.Id(3, "E02"), leafGlow), Hint(AmbientalData.Id(3, "E03"), auger),
                Hint(AmbientalData.Id(3, "E04"), auger), Hint(AmbientalData.Id(3, "E05"), bagGlow));

            // Con el barreno, que se enciende en los dos sitios: la asistencia lo lleva a cualquiera de ellos.
            Finish(task, augerSite);
            return task;
        }

        /// <summary>Contenido de la tarea que queda en otra de sus paradas.</summary>
        private static Transform Beside(StationStop owner, StationStop site, string name)
        {
            Transform content = Node(owner.transform, name, Vector3.zero);
            content.SetPositionAndRotation(site.PlayerSpot.position, site.PlayerSpot.rotation);
            return content;
        }

        /// <summary>El mismo punto, apoyado sobre el terreno.</summary>
        private static Vector3 OnSoil(Vector3 point) => new Vector3(point.x, SoilGround, point.z);

        private static Transform Part(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name)
            ?? throw new MissingReferenceException($"No está «{name}» en {root.name}.");

        // ---------- Suelo blando ----------

        /// <summary>
        /// La tierra que queda a la vista al apartar las hojas: el suelo blando del diseñador está bajo el pasto.
        /// Debajo, un piso invisible: lo que se suelta sobre el terreno no lo atraviesa.
        /// </summary>
        private static Transform Ground(Transform site, Vector3 hole, out Highlighter glow)
        {
            Transform ground = Node(site, "Tierra descubierta", hole);
            GameObject soil = Shape(ground, "Disco", PrimitiveType.Cylinder, Vector3.up * 0.0015f, new Vector3(0.5f, 0.0015f, 0.5f), Color("Tierra descubierta", "#5B4130"));
            glow = Glow(soil);
            return ground;
        }

        /// <summary>Base plana donde el barreno espera de pie, con la punta apoyada.</summary>
        private static void Plate(Transform site, Vector3 onSoil) =>
            Shape(site, "Base del barreno", PrimitiveType.Cube, onSoil + Vector3.up * PlateHeight / 2f, new Vector3(0.16f, PlateHeight, 0.16f),
                Color("Base del barreno", "#4A4F54"), default, true);

        /// <summary>
        /// El barreno del laboratorio, de pie: punta abajo, mango en T arriba y la marca roja a 20 cm de la punta. Lleva el mango
        /// que se toma con las manos libres y la tierra que sale pegada a la hélice.
        /// </summary>
        private static ToolItem Auger(Transform site, Transform plateSite, Vector3 tipAt, out Vector3 tipLocal, out GameObject soil)
        {
            Plate(plateSite, tipAt + Vector3.down * PlateHeight);
            Transform node = Copy(site, "Barreno", Vector3.zero, false, 0f, Designer("Barreno_Kit"));
            Transform model = node.Find("Modelo");
            Transform shaft = Part(node, "Barreno_Vastago");
            // En el laboratorio está acostado; la varilla sale de la punta hacia su -Z local, hacia el mango.
            model.rotation = Quaternion.FromToRotation(shaft.TransformDirection(Vector3.back), Vector3.up) * model.rotation;
            tipLocal = node.InverseTransformPoint(shaft.position);
            Vector3 handle = node.InverseTransformPoint(BoundsOf(Part(node, "Barreno_Mango_T")).center);

            ToolItem item = Item(node, "Barreno", tipLocal);
            var caption = (GameObject)new SerializedObject(item).FindProperty("caption").objectReferenceValue;
            Set(caption.GetComponent<CaptionBillboard>(), "height", handle.y + CaptionAboveHandle);
            AugerHandle grip = Node(node, "Mango en T", handle).gameObject.AddComponent<AugerHandle>();
            Set(grip, "hands", new[] { _left, _right });
            grip.enabled = false;
            soil = Shape(node, "Tierra en el barreno", PrimitiveType.Cylinder, tipLocal + Vector3.up * 0.11f, new Vector3(0.075f, 0.07f, 0.075f),
                Color("Tierra en el barreno", "#6B4A33"));
            // Apagada desde ya: las siluetas de los puntos de perforación copian solo lo que está a la vista.
            soil.SetActive(false);
            node.localPosition = tipAt - tipLocal;
            return item;
        }

        /// <summary>
        /// Montones pequeños sobre el punto de perforación, copias del montón del diseñador. Cada uno se aparta hacia afuera al
        /// pasarle la mano; el disparador queda quieto donde estaba. Devuelve el contorno de todos, que es la pista.
        /// </summary>
        private static LeafPile[] Leaves(Transform site, Vector3 hole, out Highlighter glow)
        {
            Transform heap = Scenery("Hojarasca_Suelo_Blando");
            Transform group = Node(site, "Hojarasca", hole);
            AudioSource rustle = Sound(group, "Hojas secas", "MON_hojarasca.wav", 0.7f, 1f, 8f);
            var piles = new LeafPile[PileOffsets.Length];
            for (int i = 0; i < PileOffsets.Length; i++)
            {
                Vector2 offset = PileOffsets[i];
                Transform pile = Pile(group, $"Montón {i + 1}", heap, PileWidth, PileStretch, new Vector3(offset.x, 0f, offset.y));
                Transform touch = Node(group, $"Toque montón {i + 1}", new Vector3(offset.x, 0.15f, offset.y));
                BoxCollider area = touch.gameObject.AddComponent<BoxCollider>();
                area.isTrigger = true;
                area.size = new Vector3(0.26f, 0.3f, 0.26f);
                touch.gameObject.AddComponent<TouchTarget>();
                LeafPile leaf = touch.gameObject.AddComponent<LeafPile>();
                // El del centro se aparta hacia adelante; los demás, hacia afuera del punto.
                Vector3 away = offset == Vector2.zero ? Vector3.forward : new Vector3(offset.x, 0f, offset.y).normalized;
                Set(leaf, "visual", pile);
                Set(leaf, "sweep", site.TransformDirection(away) * SweepDistance);
                Set(leaf, "rustle", rustle);
                Set(leaf, "glow", Glow(pile.gameObject));
                piles[i] = leaf;
            }
            glow = Glow(group.gameObject);
            return piles;
        }

        /// <summary>Montones quietos alrededor, donde estaba el del diseñador: el suelo blando se sigue viendo cubierto de hojas.</summary>
        private static void Around(Transform site)
        {
            Transform heap = Scenery("Hojarasca_Suelo_Blando");
            Transform group = Node(site, "Hojarasca alrededor", OnSoil(Vector3.zero));
            for (int i = 0; i < AroundPlaces.Length; i++)
                Pile(group, $"Montón {i + 1}", heap, AroundWidth, AroundStretch, new Vector3(AroundPlaces[i].x, 0f, AroundPlaces[i].y));
        }

        /// <summary>Copia achicada del montón, más alta que ancha en proporción para que se vea como un montón y no como una alfombra.</summary>
        private static Transform Pile(Transform parent, string name, Transform heap, float width, float stretch, Vector3 onSoil)
        {
            Transform pile = Copy(parent, name, Vector3.zero, false, 0f, heap);
            Bounds bounds = BoundsOf(pile);
            float k = width / Mathf.Max(bounds.size.x, bounds.size.z);
            pile.Find("Modelo").localScale = new Vector3(k, k * stretch, k);
            pile.localPosition = onSoil + Vector3.up * BoundsOf(pile).extents.y;
            return pile;
        }

        /// <summary>
        /// La bolsa del laboratorio sobre una caja: arriba, el punto donde se sostiene la punta para pasar la tierra; el cierre se
        /// toca con la mano. La tierra, el cierre y la etiqueta son piezas generadas que aparecen en su paso.
        /// </summary>
        private static Transform Bag(SoilSampleTask task, Transform site, StationStop soft, ToolItem auger, out Highlighter glow)
        {
            Vector3 place = OnSoil(Spot(soft, "Bolsa"));
            Shape(site, "Caja de apoyo", PrimitiveType.Cube, new Vector3(place.x, (SoilGround + CrateTop) / 2f, place.z), new Vector3(0.32f, CrateTop - SoilGround, 0.26f),
                Color("Tabla de apoyo", "#8A6A48"), default, true);
            Transform bag = Copy(site, "Bolsa de muestra", Vector3.zero, false, 0f, Designer("Bolsa_Muestra_0"));
            float half = BoundsOf(bag).extents.y;
            bag.localPosition = new Vector3(place.x, CrateTop + half + 0.002f, place.z);
            glow = Glow(bag.gameObject);

            Vector3 size = bag.InverseTransformVector(BoundsOf(bag).size);
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            bool alongZ = size.z >= size.x;
            float top = half + 0.004f;
            Set(task, "bagSoil", Shape(bag, "Tierra en la bolsa", PrimitiveType.Cube, Vector3.up * top, new Vector3(0.08f, 0.014f, 0.08f), Color("Tierra en el barreno", "#6B4A33")));
            Vector3 edge = alongZ ? new Vector3(0f, top, size.z / 2f - 0.015f) : new Vector3(size.x / 2f - 0.015f, top, 0f);
            Set(task, "sealedMark", Shape(bag, "Cierre", PrimitiveType.Cube, edge,
                alongZ ? new Vector3(size.x * 0.9f, 0.006f, 0.012f) : new Vector3(0.012f, 0.006f, size.z * 0.9f), Color("Cierre de la bolsa", "#2F80C8")));
            // La etiqueta va del lado contrario al cierre, para que se vean las dos.
            Set(task, "label", Shape(bag, "Etiqueta", PrimitiveType.Cube, new Vector3(-edge.x * 0.4f, top + 0.008f, -edge.z * 0.4f),
                new Vector3(0.06f, 0.003f, 0.045f), Color("Etiqueta", "#F4F1E6")));

            Transform mouth = Node(bag, "Boca de la bolsa", Vector3.up * (half + 0.05f));
            SphereCollider fillArea = mouth.gameObject.AddComponent<SphereCollider>();
            fillArea.isTrigger = true;
            fillArea.radius = 0.12f;
            HoldTarget fill = mouth.gameObject.AddComponent<HoldTarget>();
            Set(fill, "tool", auger);
            Set(fill, "seconds", AmbientalData.Parameters.soil.bagSeconds);
            Set(fill, "tipRadius", 0.1f);
            Set(task, "bagFill", fill);

            Transform close = Node(bag, "Cierre de la bolsa", Vector3.up * (half + 0.03f));
            SphereCollider closeArea = close.gameObject.AddComponent<SphereCollider>();
            closeArea.isTrigger = true;
            closeArea.radius = 0.08f;
            Set(task, "seal", close.gameObject.AddComponent<TouchTarget>());
            return bag;
        }

        /// <summary>«Etiquetado rápido»: aparece al cerrar la bolsa, encima de ella, mirando a la persona.</summary>
        private static SafeButton LabelButton(Transform site, Vector3 position)
        {
            float yaw = Mathf.Atan2(position.x, position.z) * Mathf.Rad2Deg;
            RectTransform canvas = Canvas(site, "Boton Etiquetado rápido", position, new Vector2(400, 110), new Vector3(0f, yaw, 0f), LabelScale);
            return Button(canvas, "Etiquetado rápido", Vector2.zero, new Vector2(390, 96), ButtonStyle.Primary, 38);
        }
    }
}
