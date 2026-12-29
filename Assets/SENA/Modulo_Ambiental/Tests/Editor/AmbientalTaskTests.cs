using System.Collections.Generic;
using System.Linq;
using System.Text;
using Autohand;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using Sena.Tests.Editor;
using UnityEditor;
using UnityEngine;
using Highlighter = Sena.Interaction.Highlighter;

namespace Sena.Modulo.Ambiental.Tests
{
    /// <summary>
    /// Las tareas armadas en la escena: el flujo las tiene en orden, lo que se toma está a la mano y sobre su mesa,
    /// cada objeto y cada lugar se pueden usar también con el rayo, y el tablero se lee sin que nada lo tape.
    /// </summary>
    public sealed partial class AmbientalTaskTests
    {
        internal const string ScenePath = "Assets/SENA/Modulo_Ambiental/Escenas/Modulo1_Ambiental.unity";
        private static readonly float[] EyeHeights = { 1.4f, 1.65f };
        // Del hombro a la mano, con el control, para los ojos a 1,40 m (el mismo límite de las estaciones).
        private const float Reach = 0.85f, SeatedEyes = 1.4f, ShoulderDrop = 0.25f, ShoulderSide = 0.18f;
        // Media apertura del visor hacia un lado más un giro leve de la cabeza.
        private const float EasyGlance = 45f + 15f;
        private const int Columns = 9, Rows = 5;

        private OpenedScene _opened;
        private ModuleRunner _runner;
        private TaskController[] _tasks;
        private AmbientalLook _look;

        [OneTimeSetUp]
        public void OpenScene()
        {
            _opened = new OpenedScene(ScenePath);
            // Para mirar como la persona, toda malla visible detiene la mirada. Nada de esto se guarda.
            foreach (MeshRenderer renderer in All<MeshRenderer>())
                if (renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null && !renderer.TryGetComponent(out Collider _))
                    renderer.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            _runner = All<ModuleRunner>().Single();
            _tasks = Array<TaskController>(_runner, "tasks");
            _look = new AmbientalLook(_tasks);
        }

        [OneTimeTearDown]
        public void CloseScene()
        {
            _look?.Dispose();
            _opened?.Dispose();
        }

        private IEnumerable<T> All<T>() where T : Component => SceneAudit.AllComponents<T>(_opened.Scene);

        [Test]
        public void ElFlujo_TieneLasTareasEnOrdenYTodoConectado()
        {
            CollectionAssert.AreEqual(new[] { typeof(FieldKitTask), typeof(WaterSampleTask), typeof(SoilSampleTask), typeof(NoiseMeasurementTask), typeof(WasteClosingTask) },
                _tasks.Select(t => t.GetType()));
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5 }, _tasks.Select(AmbientalLook.StationOf));
            var module = Field<ModuleDefinition>(_runner, "module");
            Assert.AreEqual("MON", module.code);
            foreach (TaskController task in _tasks)
            {
                var definition = Field<TaskDefinition>(task, "definition");
                Assert.IsNotNull(definition, task.name);
                StringAssert.StartsWith($"MON.T{AmbientalLook.StationOf(task)}.", definition.events.First().id, task.name);
            }
            foreach (string name in new[] { "rules", "player", "mission", "dialog", "result", "pauseMenu", "hud", "fader" })
                Assert.IsNotNull(Field<Object>(_runner, name), name);
        }

        /// <summary>La muestra de agua tiene cada pieza conectada: sin una de ellas la tarea no se puede terminar.</summary>
        [Test]
        public void LaMuestraDeAgua_TieneTodoConectado()
        {
            WaterSampleTask water = _tasks.OfType<WaterSampleTask>().Single();
            foreach (string name in new[] { "parameters", "record", "safeBank", "gloves", "bottle", "waterSurface", "upstream", "stand", "probe", "screen",
                         "form", "cooler", "coolerLid", "coolerGlow", "supply", "fillAssist", "probeAssist", "glovesAssist", "glovesHand", "standGlow", "probeGlow", "bottleGlow" })
                Assert.IsNotNull(Field<Object>(water, name), name);
            foreach (string name in new[] { "bankEventId", "glovesEventId", "fillEventId", "bubblesEventId", "probeEventId", "recordEventId", "storeEventId" })
            {
                string id = new SerializedObject(water).FindProperty(name).stringValue;
                Assert.IsTrue(water.Definition.events.Any(e => e.id == id), $"{name} = «{id}» no está en la tarea.");
            }
            SerializedProperty spots = new SerializedObject(water).FindProperty("waterSpots");
            foreach (string name in new[] { "player", "panel", "hud", "notice" })
                Assert.IsNotNull(spots.FindPropertyRelative(name).objectReferenceValue, "waterSpots." + name);
            Assert.AreEqual("T2 Muestra de agua", ((Transform)spots.FindPropertyRelative("player").objectReferenceValue).GetComponentInParent<StationStop>().name);
            // La guía de la medición usa las luces que ya tienen el soporte, la sonda y el frasco.
            Assert.AreSame(Field<Highlighter>(Field<DropZone>(water, "stand").GetComponent<AssistTarget>(), "highlight"), Field<Highlighter>(water, "standGlow"));
            Assert.AreSame(Field<ToolItem>(water, "probe").GetComponent<Highlighter>(), Field<Highlighter>(water, "probeGlow"));
            Assert.AreSame(Field<SampleBottle>(water, "bottle").GetComponent<Highlighter>(), Field<Highlighter>(water, "bottleGlow"));
        }

        /// <summary>La muestra de suelo tiene cada pieza conectada, y cada sitio lleva a su parada.</summary>
        [Test]
        public void LaMuestraDeSuelo_TieneTodoConectado()
        {
            SoilSampleTask soil = _tasks.OfType<SoilSampleTask>().Single();
            foreach (string name in new[] { "parameters", "softRing", "rockyRing", "auger", "softHome", "rockyHome", "hole", "rockPoint", "handle", "augerSoil",
                         "holeMark", "thud", "drill", "bagFill", "bagSoil", "seal", "sealedMark", "labelButton", "label", "sweepAssist", "drillAssist", "bagAssist" })
                Assert.IsNotNull(Field<Object>(soil, name), name);
            foreach (string name in new[] { "siteEventId", "leavesEventId", "uprightEventId", "depthEventId", "labelEventId" })
            {
                string id = new SerializedObject(soil).FindProperty(name).stringValue;
                Assert.IsTrue(soil.Definition.events.Any(e => e.id == id), $"{name} = «{id}» no está en la tarea.");
            }
            foreach ((string field, string stop) in new[] { ("terrainSpots", "T3 Elegir terreno"), ("softSpots", "T3 Suelo blando"), ("rockySpots", "T3 Suelo rocoso") })
            {
                SerializedProperty spots = new SerializedObject(soil).FindProperty(field);
                foreach (string name in new[] { "player", "panel", "hud", "notice" })
                    Assert.IsNotNull(spots.FindPropertyRelative(name).objectReferenceValue, $"{field}.{name}");
                Assert.AreEqual(stop, ((Transform)spots.FindPropertyRelative("player").objectReferenceValue).GetComponentInParent<StationStop>().name, field);
            }

            LeafPile[] leaves = Array<LeafPile>(soil, "leaves");
            Assert.GreaterOrEqual(leaves.Length, 3);
            var auger = Field<ToolItem>(soil, "auger");
            foreach (DropZone zone in new[] { Field<DropZone>(soil, "hole"), Field<DropZone>(soil, "rockPoint") })
                CollectionAssert.AreEqual(new[] { auger }, Array<ToolItem>(zone, "accepts"), zone.name);
            Assert.AreSame(auger, Field<ToolItem>(Field<HoldTarget>(soil, "bagFill"), "tool"));
            CollectionAssert.AreEquivalent(new[] { false, true },
                Array<Autohand.Hand>(Field<AugerHandle>(soil, "handle"), "hands").Select(h => h.left), "El mango se toma con cualquiera de las dos manos.");

            // Clavado, el mango queda donde las pruebas de alcance revisan su comienzo: la punta 2 cm bajo el terreno, en su eje.
            Transform planted = Array<Transform>(Field<DropZone>(soil, "hole"), "slots").Single();
            Vector3 tip = planted.TransformPoint(auger.transform.InverseTransformPoint(auger.Tip.position));
            Assert.AreEqual(-0.02f, tip.y, 0.005f, "Punta clavada");
            Assert.AreEqual(1f, Vector3.Dot(auger.Tip.up, Vector3.up), 1e-3f, "El barreno está de pie");
        }

        /// <summary>Tres anillos, uno por zona de la orilla; solo el de la zona plana es seguro y ninguno dice cuál es.</summary>
        [Test]
        public void LaOrilla_TieneTresAnillosYSoloUnoSeguro()
        {
            WaterSampleTask water = _tasks.OfType<WaterSampleTask>().Single();
            SafeButton[] banks = Array<SafeButton>(water, "banks");
            Assert.AreEqual(3, banks.Length);
            CollectionAssert.AllItemsAreUnique(banks);
            CollectionAssert.Contains(banks, Field<SafeButton>(water, "safeBank"));
            GameObject[] runningOnly = Array<GameObject>(water, "runningOnly");
            foreach (SafeButton bank in banks)
            {
                Assert.IsTrue(runningOnly.Any(r => bank.transform.IsChildOf(r.transform)), $"{bank.name} se ve con la tarea quieta.");
                Assert.IsEmpty(bank.GetComponentInParent<Canvas>(true).GetComponentsInChildren<TMPro.TMP_Text>(true), $"{bank.name} delata la zona con un texto.");
            }
        }

        /// <summary>Cada elemento de la maleta tiene su objeto en el río para reponerlo, y el alistamiento registra los mismos seis.</summary>
        [Test]
        public void LaReposicion_CubreLosSeisElementosDeLaMaleta()
        {
            WaterSampleTask water = _tasks.OfType<WaterSampleTask>().Single();
            FieldKitTask kit = _tasks.OfType<FieldKitTask>().Single();
            Assert.AreSame(Field<FieldKitRecord>(kit, "record"), Field<FieldKitRecord>(water, "record"), "El río debe leer lo que guardó el alistamiento.");
            KitElement[] all = (KitElement[])System.Enum.GetValues(typeof(KitElement));

            SerializedProperty supplies = new SerializedObject(water).FindProperty("supplies");
            var river = Enumerable.Range(0, supplies.arraySize).Select(supplies.GetArrayElementAtIndex).ToArray();
            CollectionAssert.AreEquivalent(all, river.Select(s => (KitElement)s.FindPropertyRelative("element").enumValueIndex));
            foreach (SerializedProperty supply in river)
            {
                var element = (KitElement)supply.FindPropertyRelative("element").enumValueIndex;
                var item = (ToolItem)supply.FindPropertyRelative("item").objectReferenceValue;
                Assert.IsNotNull(item, element.ToString());
                Assert.IsTrue(item.transform.IsChildOf(water.transform), $"{element}: {item.name} no es de la muestra de agua.");
                // Las planillas y el esfero solo se usan si hay que reponerlos; lo demás vuelve a su sitio de trabajo.
                bool supplyOnly = element == KitElement.Forms || element == KitElement.Pen;
                Assert.AreEqual(supplyOnly, supply.FindPropertyRelative("workSpot").objectReferenceValue == null, element + ": sitio de trabajo");
            }

            SerializedProperty packed = new SerializedObject(kit).FindProperty("supplies");
            var lab = Enumerable.Range(0, packed.arraySize).Select(packed.GetArrayElementAtIndex).ToArray();
            CollectionAssert.IsSubsetOf(all, lab.Select(s => (KitElement)s.FindPropertyRelative("element").enumValueIndex).Distinct());
            ToolItem[] entries = Entries(kit).Select(e => (ToolItem)e.FindPropertyRelative("item").objectReferenceValue).ToArray();
            foreach (SerializedProperty supply in lab) CollectionAssert.Contains(entries, supply.FindPropertyRelative("item").objectReferenceValue);
            Assert.AreEqual(1, lab.Count(s => !s.FindPropertyRelative("usable").boolValue), "Solo el multiparámetro descargado llega sin servir.");
        }

        /// <summary>El frasco tiene tapa, boca y fondo; cabe en el soporte y en la nevera, y la sonda alcanza su fondo.</summary>
        [Test]
        public void ElFrasco_TieneTapaBocaYFondoYCabeDondeVa()
        {
            WaterSampleTask water = _tasks.OfType<WaterSampleTask>().Single();
            SampleBottle bottle = Field<SampleBottle>(water, "bottle");
            Transform mouth = Field<Transform>(bottle, "mouth"), bottom = Field<Transform>(bottle, "innerBottom");
            Assert.IsNotNull(Field<GameObject>(bottle, "cap"));
            Assert.IsNotNull(Field<ParticleSystem>(bottle, "bubbles"));
            WaterSettings settings = Field<AmbientalParameters>(water, "parameters").water;
            Assert.GreaterOrEqual(bottom.InverseTransformPoint(mouth.position).y, settings.innerHeight, "La sonda debe caber hasta la boca.");
            Assert.Greater(Vector3.Dot(Vector3.up, bottle.transform.InverseTransformDirection(mouth.up)), 0.999f, "La boca debe mirar hacia afuera del frasco.");
            CapTouch touch = bottle.GetComponentInChildren<CapTouch>(true);
            Assert.IsNotNull(touch, "Sin el toque de la tapa no se destapa.");
            Assert.IsTrue(touch.GetComponent<Collider>().isTrigger);
            Assert.AreSame(bottle, Field<SampleBottle>(touch, "bottle"));
            ToolItem item = bottle.GetComponent<ToolItem>();
            foreach (DropZone zone in new[] { Field<DropZone>(water, "stand"), Field<DropZone>(water, "cooler") })
                CollectionAssert.AreEqual(new[] { item }, Array<ToolItem>(zone, "accepts"), zone.name);

            ToolItem probe = Field<ToolItem>(water, "probe");
            var grip = (BoxCollider)probe.GetComponent<Collider>();
            float tip = probe.transform.InverseTransformPoint(probe.Tip.position).y;
            Assert.Greater(grip.center.y - grip.size.y / 2f, tip + settings.innerHeight, "Si la varilla chocara, la sonda no entraría al frasco.");
            CollectionAssert.Contains(Array<GameObject>(water, "probeKit"), probe.gameObject);
        }

        /// <summary>
        /// La nevera y el frasco son los modelos abribles del diseñador: las tapas son sus piezas, no un corte de la malla, y el
        /// frasco trae su agua, apagada hasta llenarlo. La reposición es su caja rotulada. Los originales de la escena siguen
        /// ocultos al jugar, y los prefabs de apoyo del armado no quedan en la escena.
        /// </summary>
        [Test]
        public void LaNeveraYElFrasco_SonLosModelosAbriblesDelDisenador()
        {
            WaterSampleTask water = _tasks.OfType<WaterSampleTask>().Single();
            SampleBottle bottle = Field<SampleBottle>(water, "bottle");
            GameObject cap = Field<GameObject>(bottle, "cap");
            Assert.AreEqual("Kit_03_Frasco_Tapa", cap.GetComponent<MeshFilter>().sharedMesh.name, "La tapa del frasco es la pieza del modelo.");
            GameObject inside = Field<GameObject>(bottle, "water");
            Assert.IsNotNull(inside, "El frasco trae su agua.");
            Assert.AreEqual("Kit_03_Frasco_Agua", inside.GetComponent<MeshFilter>().sharedMesh.name);
            Assert.IsFalse(inside.activeSelf, "El agua se ve solo cuando el frasco se llena.");
            Renderer glass = bottle.GetComponentsInChildren<Renderer>(true).Single(r => r.name == "Kit_03_Frasco_Ambar");
            Assert.Greater(inside.GetComponent<Renderer>().rendererPriority, glass.rendererPriority,
                "Los dos son transparentes: el agua se dibuja después del vidrio, o el vidrio la tapa.");

            HingedLid lid = Field<HingedLid>(water, "coolerLid");
            CollectionAssert.Contains(lid.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh.name).ToArray(), "Kit_08_Nevera_Tapa",
                "La tapa de la nevera es la pieza del modelo, sobre su bisagra.");
            Assert.IsFalse(lid.GetComponentInParent<ToolItem>(true).GetComponentsInChildren<Transform>(true).Any(t => t.name == "Forro"),
                "La nevera nueva ya es hueca: no lleva forro generado.");

            SupplyTable supply = Field<SupplyTable>(water, "supply");
            CollectionAssert.Contains(supply.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh.name).ToArray(), "Repo_Caja",
                "La reposición es la caja rotulada del diseñador.");

            GameObject[] hidden = All<ArtStandIn>().SelectMany(a => a.Originals).ToArray();
            foreach (string original in new[] { "Kit_08_Nevera_Icopor", "Kit_03_Frasco_Ambar" })
                Assert.IsTrue(hidden.Any(o => o != null && o.name == original && o.transform.root.name == "Zona_SENA_Modulo1"), original + " de la escena debe ocultarse al jugar.");
            CollectionAssert.IsEmpty(_opened.Scene.GetRootGameObjects().Where(r => r.name.StartsWith("PF_")).Select(r => r.name),
                "Los prefabs de apoyo del armado no se guardan en la escena.");
        }

        /// <summary>El agua y la corriente son las del ambiente: la superficie está a la altura del río y río arriba es hacia donde no corre.</summary>
        [Test]
        public void ElRio_CorreComoLoMueveElAmbiente()
        {
            WaterSampleTask water = _tasks.OfType<WaterSampleTask>().Single();
            Bounds river = All<MeshRenderer>().Single(r => r.name == "Rio_Agua").bounds;
            Assert.AreEqual(river.max.y, Field<Transform>(water, "waterSurface").position.y, 0.02f);
            Assert.Greater(Vector3.Dot(Field<Transform>(water, "upstream").forward, Vector3.left), 0.99f, "El agua corre hacia +X: río arriba es -X.");
        }

        [Test]
        public void LaMaleta_RecibeLosDiezElementos()
        {
            FieldKitTask kit = _tasks.OfType<FieldKitTask>().Single();
            var suitcase = Field<DropZone>(kit, "suitcase");
            ToolItem[] items = Entries(kit).Select(e => e.FindPropertyRelative("item").objectReferenceValue).Cast<ToolItem>().ToArray();
            Assert.AreEqual(10, items.Length);
            CollectionAssert.IsSubsetOf(Array<ToolItem>(kit, "protection"), items);
            ToolItem[] accepted = Array<ToolItem>(suitcase, "accepts");
            Assert.IsTrue(accepted.Length == 0 || items.All(accepted.Contains), "La maleta debe recibir cualquiera de los diez: elegir es parte de la tarea.");
            Assert.GreaterOrEqual(Array<Transform>(suitcase, "slots").Length, items.Length);
        }

        [Test]
        public void CadaResiduo_TieneSuCanecaYLasCanecasLoReciben()
        {
            WasteClosingTask closing = _tasks.OfType<WasteClosingTask>().Single();
            SerializedProperty residues = new SerializedObject(closing).FindProperty("residues");
            DropZone[] bins = Array<DropZone>(closing, "bins");
            Assert.AreEqual(4, residues.arraySize);
            Assert.AreEqual(3, bins.Length);
            ToolItem[] items = Enumerable.Range(0, residues.arraySize).Select(i => (ToolItem)residues.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue).ToArray();
            for (int i = 0; i < residues.arraySize; i++)
            {
                var bin = (DropZone)residues.GetArrayElementAtIndex(i).FindPropertyRelative("bin").objectReferenceValue;
                CollectionAssert.Contains(bins, bin, items[i].name);
            }
            // Cualquier residuo cabe en cualquier caneca: equivocarse de caneca tiene que ser posible.
            foreach (DropZone bin in bins) CollectionAssert.IsSubsetOf(items, Array<ToolItem>(bin, "accepts"), bin.name);
        }

        /// <summary>Todo lo que se agarra o donde se deja algo queda al alcance de la mano, sin caminar.</summary>
        [Test]
        public void LoQueSeUsa_SeAlcanzaSinCaminar()
        {
            var report = new StringBuilder();
            foreach (TaskView view in Views)
            {
                _look.At(view.Task);
                foreach (Collider collider in view.Content.SelectMany(c => c.GetComponentsInChildren<ToolItem>(true).Select(i => i.GetComponent<Collider>())
                             .Concat(c.GetComponentsInChildren<DropZone>(true).Select(z => z.GetComponent<Collider>()))))
                foreach (float eyes in EyeHeights)
                {
                    Vector3 shoulder = Shoulder(view.Player, collider.bounds.center, eyes);
                    float distance = Vector3.Distance(shoulder, collider.ClosestPoint(shoulder));
                    float limit = Reach * eyes / SeatedEyes;
                    if (distance > limit) report.AppendLine($"{view.Name} · {collider.name} · ojos a {eyes:0.00} m: a {distance:0.00} m del hombro; el límite es {limit:0.00} m");
                }
            }
            Assert.IsEmpty(report.ToString(), report.ToString());
        }

        /// <summary>Nada queda flotando: debajo de cada objeto hay una mesa, el piso o la maleta.</summary>
        [Test]
        public void LoQueSeAgarra_EstaApoyadoEnAlgo()
        {
            var report = new StringBuilder();
            foreach (TaskController task in _tasks)
            {
                // Cada objeto en su sitio, ya a la vista: mientras se elige, los sitios están apagados.
                _look.Reached(task);
                foreach (ToolItem item in Content(task).SelectMany(c => c.GetComponentsInChildren<ToolItem>(true)))
                {
                    Bounds bounds = item.GetComponent<Collider>().bounds;
                    const float gap = 0.03f;
                    bool rests = Physics.RaycastAll(bounds.center, Vector3.down, bounds.extents.y + gap, ~0, QueryTriggerInteraction.Ignore)
                        .Any(h => !h.collider.transform.IsChildOf(item.transform) && h.collider.GetComponentInParent<ToolItem>() == null);
                    if (!rests) report.AppendLine($"{task.name} · {item.name} flota");
                }
            }
            Assert.IsEmpty(report.ToString(), report.ToString());
        }

        /// <summary>Con la asistencia, cada objeto se elige con el rayo y cada lugar se señala; las dos manos tienen rayo.</summary>
        [Test]
        public void LaAsistencia_CubreCadaObjetoYCadaLugar()
        {
            var report = new StringBuilder();
            foreach (TaskController task in _tasks)
            {
                AssistedCarry carry = task.GetComponentInChildren<AssistedCarry>(true);
                Assert.IsNotNull(carry, task.name);
                SerializedProperty picks = new SerializedObject(carry).FindProperty("items"), drops = new SerializedObject(carry).FindProperty("zones");
                var picked = new HashSet<Object>();
                for (int i = 0; i < picks.arraySize; i++)
                {
                    SerializedProperty pick = picks.GetArrayElementAtIndex(i);
                    picked.Add(pick.FindPropertyRelative("item").objectReferenceValue);
                    var target = (AssistTarget)pick.FindPropertyRelative("target").objectReferenceValue;
                    if (target == null || Field<TaskController>(target, "task") != task || pick.FindPropertyRelative("mark").objectReferenceValue == null)
                        report.AppendLine($"{task.name} · elegir {pick.FindPropertyRelative("item").objectReferenceValue?.name}: incompleto");
                }
                var dropped = new HashSet<Object>();
                for (int i = 0; i < drops.arraySize; i++)
                {
                    SerializedProperty drop = drops.GetArrayElementAtIndex(i);
                    dropped.Add(drop.FindPropertyRelative("zone").objectReferenceValue);
                    var target = (AssistTarget)drop.FindPropertyRelative("target").objectReferenceValue;
                    if (target == null || Field<TaskController>(target, "task") != task)
                        report.AppendLine($"{task.name} · dejar en {drop.FindPropertyRelative("zone").objectReferenceValue?.name}: incompleto");
                }
                foreach (ToolItem item in Content(task).SelectMany(c => c.GetComponentsInChildren<ToolItem>(true)).Where(i => !picked.Contains(i)))
                    report.AppendLine($"{task.name} · {item.name} no se puede elegir con el rayo");
                foreach (DropZone zone in Content(task).SelectMany(c => c.GetComponentsInChildren<DropZone>(true)).Where(z => !dropped.Contains(z)))
                    report.AppendLine($"{task.name} · {zone.name} no se puede señalar con el rayo");
            }
            Assert.IsEmpty(report.ToString(), report.ToString());

            AssistPointer[] pointers = All<AssistPointer>().ToArray();
            CollectionAssert.AreEquivalent(new[] { false, true }, pointers.Select(p => new SerializedObject(p).FindProperty("leftHand").boolValue));
            foreach (AssistPointer pointer in pointers)
            {
                CollectionAssert.AreEquivalent(_tasks, Array<TaskController>(pointer, "tasks"), pointer.name);
                Assert.IsNotNull(Field<LineRenderer>(pointer, "beam"), pointer.name);
                Assert.IsNotNull(Field<HandCanvasPointer>(pointer, "panels"), pointer.name);
            }
        }

        /// <summary>
        /// Los originales del diseñador siguen en su lugar y encendidos en la escena guardada: solo se apagan al jugar.
        /// Una tarea que usa el arte donde está, como el sonómetro en su trípode, no copia nada ni oculta nada.
        /// </summary>
        [Test]
        public void LosOriginalesDelDisenador_SiguenEnSuEscena()
        {
            using (new AmbientalLook(new TaskController[0]))
            {
                var hidden = new HashSet<string>();
                foreach (TaskController task in _tasks)
                {
                    GameObject[] originals = AmbientalLook.StandInsOf(task).SelectMany(s => s.Originals).ToArray();
                    Transform[] copied = Content(task).SelectMany(c => c.GetComponentsInChildren<Transform>(true)).Where(t => t.name == "Modelo")
                        .SelectMany(m => m.Cast<Transform>()).ToArray();
                    // Lo copiado tiene su original oculto, por esta tarea o por una anterior: en el río van las copias de lo que se
                    // guardó en la maleta, y su original ya lo ocultó el alistamiento. Si el original sigue a la vista, la copia es
                    // una pieza más puesta en otro sitio (la repisa del cierre) y no se le encima.
                    hidden.UnionWith(originals.Where(o => o != null).Select(o => o.name));
                    foreach (Transform copy in copied.Where(c => !hidden.Contains(c.name)))
                    {
                        // Una pieza nueva del diseñador, como la caja de reposición, no tiene original en la escena.
                        if (IsNewProp(copy)) continue;
                        Bounds original = BoundsOf(Designer(copy.name));
                        Assert.IsFalse(original.Intersects(BoundsOf(copy)), $"{task.name}: {copy.name} se copia encima de su original, que sigue a la vista.");
                    }
                    if (originals.Length > 0) Assert.IsNotEmpty(copied, $"{task.name} oculta originales sin copiarlos.");
                    CollectionAssert.AllItemsAreNotNull(originals, task.name);
                    foreach (GameObject original in originals)
                        Assert.IsFalse(original.transform.root.name.EndsWith("(generado)"), $"{original.name} es una copia, no del diseñador.");
                }
            }
        }

        [Test]
        public void ElTableroYLosAvisos_SeVenCompletosEnCadaTarea()
        {
            TaskHud hud = All<TaskHud>().Single();
            var report = new StringBuilder();
            foreach (TaskView view in Views)
            {
                _look.At(view.Task);
                RectTransform[] seen = ShowBoard(hud, view);
                foreach (float eyes in EyeHeights)
                {
                    string blockers = Blockers(view.Player.position + Vector3.up * eyes, seen, hud.transform);
                    if (blockers.Length > 0) report.AppendLine($"{view.Name} · ojos a {eyes:0.00} m: {blockers}");
                }
            }
            Assert.IsEmpty(report.ToString(), "Algo se interpone entre los ojos y el tablero:\n" + report);
        }

        /// <summary>Mirando el trabajo al frente, la lista de pasos se lee con un giro leve de la cabeza y ningún aviso la tapa.</summary>
        [Test]
        public void ElTablero_SeLeeCasiSinGirarLaCabeza()
        {
            TaskHud hud = All<TaskHud>().Single();
            var report = new StringBuilder();
            foreach (TaskView view in Views)
            {
                RectTransform[] seen = ShowBoard(hud, view);
                RectTransform board = seen[0], notice = seen[1];
                foreach (float eyes in EyeHeights)
                {
                    Rect boardView = ViewFrom(view.Player, eyes, board), noticeView = ViewFrom(view.Player, eyes, notice);
                    string where = $"{view.Name} · ojos a {eyes:0.00} m · tablero {boardView} · aviso {noticeView}";
                    if (Mathf.Max(-boardView.xMin, boardView.xMax) > EasyGlance) report.AppendLine("Muy a un lado: " + where);
                    if (boardView.Overlaps(noticeView)) report.AppendLine("El aviso tapa el tablero: " + where);
                }
            }
            Assert.IsEmpty(report.ToString(), report.ToString());
        }

        /// <summary>Para elegir hay que leer: el nombre y la tarjeta de cada objeto se ven enteros desde la estación, sentado y de pie.</summary>
        [Test]
        public void LosRotulosYLasTarjetas_SeLeenDesdeLaEstacion()
        {
            var report = new StringBuilder();
            foreach (TaskView view in Views)
            {
                _look.At(view.Task);
                foreach (ToolItem item in view.Content.SelectMany(c => c.GetComponentsInChildren<ToolItem>(true)))
                foreach (float eyes in EyeHeights)
                {
                    Vector3 eye = view.Player.position + Vector3.up * eyes;
                    foreach (RectTransform sign in Canvases(item.transform))
                    {
                        Face(sign, eye);
                        string blockers = Blockers(eye, new[] { sign }, sign);
                        if (blockers.Length > 0) report.AppendLine($"{view.Name} · {item.name} · {sign.name} · ojos a {eyes:0.00} m: {blockers}");
                    }
                }
            }
            Assert.IsEmpty(report.ToString(), report.ToString());
        }

        /// <summary>La pausa sale donde está el panel: los botones de la tarea no pueden quedar delante de él ni del tablero.</summary>
        [Test]
        public void LosBotonesDeLaTarea_NoTapanElPanelNiElTablero()
        {
            FloatingPanel[] panels = All<FloatingPanel>().ToArray();
            TaskHud hud = All<TaskHud>().Single();
            RectTransform board = Canvases(hud.transform).Single(c => c.name == "Lienzo");
            var report = new StringBuilder();
            foreach (TaskView site in Views)
            {
                hud.MoveTo(site.Hud, site.Notice);
                foreach (float eyes in EyeHeights)
                {
                    foreach (FloatingPanel panel in panels) panel.MoveTo(site.Panel, eyes);
                    var covered = panels.SelectMany(p => Canvases(p.transform)).Append(board)
                        .Select(c => (c.GetComponentInParent<FloatingPanel>()?.name ?? "tablero", ViewFrom(site.Player, eyes, c))).ToArray();
                    foreach (SafeButton button in site.Content.SelectMany(c => c.GetComponentsInChildren<SafeButton>(true)))
                    {
                        Rect view = ViewFrom(site.Player, eyes, (RectTransform)button.GetComponentInParent<Canvas>(true).rootCanvas.transform);
                        foreach ((string name, Rect area) in covered.Where(c => c.Item2.Overlaps(view)))
                            report.AppendLine($"{site.Name} · {button.name} · ojos a {eyes:0.00} m: tapa {name}");
                    }
                }
            }
            Assert.IsEmpty(report.ToString(), report.ToString());
        }

        /// <summary>La pantalla del sonómetro se ve siempre en la estación; sus tres botones, solo con la tarea en curso.</summary>
        [Test]
        public void ElSonometro_TieneSuPantallaYTresBotonesDistintos()
        {
            NoiseMeasurementTask noise = _tasks.OfType<NoiseMeasurementTask>().Single();
            SoundMeter meter = Field<SoundMeter>(noise, "meter");
            Assert.IsNotNull(meter);
            foreach (string text in new[] { "level", "status", "saved" }) Assert.IsNotNull(Field<TMPro.TextMeshProUGUI>(meter, text), text);
            SafeButton[] keys = new[] { "startButton", "pauseButton", "saveButton" }.Select(k => Field<SafeButton>(noise, k)).ToArray();
            CollectionAssert.AllItemsAreNotNull(keys);
            CollectionAssert.AllItemsAreUnique(keys);
            GameObject[] runningOnly = Array<GameObject>(noise, "runningOnly");
            foreach (SafeButton key in keys)
                Assert.IsTrue(runningOnly.Any(r => key.transform.IsChildOf(r.transform)), $"{key.name} se ve con la tarea quieta.");
            Assert.IsFalse(runningOnly.Any(r => meter.transform.IsChildOf(r.transform)), "La pantalla debe verse al llegar.");

            _look.At(noise);
            var report = new StringBuilder();
            RectTransform[] seen = { (RectTransform)meter.transform, (RectTransform)keys[0].GetComponentInParent<Canvas>(true).rootCanvas.transform };
            foreach (float eyes in EyeHeights)
            {
                string blockers = Blockers(noise.PlayerSpot.position + Vector3.up * eyes, seen, meter.transform);
                if (blockers.Length > 0) report.AppendLine($"ojos a {eyes:0.00} m: {blockers}");
            }
            Assert.IsEmpty(report.ToString(), "Algo tapa el sonómetro:\n" + report);
        }

        /// <summary>
        /// Nada en el tablero delata si una pausa o una captura valió: cada paso se marca al guardar una medición, sea cual
        /// sea, y la única pista sirve para cualquier momento.
        /// </summary>
        [Test]
        public void LaMedicionDeRuido_MarcaLosPasosAlGuardarSinDelatarLaValoracion()
        {
            NoiseMeasurementTask noise = _tasks.OfType<NoiseMeasurementTask>().Single();
            NoiseSettings settings = Field<AmbientalParameters>(noise, "parameters").noise;
            Assert.AreEqual(settings.captures, noise.Definition.steps.Count, "Un paso por medición guardada.");
            foreach (EventDefinition item in noise.Definition.events)
                Assert.Less(item.step, 0, $"{item.id} marcaría su paso al resolverse y delataría la valoración.");
            Assert.AreEqual(1, noise.Definition.events.Count(e => !string.IsNullOrEmpty(e.hint)), "Una sola pista, la misma pase lo que pase.");
        }

        /// <summary>Cada interferencia del sorteo existe en la escena, suena y usa el arte del diseñador sin copiarlo.</summary>
        [Test]
        public void LasInterferencias_SonLasDelSorteoYUsanElArteDelDisenador()
        {
            NoiseMeasurementTask noise = _tasks.OfType<NoiseMeasurementTask>().Single();
            NoiseSettings settings = Field<AmbientalParameters>(noise, "parameters").noise;
            TimedInterference[] interferences = Array<TimedInterference>(noise, "interferences");
            CollectionAssert.AreEquivalent(settings.interferences.variants, interferences.Select(i => i.Id));
            foreach (TimedInterference interference in interferences)
                Assert.IsNotNull(Field<AudioSource>(interference, "sound")?.clip, interference.Id + " no suena.");

            var plane = interferences.OfType<PlaneFlyover>().Single();
            Transform art = Field<Transform>(plane, "plane");
            Assert.IsFalse(art.root.name.EndsWith("(generado)"), "El avión debe ser el del diseñador.");
            Vector3 from = noise.PlayerSpot.InverseTransformPoint(new SerializedObject(plane).FindProperty("from").vector3Value);
            Vector3 to = noise.PlayerSpot.InverseTransformPoint(new SerializedObject(plane).FindProperty("to").vector3Value);
            Assert.IsTrue(from.x < 0f && to.x > 0f && from.z > 50f && to.z > 50f, $"El vuelo debe cruzar al frente: {from} → {to}");

            var dog = interferences.OfType<BarkingDog>().Single();
            var animator = Field<Animator>(dog, "dog");
            Assert.IsFalse(animator.transform.root.name.EndsWith("(generado)"), "El perro debe ser el del diseñador.");
            var controller = (UnityEditor.Animations.AnimatorController)animator.runtimeAnimatorController;
            string[] states = controller.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
            foreach (string state in new[] { "idleState", "barkState" })
                CollectionAssert.Contains(states, new SerializedObject(dog).FindProperty(state).stringValue, state);

            string[] events = new SerializedObject(noise).FindProperty("interferenceEventIds") is SerializedProperty ids
                ? Enumerable.Range(0, ids.arraySize).Select(i => ids.GetArrayElementAtIndex(i).stringValue).ToArray() : new string[0];
            Assert.AreEqual(settings.captures, events.Length);
            foreach (string id in events.Append(new SerializedObject(noise).FindProperty("cleanEventId").stringValue)
                         .Append(new SerializedObject(noise).FindProperty("allValidEventId").stringValue))
                Assert.IsTrue(noise.Definition.events.Any(e => e.id == id), id + " no está en la tarea.");
            Assert.IsNotNull(Field<SenaAmbiental.AmbAmbiente>(noise, "scenery"), "Sin el ambiente, el camión cruza durante la medición.");
        }

        /// <summary>
        /// El perro y la ráfaga se oyen desde donde se mide con casi todo su volumen, como el avión: una interferencia que
        /// no se oye no se puede atender. El volumen que llega es el de la fuente por la caída con la distancia.
        /// </summary>
        [Test]
        public void LasInterferenciasCercanas_SeOyenDesdeDondeSeMide()
        {
            NoiseMeasurementTask noise = _tasks.OfType<NoiseMeasurementTask>().Single();
            Vector3 ears = noise.PlayerSpot.position + Vector3.up * 1.6f;
            foreach (TimedInterference interference in Array<TimedInterference>(noise, "interferences").Where(i => !(i is PlaneFlyover)))
            {
                AudioSource sound = Field<AudioSource>(interference, "sound");
                Assert.AreEqual(AudioRolloffMode.Logarithmic, sound.rolloffMode, interference.Id);
                float distance = Vector3.Distance(sound.transform.position, ears);
                float heard = sound.volume * Mathf.Min(1f, sound.minDistance / distance);
                Assert.GreaterOrEqual(heard, 0.75f, $"{interference.Id} llega con {heard:P0} a {distance:F1} m.");
            }
        }

        /// <summary>La ráfaga se arma con la pieza común del viento: polvo fino, nube baja y hojas, sin cuadros ni rayas.</summary>
        [Test]
        public void LaRafaga_TienePolvoNubeYHojas()
        {
            NoiseMeasurementTask noise = _tasks.OfType<NoiseMeasurementTask>().Single();
            WindGust gust = Array<TimedInterference>(noise, "interferences").OfType<WindGust>().Single();
            CollectionAssert.IsEmpty(WindAudit.Problems(Field<ParticleSystem>(gust, "dust")).ToArray());
        }

        // ---------- Ayudas ----------

        private static T Field<T>(Object owner, string name) where T : Object =>
            (T)new SerializedObject(owner).FindProperty(name).objectReferenceValue;

        private static T[] Array<T>(Object owner, string name) where T : Object
        {
            SerializedProperty list = new SerializedObject(owner).FindProperty(name);
            return Enumerable.Range(0, list.arraySize).Select(i => (T)list.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        }

        private static IEnumerable<SerializedProperty> Entries(FieldKitTask kit)
        {
            SerializedProperty entries = new SerializedObject(kit).FindProperty("entries");
            return Enumerable.Range(0, entries.arraySize).Select(entries.GetArrayElementAtIndex);
        }

        /// <summary>
        /// El tablero como lo ve la persona en esa tarea: se encoge a la lista de pasos y el resto del lienzo queda vacío.
        /// Devuelve el marco visible y el aviso.
        /// </summary>
        private static RectTransform[] ShowBoard(TaskHud hud, TaskView view)
        {
            hud.MoveTo(view.Hud, view.Notice);
            hud.Show(string.Empty, view.Task.Definition.title, view.Task.Definition.steps, 0);
            Physics.SyncTransforms();
            var frame = Field<RectTransform>(hud, "frame");
            return new[] { frame, Canvases(hud.transform).Single(c => c.name == "Aviso") };
        }

        /// <summary>Pone el rótulo como queda en el visor: sobre su objeto y de frente a los ojos.</summary>
        private static void Face(RectTransform sign, Vector3 eye)
        {
            if (sign.TryGetComponent(out CaptionBillboard billboard))
                sign.position = sign.parent.position + Vector3.up * new SerializedObject(billboard).FindProperty("height").floatValue;
            sign.rotation = Quaternion.LookRotation(sign.position - eye);
            Physics.SyncTransforms();
        }

        private static GameObject[] Content(TaskController task) => Array<GameObject>(task, "content");

        /// <summary>Cada sitio de cada tarea: la muestra de agua tiene la orilla y el agua.</summary>
        private IEnumerable<TaskView> Views => _tasks.SelectMany(AmbientalLook.ViewsOf);

        private static Vector3 Shoulder(Transform person, Vector3 toward, float eyes)
        {
            float side = person.InverseTransformPoint(toward).x < 0f ? -ShoulderSide : ShoulderSide;
            return person.TransformPoint(new Vector3(side, eyes - ShoulderDrop, 0f));
        }

        /// <summary>Espacio que ocupa un lienzo en la mirada, en grados hacia la derecha y hacia arriba del frente de la persona.</summary>
        private static Rect ViewFrom(Transform person, float eyes, RectTransform canvas)
        {
            var corners = new Vector3[4];
            canvas.GetWorldCorners(corners);
            Vector3[] seen = corners.Select(c => person.InverseTransformPoint(c) - Vector3.up * eyes).ToArray();
            float[] side = seen.Select(p => Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg).ToArray();
            float[] rise = seen.Select(p => Mathf.Atan2(p.y, new Vector2(p.x, p.z).magnitude) * Mathf.Rad2Deg).ToArray();
            return Rect.MinMaxRect(side.Min(), rise.Min(), side.Max(), rise.Max());
        }

        /// <summary>El objeto del diseñador con ese nombre: el que no cuelga de lo generado.</summary>
        private bool IsNewProp(Transform copy) =>
            copy.GetComponentsInChildren<MeshFilter>(true).All(f => AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Props))
            && !All<Transform>().Any(t => t.name == copy.name && !t.root.name.EndsWith("(generado)") && t.GetComponentInParent<TaskController>(true) == null);

        private Transform Designer(string name) =>
            All<Transform>().Single(t => t.name == name && !t.root.name.EndsWith("(generado)") && t.GetComponentInParent<TaskController>(true) == null);

        /// <summary>La caja de sus mallas en el mundo, calculada a mano: lo inactivo no tiene caja de renderizado.</summary>
        private static Bounds BoundsOf(Transform part)
        {
            Vector3[] corners = part.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).SelectMany(f =>
            {
                Bounds local = f.sharedMesh.bounds;
                return new[] { -1f, 1f }.SelectMany(x => new[] { -1f, 1f }.SelectMany(y => new[] { -1f, 1f }.Select(z =>
                    f.transform.TransformPoint(local.center + Vector3.Scale(local.extents, new Vector3(x, y, z))))));
            }).ToArray();
            Assert.IsNotEmpty(corners, part.name);
            var bounds = new Bounds(corners[0], Vector3.zero);
            foreach (Vector3 corner in corners) bounds.Encapsulate(corner);
            return bounds;
        }

        private static RectTransform[] Canvases(Transform board) =>
            board.GetComponentsInChildren<Canvas>(true).Where(c => c.isRootCanvas || c.transform.parent == board).Select(c => (RectTransform)c.transform).ToArray();

        /// <summary>Lanza rayos a una cuadrícula de cada lienzo y nombra lo que se cruza antes de llegar.</summary>
        private static string Blockers(Vector3 eye, RectTransform[] canvases, Transform own)
        {
            var hits = new Dictionary<string, int>();
            int total = 0;
            var corners = new Vector3[4];
            foreach (RectTransform canvas in canvases)
            {
                canvas.GetWorldCorners(corners);
                for (int column = 0; column < Columns; column++)
                for (int row = 0; row < Rows; row++)
                {
                    float u = Mathf.Lerp(0.03f, 0.97f, column / (Columns - 1f)), v = Mathf.Lerp(0.03f, 0.97f, row / (Rows - 1f));
                    Vector3 point = Vector3.Lerp(Vector3.Lerp(corners[0], corners[3], u), Vector3.Lerp(corners[1], corners[2], u), v);
                    Vector3 toPoint = point - eye;
                    total++;
                    foreach (RaycastHit hit in Physics.RaycastAll(eye, toPoint.normalized, toPoint.magnitude - 0.005f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        // Las cajas para agarrar o tocar no se ven: solo tapa lo que se dibuja.
                        if (!hit.collider.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled) continue;
                        if (hit.collider.transform.IsChildOf(own) || hit.collider.GetComponentInParent<AutoHandPlayer>() != null) continue;
                        // Las siluetas de los destinos son traslúcidas: dejan ver lo que hay detrás.
                        if (hit.collider.GetComponentsInParent<Transform>(true).Any(t => t.name == "Silueta")) continue;
                        hits[hit.collider.name] = hits.TryGetValue(hit.collider.name, out int count) ? count + 1 : 1;
                    }
                }
            }
            return string.Join(", ", hits.OrderByDescending(h => h.Value).Select(h => $"{h.Key} ({h.Value}/{total})"));
        }
    }
}
