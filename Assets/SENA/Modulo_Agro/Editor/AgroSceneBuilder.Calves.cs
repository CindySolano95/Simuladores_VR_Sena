using System.Linq;
using Autohand;
using Sena.EditorTools;
using Sena.Interaction;
using Sena.Runtime;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.TaskKit;
using static Sena.EditorTools.UiKit;
using Object = UnityEngine.Object;

namespace Sena.Modulo.Agro.Editor
{
    /// <summary>
    /// Tarea 3 en tres paradas del corral. En la entrada, una marca igual sobre cada ternero, dos anillos iguales para el
    /// acercamiento y dos sitios del piso que se señalan sin marca. Junto al ternero echado, agachado: los guantes y el
    /// termómetro sobre una caja a la derecha, la silueta en la base de la cola y la planilla a la izquierda. Frente al
    /// comedero: el bulto y el palín a la izquierda, la báscula y el balde a la derecha; al servir, el kit y el paño
    /// toman el lugar del bulto y del palín. Las piezas son copias del arte del diseñador.
    /// </summary>
    public static partial class AgroSceneBuilder
    {
        private const float CalfMarkSize = 0.45f, CalfMarkAbove = 0.6f, ApproachRingSize = 0.6f, HazardPlaceSize = 0.7f;
        // El piso del corral, desde los pies agachados junto al ternero y frente al comedero.
        private const float CalfGround = -CalfFeet, FeederGround = -FeederFeet;
        // El termómetro entra desde la mano derecha, inclinado hacia la base de la cola.
        private static readonly Vector3 ThermometerHand = new Vector3(0.2f, 1.15f, 0f);
        private const string ConcentrateHex = "#C9A56A";
        private const float FeederCrateDepth = 0.4f;
        // Alto de la caja del vertido asistido sobre lo que recibe.
        private const float PourAbove = 0.35f;

        private static CalfTask BuildCalves(StationStop corralStop, StationStop calfStop, StationStop feederStop, PackedKit packed, TaskController kit)
        {
            CalfTask task = Setup<CalfTask>(corralStop, AgroData.Task(3), out Transform corral);
            Transform calf = Beside(corralStop, calfStop, "Contenido ternero");
            Transform feeder = Beside(corralStop, feederStop, "Contenido comedero");
            Set(task, "content", new[] { corral.gameObject, calf.gameObject, feeder.gameObject });
            // Junto al ternero y en el comedero esperan a que la persona llegue: desde la entrada delatarían al ternero.
            Set(task, "hiddenUntilReached", new[] { calf.gameObject, feeder.gameObject });
            Set(task, "calfSite", calf.gameObject);
            Set(task, "feederSite", feeder.gameObject);
            Set(task, "parameters", AgroData.Parameters);
            // Los ajustes de los terneros son nuevos en el recurso: sin marcarlo no se guardan.
            EditorUtility.SetDirty(AgroData.Parameters);
            Set(task, "packed", packed);
            Set(task, "calfSpots", SpotsOf(calfStop));
            Set(task, "feederSpots", SpotsOf(feederStop));
            ToolItem Packed(string name) => kit.GetComponentsInChildren<ToolItem>(true).Single(i => i.DisplayName == name);
            Set(task, "kitSource", Packed("Kit de salud animal"));
            Set(task, "shovelSource", Packed("Palín"));

            AutoHandPlayer player = Object.FindAnyObjectByType<AutoHandPlayer>();
            AutoHandRig rig = Object.FindAnyObjectByType<AutoHandRig>();
            Set(task, "rig", rig);

            BuildCorral(task, corral, corralStop);
            ToolItem cloth = BuildFeeder(task, feeder, feederStop, out ToolItem shovel, out ToolItem bucket, out ToolItem sack, out Transform kitBox);
            (WearableItem gloves, ToolItem thermometer) = BuildCalfSite(task, calf, calfStop, rig, player, cloth, feeder, feederStop, kitBox);

            Set(task, "calfEventId", AgroData.Id(3, "E01"));
            Set(task, "approachEventId", AgroData.Id(3, "E02"));
            Set(task, "hazardEventId", AgroData.Id(3, "E03"));
            Set(task, "glovesEventId", AgroData.Id(3, "E04"));
            Set(task, "temperatureEventId", AgroData.Id(3, "E05"));
            Set(task, "recordEventId", AgroData.Id(3, "E06"));
            Set(task, "emptyEventId", AgroData.Id(3, "E07"));
            Set(task, "serveEventId", AgroData.Id(3, "E08"));
            Set(task, "storeEventId", AgroData.Id(3, "E09"));
            Set(task, "wrongCalfWarning", "Ese ternero se ve sano y activo. Observa bien a los tres y elige al que necesita atención.");
            Set(task, "behindWarning", "Por detrás el ternero no te ve y se asusta: acércate por el costado, a la altura del hombro.");
            Set(task, "frontWarning", "De frente el ternero se pone nervioso: acércate por el costado, a la altura del hombro.");
            Set(task, "calmNotice", "Tranquilo… El ternero mueve las orejas y se deja revisar.");
            Set(task, "clearFloorWarning", "Ahí el piso está limpio. Busca en el corral lo que pueda lastimar a los terneros.");
            Set(task, "noGlovesWarning", "Ponte los guantes del kit antes de tocar al animal.");
            Set(task, "movedWarning", "Moviste el termómetro: déjalo quieto en la base de la cola hasta que marque.");
            Set(task, "appetiteNotice", "El termómetro marca 38,5 °C. El ternero no se ha acercado al comedero: el animal presenta inapetencia.");
            Set(task, "recordWarning", "Revisa la planilla: anota la temperatura que marcó el termómetro y lo que te avisó el tablero.");
            Set(task, "emptiedNotice", "El comedero quedó limpio. Ahora pesa 2 kg de concentrado en la báscula.");
            Set(task, "notEmptiedWarning", "El comedero tiene restos viejos: ráspalos con el palín antes de servir.");
            Set(task, "noTareWarning", "No tomaste la tara: pon el balde vacío en la báscula, pulsa «TARA» y vuelve a pesar.");
            Set(task, "shortWarning", "Eso es menos de 2 kg: vuelve a pesar la ración en la báscula.");
            Set(task, "wasteWarning", "Desperdicio de insumo: te pasaste de 2 kg. Vuelve a pesar la ración.");
            Set(task, "storeNotice", "Limpia el termómetro con el paño y guárdalo en el kit.");
            Set(task, "dirtyWarning", "El termómetro está sucio: frótalo con el paño hasta que el borde quede verde y guárdalo.");

            // Las decisiones (el ternero, el lado y el peligro) no tienen luz: iluminar la respuesta la daría.
            SetHints(task, Hint(AgroData.Id(3, "E04"), gloves), Hint(AgroData.Id(3, "E05"), thermometer), Hint(AgroData.Id(3, "E07"), shovel),
                Hint(AgroData.Id(3, "E08"), bucket), Hint(AgroData.Id(3, "E08"), sack), Hint(AgroData.Id(3, "E09"), cloth),
                Hint(AgroData.Id(3, "E09"), thermometer));
            Finish(task, corral);
            return task;
        }

        // ---------- Entrada del corral ----------

        private static void BuildCorral(CalfTask task, Transform corral, StationStop stop)
        {
            // Las tres marcas, iguales y de pie sobre cada ternero, de cara a la persona: acostadas quedarían bajo los animales.
            SafeButton Mark(string name, string point)
            {
                Vector3 at = Spot(stop, point) + Vector3.up * CalfMarkAbove;
                SafeButton ring = Ring(corral, name, at, CalfMarkSize);
                ring.transform.parent.localEulerAngles = new Vector3(0f, Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg, 0f);
                return ring;
            }
            Set(task, "weakRing", Mark("Marca ternero echado", "Ternero echado"));
            Set(task, "activeRing", Mark("Marca ternero activo", "Ternero activo"));
            Set(task, "thirdRing", Mark("Marca tercer ternero", "Tercer ternero"));

            // El acercamiento: dos anillos iguales en el piso, uno al costado del ternero echado y otro detrás.
            Set(task, "sideRing", Ring(corral, "Anillo costado", Spot(stop, "Costado del ternero"), ApproachRingSize));
            Set(task, "behindRing", Ring(corral, "Anillo detrás", Spot(stop, "Detrás del ternero"), ApproachRingSize));
            Transform weak = Designer("Ternero_Debil_Echado");
            Transform spine = Part(weak, "Columna"), head = Part(weak, "Cabeza");
            Set(task, "calfAxis", Node(corral, "Eje del ternero", corral.InverseTransformPoint(spine.position)));
            Vector3 facing = Vector3.ProjectOnPlane(head.position - spine.position, Vector3.up).normalized;
            Set(task, "calfHead", facing);
            CalfReaction reaction = Node(corral, "Reacción del ternero", Vector3.zero).gameObject.AddComponent<CalfReaction>();
            Set(reaction, "body", weak);
            Set(reaction, "head", head);
            // Se aparta hacia el lado contrario de la entrada.
            Vector3 away = Vector3.Cross(Vector3.up, facing);
            if (Vector3.Dot(away, weak.position - stop.PlayerSpot.position) < 0f) away = -away;
            Set(reaction, "away", away);
            Set(task, "reaction", reaction);

            BuildHazards(task, corral, stop);
        }

        /// <summary>
        /// Los dos peligros del diseñador, copiados donde están; en cada ejecución se ve uno. Los dos sitios se señalan con
        /// un área igual e invisible: la persona debe ver cuál tiene algo que lastime.
        /// </summary>
        private static void BuildHazards(CalfTask task, Transform corral, StationStop stop)
        {
            Transform Here(string name, params string[] sources)
            {
                Transform[] art = Designer(sources);
                return Copy(corral, name, corral.InverseTransformPoint(WorldBounds(art).center), false, 0f, art);
            }
            Transform sharp = Here("Objeto cortante", "Peligro_Objeto_Cortante", "Peligro_Vidrio0", "Peligro_Vidrio1", "Peligro_Vidrio2", "Peligro_Vidrio3");
            Transform slippery = Here("Zona resbalosa", "Peligro_Zona_Resbalosa");
            Vector3 slipperyAt = Spot(stop, "Peligro zona resbalosa");
            RectTransform wetSign = Sign(corral, "Piso mojado: evítalo", new Vector3(slipperyAt.x, 0.45f, slipperyAt.z));

            Set(task, "hazardPlaces", new[]
            {
                HazardPlace(corral, "Sitio objeto cortante", Spot(stop, "Peligro objeto cortante")),
                HazardPlace(corral, "Sitio zona resbalosa", slipperyAt)
            });
            Set(task, "hazards", new[]
            {
                new CorralHazard { id = CalfSettings.Sharp, shown = sharp.gameObject, notice = "Retiraste el vidrio del piso: ya no puede cortar a los terneros." },
                new CorralHazard
                {
                    id = CalfSettings.Slippery, shown = slippery.gameObject, handled = wetSign.gameObject,
                    notice = "Señalaste el piso mojado: rodéalo para no resbalar."
                }
            });
        }

        /// <summary>Área acostada en el piso que se señala con el puntero y no se ve, ni al apuntarle.</summary>
        private static SafeButton HazardPlace(Transform corral, string name, Vector3 position)
        {
            const float pixels = 400f;
            RectTransform canvas = Canvas(corral, name, position, new Vector2(pixels, pixels), new Vector3(90f, 0f, 0f), HazardPlaceSize / pixels);
            Image area = Panel(canvas, "PA_circulo_estacion_M1", Vector2.zero, canvas.sizeDelta);
            area.raycastTarget = true;
            area.color = new UnityEngine.Color(1f, 1f, 1f, 0f);
            UnityEngine.UI.Button button = area.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.transition = Selectable.Transition.None;
            return area.gameObject.AddComponent<SafeButton>();
        }

        // ---------- Junto al ternero ----------

        private static (WearableItem gloves, ToolItem thermometer) BuildCalfSite(CalfTask task, Transform calf, StationStop stop, AutoHandRig rig,
            AutoHandPlayer player, ToolItem cloth, Transform feeder, StationStop feederStop, Transform kitBox)
        {
            Vector3 glovesAt = Spot(stop, "Guantes"), thermometerAt = Spot(stop, "Termómetro");
            Transform crate = Crate(calf, "Caja del kit", (glovesAt + thermometerAt) / 2f, new Vector2(0.3f, 0.46f), CalfGround);
            Set(task, "calfSupply", SupplyOn(crate, 2));

            WearableItem gloves = Gloves(task, calf, glovesAt, rig, player);
            Set(task, "glovesHome", Node(calf, "Sitio de los guantes", gloves.transform.localPosition));

            ToolItem thermometer = Thermometer(calf, thermometerAt);
            Pickable(task, thermometer);
            Set(task, "thermometer", thermometer);
            Set(task, "thermometerHome", Node(calf, "Sitio del termómetro", thermometer.transform.localPosition));

            // La lectura: la punta quieta en la base de la cola. La silueta muestra cómo entra desde la mano.
            Vector3 tail = Spot(stop, "Base de la cola");
            Transform target = Node(calf, "Base de la cola", tail);
            Vector3 tipLocal = thermometer.transform.InverseTransformPoint(thermometer.Tip.position);
            Quaternion inserted = Quaternion.FromToRotation(tipLocal.normalized, (tail - ThermometerHand).normalized);
            Transform slot = Node(calf, "Termómetro en la base de la cola", tail - inserted * tipLocal);
            slot.localRotation = inserted;
            GameObject ghost = Silhouette(thermometer, slot);
            RectTransform reading = Sign(calf, "", tail + new Vector3(0.08f, 0.22f, -0.05f));
            reading.gameObject.SetActive(false);
            ThermometerProbe probe = thermometer.gameObject.AddComponent<ThermometerProbe>();
            Set(probe, "item", thermometer);
            Set(probe, "target", target);
            Set(probe, "parameters", AgroData.Parameters);
            Set(probe, "display", reading.GetComponentInChildren<TMP_Text>(true));
            Set(task, "probe", probe);
            Set(task, "probeGhost", ghost);
            Set(task, "probeAssist", Gesture(task, thermometer.gameObject, "Gesto del termómetro", 0.12f));

            // Al comedero se lleva sucio y se guarda limpio en la silueta del kit, que se saca del termómetro limpio.
            Vector3 waiting = Spot(feederStop, "Termómetro sucio");
            Set(task, "thermometerStoreHome", Node(feeder, "Termómetro en el comedero",
                waiting + Vector3.up * (BoundsOf(thermometer.transform).extents.y + 0.002f)));
            ShelfEntry kept = Shelved(task, kitBox, thermometer, Vector3.up * (BoundsOf(kitBox).size.y + 0.005f));
            Set(task, "kitPlace", kept.place);
            (RubSurface dirt, GameObject clean) = Soil(task, thermometer, cloth);
            Set(task, "thermometerDirt", dirt);
            Set(task, "thermometerClean", clean);
            Set(task, "thermometerStains", new[] { thermometer.transform.Find("Manchas").gameObject, thermometer.transform.Find("Borde sucio").gameObject });

            Vector3 formAt = Spot(stop, "Planilla");
            Set(task, "form", Form(calf, "Planilla del ternero", formAt, Mathf.Atan2(formAt.x, formAt.z) * Mathf.Rad2Deg, PlantingFormScale,
                ("Temperatura", new[] { "37,0 °C", "38,5 °C", "40,5 °C" }, 1),
                ("Lo que observas", new[] { "Inapetencia", "Come con normalidad", "Tos" }, 0)));
            return (gloves, thermometer);
        }

        /// <summary>El termómetro del despacho, que sigue a la vista allá. Su punta es la del diseñador.</summary>
        private static ToolItem Thermometer(Transform site, Vector3 onSurface)
        {
            Transform node = Copy(site, "Termómetro", Vector3.zero, false, 0.18f, Designer("Termometro_Sucio_Cuerpo", "Termometro_Sucio_Punta"));
            KeepOriginal(Designer("Termometro_Sucio_Cuerpo"));
            KeepOriginal(Designer("Termometro_Sucio_Punta"));
            Bounds whole = BoundsOf(node), point = BoundsOf(Part(node, "Termometro_Sucio_Punta"));
            // El extremo de la punta, a lo largo del termómetro.
            Vector3 along = (point.center - whole.center).normalized;
            Vector3 tip = point.center + along * Vector3.Scale(point.extents, new Vector3(Mathf.Abs(along.x), Mathf.Abs(along.y), Mathf.Abs(along.z))).magnitude;
            ToolItem item = Item(node, "Termómetro", node.InverseTransformPoint(tip));
            node.localPosition = onSurface + Vector3.up * (BoundsOf(node).extents.y + 0.002f);
            return item;
        }

        // ---------- Comedero ----------

        private static ToolItem BuildFeeder(CalfTask task, Transform feeder, StationStop stop, out ToolItem shovel, out ToolItem bucket, out ToolItem sack,
            out Transform kitBox)
        {
            Material concentrate = Color("Concentrado", ConcentrateHex);
            // Las dos cajas llegan hasta la pared del comedero, a 40 cm de los pies.
            Vector3 left = (Spot(stop, "Bulto") + Spot(stop, "Palín")) / 2f, right = (Spot(stop, "Báscula") + Spot(stop, "Balde")) / 2f;
            Crate(feeder, "Caja del bulto", new Vector3(left.x, left.y, FeederCrateDepth / 2f), new Vector2(0.66f, FeederCrateDepth), FeederGround);
            Crate(feeder, "Caja de la báscula", new Vector3(right.x, right.y, FeederCrateDepth / 2f), new Vector2(0.73f, FeederCrateDepth), FeederGround);

            // El palín raspa los restos viejos, que son la copia del diseñador con unos terrones encima.
            shovel = Element(task, feeder, "Palín", Spot(stop, "Palín"), null, 0f, "Bodega_Palin_Hoja", "Bodega_Palin_Mango");
            Set(task, "shovel", shovel);
            Set(task, "shovelHome", Node(feeder, "Sitio del palín", shovel.transform.localPosition));
            Set(task, "feederSupply", SupplyOn(Node(feeder, "Reposición del palín", Spot(stop, "Palín")), 1));

            Transform oldSource = Designer("Comedero_Alimento_Viejo");
            Bounds oldBounds = WorldBounds(new[] { oldSource });
            Vector3 oldAt = feeder.InverseTransformPoint(oldBounds.center);
            Transform old = Copy(feeder, "Alimento viejo", oldAt, false, 0f, oldSource);
            Material stale = Color("Alimento viejo", "#6E5C3C");
            GameObject[] clumps = Enumerable.Range(0, 3).Select(i => Shape(feeder, "Terrón viejo", PrimitiveType.Sphere,
                oldAt + new Vector3((i - 1) * oldBounds.size.x * 0.3f, oldBounds.extents.y + 0.01f, (i % 2 - 0.5f) * 0.08f),
                new Vector3(0.12f, 0.035f, 0.09f), stale)).ToArray();
            RubSurface leftovers = Rub(feeder, "Restos del comedero", oldAt + Vector3.up * 0.06f, oldBounds.size + new Vector3(0.05f, 0.18f, 0.06f),
                new[] { shovel }, AgroData.Parameters.calves.scrapeDistance, clumps.Append(old.gameObject).ToArray());
            AssistTarget scrape = Target(task, leftovers.gameObject, null, RubSeconds);
            AssistedRub assisted = leftovers.gameObject.AddComponent<AssistedRub>();
            Set(assisted, "surface", leftovers);
            Set(assisted, "target", scrape);
            Set(task, "oldFood", leftovers);

            // Lo servido cae sobre el fondo del comedero.
            Transform mouth = Node(feeder, "Boca del comedero", oldAt + Vector3.up * oldBounds.extents.y);
            PourTarget trough = mouth.gameObject.AddComponent<PourTarget>();
            Set(trough, "halfSize", new Vector2(oldBounds.extents.x, oldBounds.extents.z));
            Set(trough, "above", 0.7f);
            Set(task, "feederTarget", trough);
            GameObject served = Shape(feeder, "Concentrado servido", PrimitiveType.Cube, oldAt + Vector3.down * (oldBounds.extents.y - 0.015f),
                new Vector3(oldBounds.size.x * 0.9f, 0.03f, oldBounds.size.z * 0.8f), concentrate);
            Set(task, "served", served);

            bucket = BuildScale(task, feeder, stop, concentrate, out PourTarget bucketMouth);
            sack = Sack(task, feeder, Spot(stop, "Bulto"), bucketMouth, concentrate);
            // Con la asistencia, el bulto escogido vierte sosteniendo el rayo sobre el balde puesto en la báscula. La caja
            // empieza sobre la zona del plato, para que el rayo que baja hacia la boca la encuentre antes que ella.
            DropZone plate = feeder.GetComponentsInChildren<DropZone>(true).Single(z => z.name == "Plato de la báscula");
            Bounds onPlate = new Bounds(plate.transform.localPosition, plate.GetComponent<BoxCollider>().size);
            Pour(task, feeder, "Verter en el balde", new Vector3(onPlate.center.x, onPlate.max.y + 0.005f + PourAbove / 2f, onPlate.center.z),
                new Vector3(onPlate.size.x, PourAbove, onPlate.size.z), sack.GetComponent<PourSpout>(), bucketMouth, plate);
            PourSpout bucketSpout = bucket.gameObject.AddComponent<PourSpout>();
            Set(bucketSpout, "mouth", bucketMouth.transform);
            Set(bucketSpout, "targets", new[] { trough });
            Set(bucketSpout, "stream", Stream(feeder, "Chorro del balde", concentrate, 0.06f));
            Set(task, "bucketSpout", bucketSpout);
            // Con la asistencia, el balde escogido se vacía sosteniendo el rayo sobre el comedero.
            Pour(task, feeder, "Verter en el comedero", mouth.localPosition + Vector3.up * (PourAbove / 2f),
                new Vector3(oldBounds.size.x, PourAbove, oldBounds.size.z), bucketSpout, trough);
            Set(task, "feedTools", new[] { shovel.gameObject, sack.gameObject, bucket.gameObject });

            // Al servir, el kit y el paño toman el lugar del bulto y del palín.
            kitBox = Copy(feeder, "Kit de salud animal", Spot(stop, "Bulto"), true, 0.3f,
                Designer("Kit_Salud_Animal_Caja", "Kit_Salud_Animal_Asa", "Kit_Salud_Animal_Cruz_H", "Kit_Salud_Animal_Cruz_V"));
            ToolItem cloth = Element(task, feeder, "Paño", Spot(stop, "Palín"), null, 0f, "Desinfeccion_Pano");
            KeepOriginal(Designer("Desinfeccion_Pano"));
            Set(task, "storeTools", new[] { kitBox.gameObject, cloth.gameObject });
            return cloth;
        }

        /// <summary>
        /// La báscula del banco del corral, sobre la caja de la derecha: el plato recibe el balde, la pantalla muestra lo que
        /// pesa y «TARA» descuenta el balde. Al lado, el balde vacío.
        /// </summary>
        private static ToolItem BuildScale(CalfTask task, Transform feeder, StationStop stop, Material concentrate, out PourTarget bucketMouth)
        {
            Vector3 scaleAt = Spot(stop, "Báscula");
            Transform scale = Copy(feeder, "Báscula", scaleAt, true, 0f,
                Designer("Bascula_Gramera_Base", "Bascula_Gramera_Plato", "Bascula_Gramera_Pantalla", "Bascula_Gramera_Boton_Tara"));
            Bounds plate = BoundsOf(Part(scale, "Bascula_Gramera_Plato"));
            Vector3 plateTop = feeder.InverseTransformPoint(new Vector3(plate.center.x, plate.max.y, plate.center.z));

            Transform node = Copy(feeder, "Balde", Vector3.zero, false, 0f, Designer("Corral_Balde_Limpio_A", "Corral_Balde_Limpio_A_Asa"));
            ToolItem bucket = Item(node, "Balde");
            Vector3 size = BoundsOf(node).size;
            node.localPosition = Spot(stop, "Balde") + Vector3.up * (size.y / 2f + 0.002f);
            Pickable(task, bucket);
            Transform onPlate = Node(feeder, "Balde en la báscula", plateTop + Vector3.up * (size.y / 2f + 0.002f));
            DropZone zone = Zone(feeder, "Plato de la báscula", onPlate.localPosition, new Vector3(size.x + 0.08f, size.y + 0.12f, size.z + 0.08f),
                new[] { bucket }, new[] { onPlate }, Silhouette(bucket, onPlate));
            Droppable(task, zone);
            Set(task, "bucket", bucket);
            Set(task, "plate", zone);

            // La boca del balde recibe lo del bulto y por ella se vacía en el comedero. El concentrado crece desde el fondo.
            Transform mouth = Node(node, "Boca del balde", Vector3.up * size.y / 2f);
            bucketMouth = mouth.gameObject.AddComponent<PourTarget>();
            Set(bucketMouth, "halfSize", new Vector2(size.x * 0.4f, size.z * 0.4f));
            Set(bucketMouth, "above", 0.45f);
            Transform fill = Node(node, "Concentrado en el balde", Vector3.down * (size.y / 2f - 0.02f));
            float inner = size.y * 0.8f;
            Shape(fill, "Concentrado", PrimitiveType.Cylinder, Vector3.up * inner / 2f, new Vector3(size.x * 0.78f, inner / 2f, size.z * 0.78f), concentrate);
            Set(task, "bucketFill", fill);

            // La pantalla queda sobre el balde, a la vista mientras se vierte; «TARA», al frente de la caja.
            Set(task, "scaleScreen", ScaleScreen(feeder, scaleAt + new Vector3(0f, 0.47f, 0.06f)));
            Vector3 tareAt = scaleAt + new Vector3(-0.06f, 0.05f, -0.2f);
            RectTransform tare = Canvas(feeder, "Botón TARA", tareAt, new Vector2(240, 110), new Vector3(0f, Mathf.Atan2(tareAt.x, tareAt.z) * Mathf.Rad2Deg, 0f), 0.0006f);
            Set(task, "tareButton", UiKit.Button(tare, "TARA", Vector2.zero, new Vector2(230, 96), ButtonStyle.Primary, 36));
            return bucket;
        }

        /// <summary>El bulto de concentrado del banco, más pequeño para tomarlo con una mano: se inclina sobre el balde para verter.</summary>
        private static ToolItem Sack(CalfTask task, Transform feeder, Vector3 onSurface, PourTarget bucketMouth, Material concentrate)
        {
            ToolItem sack = Element(task, feeder, "Bulto de concentrado", onSurface, "Inclínalo sobre el balde para verter.", 0.45f, "Corral_Bulto_Concentrado");
            Transform mouth = Node(sack.transform, "Boca del bulto", Vector3.up * BoundsOf(sack.transform).extents.y);
            PourSpout spout = sack.gameObject.AddComponent<PourSpout>();
            Set(spout, "mouth", mouth);
            Set(spout, "targets", new[] { bucketMouth });
            Set(spout, "stream", Stream(feeder, "Chorro del bulto", concentrate, 0.04f));
            Set(task, "sackSpout", spout);
            return sack;
        }

        /// <summary>El chorro: un cilindro de 2 m que el vertido estira de la boca a la abertura. Va en el sitio, no en lo que se vierte.</summary>
        private static Transform Stream(Transform site, string name, Material material, float width)
        {
            GameObject stream = Shape(site, name, PrimitiveType.Cylinder, Vector3.zero, new Vector3(width, 1f, width), material);
            stream.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            stream.SetActive(false);
            return stream.transform;
        }
    }
}
