#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using Sena.Tests.PlayMode;
using UnityEngine;
using static Sena.Tests.PlayMode.HandDriver;

namespace Sena.Modulo.Ambiental.PlayTests
{
    internal enum Plan
    {
        /// <summary>Todo bien a la primera.</summary>
        Ideal,
        /// <summary>Errores conocidos que la persona corrige.</summary>
        Corrected,
        /// <summary>Todo bien, sin agarrar nada: con el rayo y el gatillo del modo de asistencia.</summary>
        Assisted,
        /// <summary>Solo pulsa «Comenzar» y deja que el tiempo se agote.</summary>
        Idle,
        /// <summary>Cierra la maleta vacía: en el río se repone todo, cada cosa en el paso que la pide.</summary>
        EmptyKit,
        /// <summary>Lleva el multiparámetro descargado en vez del cargado: en el río se repone solo ese.</summary>
        DrainedMeter,
        /// <summary>Olvida los guantes y las planillas, y en el río toma el frasco sin ponerse los guantes repuestos.</summary>
        ForgotGloves
    }

    /// <summary>
    /// Recorre las tareas de M01 como lo haría una persona. Con la asistencia, el rayo se reemplaza por lo mismo que hace
    /// el puntero: sostener el gatillo sobre un destino que esté disponible.
    /// </summary>
    internal sealed class AmbientalWalkthrough
    {
        private readonly HandDriver _d;
        private readonly ModuleRunner _runner;
        private readonly Plan _plan;

        public AmbientalWalkthrough(HandDriver driver, ModuleRunner runner, Plan plan)
        {
            _d = driver;
            _runner = runner;
            _plan = plan;
        }

        private const float AboveWater = 0.15f, UnderWater = 0.06f;
        // Un cuarto de vuelta por agarre, como una muñeca; correr las manos 35 cm a un lado ladea el barreno más de 10°.
        private const float QuarterTurn = 90f, SideLean = 0.35f, CrankArm = 0.18f;
        private const int MostGrips = 12;

        private bool Corrected => _plan == Plan.Corrected;
        private bool Assisted => _plan == Plan.Assisted;

        private int Failures(string id) => _runner.Events.First(e => e.Id == id).Failures;

        private static readonly string[] GuideLights = { "standGlow", "probeGlow", "bottleGlow" };

        /// <summary>Si la luz de la guía está encendida: sus contornos se ven.</summary>
        private static bool Lit(WaterSampleTask task, string light) =>
            Field<Highlighter>(task, light).GetComponentsInChildren<Transform>(true).Any(t => t.name == "Contorno" && t.gameObject.activeSelf);

        public IEnumerator RunTask(TaskController task)
        {
            if (_plan == Plan.Idle) yield break;
            yield return RestHands(task);
            if (task is FieldKitTask kit) yield return Kit(kit);
            else if (task is WaterSampleTask water) yield return Water(water);
            else if (task is SoilSampleTask soil) yield return Soil(soil);
            else if (task is NoiseMeasurementTask noise) yield return Noise(noise);
            else if (task is WasteClosingTask closing) yield return Closing(closing);
            else Assert.Fail($"No hay recorrido para {task.name}.");
            yield return _d.Release(_d.Right);
            yield return _d.Release(_d.Left);
        }

        // ---------- Acciones comunes ----------

        private IEnumerator RestHands(TaskController task) => RestHands(task.PlayerSpot);

        private IEnumerator RestHands(Transform person)
        {
            yield return _d.Reach(_d.Left, person.TransformPoint(new Vector3(-0.25f, 1f, 0.1f)));
            yield return _d.Reach(_d.Right, person.TransformPoint(new Vector3(0.25f, 1f, 0.1f)));
        }

        /// <summary>Con la mano, o con el rayo si es el recorrido asistido.</summary>
        private IEnumerator Store(ToolItem item, DropZone zone)
        {
            if (Assisted)
            {
                AssistedCarry carry = item.GetComponentInParent<AssistedCarry>();
                yield return Point(PickOf(carry, item));
                Assert.AreEqual(item, carry.Chosen, $"{item.name} no quedó escogido.");
                yield return Point(Field<AssistedDrop[]>(carry, "zones").Single(d => d.zone == zone).target);
            }
            else yield return _d.Place(_d.Right, item, zone);
            yield return Until(() => zone.Contains(item), $"{item.name} en {zone.name}");
        }

        private static AssistTarget PickOf(AssistedCarry carry, ToolItem item) =>
            Field<AssistedPick[]>(carry, "items").Single(p => p.item == item).target;

        /// <summary>
        /// Lo que hace el puntero: solo responde un destino disponible, avanza mientras se sostiene el gatillo
        /// y, completado el gesto, no sigue aunque la persona no suelte.
        /// </summary>
        private static IEnumerator Point(AssistTarget target)
        {
            Assert.IsTrue(target.IsAvailable, $"{target.name} no responde al rayo.");
            float end = Time.time + target.Seconds * 3f;
            while (target.IsAvailable && Time.time < end)
            {
                if (target.Hold(Time.deltaTime)) yield break;
                yield return null;
            }
        }

        private IEnumerator Clean(ToolItem cloth, RubSurface surface)
        {
            if (Assisted)
            {
                AssistedCarry carry = cloth.GetComponentInParent<AssistedCarry>();
                AssistTarget rub = surface.GetComponent<AssistTarget>();
                Assert.IsFalse(rub.IsAvailable, "Sin un paño escogido, la suciedad no debe responder al rayo.");
                yield return Point(PickOf(carry, cloth));
                yield return Point(rub);
            }
            else yield return _d.Rub(_d.Right, cloth, surface);
            yield return Until(() => surface.IsClean, $"{surface.name} limpia");
            yield return _d.Release(_d.Right);
        }

        /// <summary>Saca un elemento de la maleta y lo suelta lejos: vuelve solo a su lugar en la mesa.</summary>
        private IEnumerator TakeOut(ToolItem item, DropZone zone, Vector3 rest)
        {
            yield return _d.Grab(_d.Right, item);
            yield return _d.MoveHeld(_d.Right, item.transform, rest + Vector3.up * 0.15f);
            yield return _d.Release(_d.Right);
            yield return Until(() => !zone.Contains(item) && !item.IsHeld && Vector3.Distance(item.transform.position, rest) < 0.01f, $"{item.name} de vuelta en la mesa");
        }

        // ---------- Tarea 1: la maleta ----------

        private IEnumerator Kit(FieldKitTask task)
        {
            if (_plan == Plan.EmptyKit || _plan == Plan.DrainedMeter || _plan == Plan.ForgotGloves)
            {
                yield return PackForSupply(task);
                yield break;
            }
            var suitcase = Field<DropZone>(task, "suitcase");
            var close = Field<SafeButton>(task, "closeButton");
            KitEntry[] entries = Field<KitEntry[]>(task, "entries");
            ToolItem[] protection = Field<ToolItem[]>(task, "protection");
            ToolItem gloves = entries.Single(e => e.required && protection.Contains(e.item)).item;
            ToolItem[] equipment = entries.Where(e => e.required && e.item != gloves).Select(e => e.item).ToArray();
            ToolItem wrong = entries.First(e => !e.required && !protection.Contains(e.item)).item;
            Vector3 wrongRest = wrong.transform.position;

            // Error de secuencia: guarda un equipo antes que la protección.
            if (Corrected)
            {
                yield return Store(equipment[0], suitcase);
                Assert.AreEqual(1, Failures(Field<string>(task, "sequenceEventId")), "Guardar un equipo antes que la protección es un error.");
            }
            yield return Store(gloves, suitcase);
            foreach (ToolItem item in equipment.Skip(Corrected ? 1 : 0)) yield return Store(item, suitcase);
            if (Corrected)
            {
                // Lleva el multiparámetro descargado, cierra, lee el aviso y lo saca.
                yield return Store(wrong, suitcase);
                yield return Click(close);
                string notice = Find<TaskHud>().LastNotice;
                StringAssert.DoesNotContain(wrong.DisplayName.ToLowerInvariant(), notice.ToLowerInvariant(), "El aviso no revela qué sobra.");
                Assert.IsTrue(task.IsRunning, "El primer cierre con errores solo pide revisar.");
                yield return TakeOut(wrong, suitcase, wrongRest);
            }
            yield return Click(close);
        }

        /// <summary>Cierra la maleta incompleta dos veces: la primera pide revisar, la segunda la cierra como está.</summary>
        private IEnumerator PackForSupply(FieldKitTask task)
        {
            var suitcase = Field<DropZone>(task, "suitcase");
            var close = Field<SafeButton>(task, "closeButton");
            KitSupply[] supplies = Field<KitSupply[]>(task, "supplies");
            IEnumerable<KitSupply> packed = _plan switch
            {
                Plan.DrainedMeter => supplies.Where(s => s.element != KitElement.Multiparameter || !s.usable),
                Plan.ForgotGloves => supplies.Where(s => s.usable && s.element != KitElement.Gloves && s.element != KitElement.Forms),
                _ => Enumerable.Empty<KitSupply>()
            };
            foreach (KitSupply supply in packed) yield return Store(supply.item, suitcase);
            yield return Click(close);
            Assert.IsTrue(task.IsRunning, "El primer cierre incompleto solo pide revisar.");
            yield return Click(close);
        }

        // ---------- Tarea 2: muestra de agua ----------

        private IEnumerator Water(WaterSampleTask task)
        {
            SafeButton[] banks = Field<SafeButton[]>(task, "banks");
            SafeButton safe = Field<SafeButton>(task, "safeBank");
            var site = Field<GameObject>(task, "waterSite");
            Assert.IsFalse(site.activeInHierarchy, "Desde la orilla no se ve lo que espera junto al agua.");
            if (Corrected)
            {
                yield return Click(banks.First(b => b != safe));
                Assert.AreEqual(1, Failures(Field<string>(task, "bankEventId")), "Elegir una orilla rocosa o lodosa es un error.");
                Assert.AreEqual(WaterStage.Bank, task.Stage, "Desde una orilla insegura no se baja al agua.");
                Assert.IsFalse(site.activeInHierarchy, "Una orilla insegura no enciende el sitio junto al agua.");
            }
            yield return Click(safe);
            yield return Until(() => task.Stage == WaterStage.Gear && !Field<bool>(_runner, "_moving"), "junto al agua");
            Assert.IsTrue(site.activeInHierarchy, "Al llegar, el kit está junto al agua.");
            Transform person = Field<TaskSpots>(task, "waterSpots").player;
            yield return RestHands(person);
            bool forgot = _plan == Plan.ForgotGloves;
            if (!forgot) yield return TakeSupplies(task);

            var gloves = Field<WearableItem>(task, "gloves");
            var bottle = Field<SampleBottle>(task, "bottle");
            if (Assisted) yield return Point(Field<AssistTarget>(task, "glovesAssist"));
            else
            {
                if (Corrected || forgot)
                {
                    // Toma el frasco sin guantes; lo suelta y vuelve solo a su lugar.
                    Vector3 rest = bottle.transform.position;
                    yield return _d.Grab(_d.Right, bottle.Item);
                    Assert.AreEqual(1, Failures(Field<string>(task, "glovesEventId")), "Tomar el frasco sin guantes es un error.");
                    if (forgot)
                    {
                        // Siguió sin los guantes repuestos: la mesa deja de esperar, el reloj sigue y los guantes quedan a la mano.
                        Assert.IsFalse(Field<SupplyTable>(task, "supply").IsWaiting, "Al seguir sin los guantes, la mesa deja de esperar.");
                        Assert.AreEqual((ClockStop)0, Field<TaskClock>(_runner, "_clock").Stops & ClockStop.Supply, "Mientras se trabaja, el reloj corre.");
                        Transform spot = Field<KitSupply[]>(task, "supplies").Single(s => s.element == KitElement.Gloves).workSpot;
                        yield return Until(() => Vector3.Distance(gloves.transform.position, spot.position) < 0.01f, "guantes junto al frasco");
                    }
                    yield return _d.Release(_d.Right);
                    yield return Until(() => !bottle.Item.IsHeld && Vector3.Distance(bottle.transform.position, rest) < 0.01f, "frasco de vuelta");
                }
                if (!gloves.IsWorn) yield return Wear(gloves);
                yield return RestHands(person);
            }
            Assert.IsTrue(gloves.IsWorn, "Los guantes quedan puestos.");

            if (Assisted) yield return Point(Field<AssistTarget>(task, "fillAssist"));
            else yield return Fill(task, bottle);
            yield return Until(() => task.Bottle == BottlePhase.Sealed, "frasco tapado bajo el agua");
            yield return TakeSupplies(task);

            var stand = Field<DropZone>(task, "stand");
            yield return Until(() => stand.IsOpen, "soporte disponible");
            // La medición se guía paso a paso con la pantalla y las luces que ya tiene la escena, y eso no cuenta como pista.
            yield return Until(() => task.Guide == ProbeGuide.PlaceBottle && Lit(task, "standGlow"), "la guía pide poner el frasco en el soporte");
            yield return Store(bottle.Item, stand);
            yield return Until(() => task.Guide == ProbeGuide.TakeProbe && Lit(task, "probeGlow") && !Lit(task, "standGlow"), "la guía pide tomar la sonda");
            if (Assisted) yield return Point(Field<AssistTarget>(task, "probeAssist"));
            else yield return Measure(task, bottle);
            yield return Until(() => task.Stage == WaterStage.Record, "lectura fija");
            Assert.AreEqual(ProbeGuide.Done, task.Guide);
            Assert.IsFalse(GuideLights.Any(light => Lit(task, light)), "Con la lectura fija, la guía apaga sus luces.");
            Assert.IsFalse(_runner.Events.First(e => e.Id == Field<string>(task, "probeEventId")).HintUsed, "La guía de la medición no cuenta como pista.");
            yield return TakeSupplies(task);

            var form = Field<RecordForm>(task, "form");
            yield return Until(() => form.isActiveAndEnabled, "planilla");
            var lid = Field<HingedLid>(task, "coolerLid");
            Assert.IsFalse(lid.IsOpen, "La nevera espera cerrada hasta que toca guardar el frasco.");
            ChoiceGroup[] fields = Field<ChoiceGroup[]>(form, "fields");
            var record = Field<SafeButton>(form, "recordButton");
            if (Corrected)
            {
                foreach (ChoiceGroup field in fields) yield return Choose(field, false);
                yield return Click(record);
                Assert.AreEqual(1, Failures(Field<string>(task, "recordEventId")), "Registrar datos equivocados es un error.");
                Assert.IsTrue(form.isActiveAndEnabled, "La primera planilla equivocada se puede corregir.");
            }
            foreach (ChoiceGroup field in fields) yield return Choose(field, true);
            yield return Click(record);
            yield return Until(() => task.Stage == WaterStage.Store, "muestra registrada");
            yield return TakeSupplies(task);

            var cooler = Field<DropZone>(task, "cooler");
            yield return Until(() => cooler.IsOpen, "nevera abierta");
            Assert.IsTrue(lid.IsOpen, "Para guardar el frasco la tapa se abre.");
            yield return Store(bottle.Item, cooler);
            Assert.IsFalse(lid.IsOpen, "Guardado el frasco, la tapa se cierra.");
        }

        /// <summary>Los guantes se toman con una mano y se acercan a la otra.</summary>
        private IEnumerator Wear(WearableItem wearable)
        {
            var item = wearable.GetComponent<ToolItem>();
            yield return _d.Grab(_d.Right, item);
            yield return _d.Reach(_d.Left, item.transform.position + Vector3.left * 0.05f);
            yield return Until(() => wearable.IsWorn, $"{item.name} puestos");
        }

        /// <summary>
        /// Destapa con la otra mano, mete el frasco boca abajo, gira la boca contra la corriente hasta llenarlo y lo tapa sin
        /// sacarlo. Con errores: primero entra boca arriba y, ya lleno, lo tapa fuera del agua.
        /// </summary>
        private IEnumerator Fill(WaterSampleTask task, SampleBottle bottle)
        {
            Vector3 surface = Field<Transform>(task, "waterSurface").position;
            Vector3 upstream = Field<Transform>(task, "upstream").forward;
            Vector3 above = surface + Vector3.up * AboveWater, under = surface + Vector3.down * UnderWater;
            Transform mouth = bottle.Mouth;
            if (!bottle.Item.IsHeld) yield return _d.Grab(_d.Right, bottle.Item);

            yield return _d.MoveHeld(_d.Right, mouth, above, Facing(mouth, Vector3.up));
            yield return TouchCap(bottle);
            Assert.AreEqual(BottlePhase.Open, task.Bottle, "La otra mano en la tapa destapa el frasco.");
            if (Corrected)
            {
                yield return _d.MoveHeld(_d.Right, mouth, under, Facing(mouth, Vector3.up));
                Assert.AreEqual(1, Failures(Field<string>(task, "fillEventId")), "Meter el frasco boca arriba es un error.");
                yield return _d.MoveHeld(_d.Right, mouth, above, Facing(mouth, Vector3.up));
            }
            yield return Submerge(task, mouth, above, under, upstream);
            if (Corrected)
            {
                yield return _d.MoveHeld(_d.Right, mouth, above, Facing(mouth, Vector3.up));
                yield return TouchCap(bottle);
                Assert.AreEqual(1, Failures(Field<string>(task, "bubblesEventId")), "Taparlo fuera del agua deja burbujas.");
                Assert.AreEqual(BottlePhase.Open, task.Bottle, "Con burbujas, el frasco se vacía y hay que llenarlo otra vez.");
                Assert.IsFalse(Field<GameObject>(bottle, "water").activeSelf, "Vacío, el frasco ya no muestra agua.");
                yield return Submerge(task, mouth, above, under, upstream);
            }
            Assert.IsTrue(Field<GameObject>(bottle, "water").activeSelf, "Lleno, el frasco muestra el agua.");
            yield return TouchCap(bottle);
            // Tapado, lo saca derecho del agua: así no pasa por debajo de la tabla camino al soporte.
            yield return _d.MoveHeld(_d.Right, mouth, above, Facing(mouth, Vector3.up));
        }

        private IEnumerator Submerge(WaterSampleTask task, Transform mouth, Vector3 above, Vector3 under, Vector3 upstream)
        {
            yield return _d.MoveHeld(_d.Right, mouth, above, Facing(mouth, Vector3.down));
            yield return _d.MoveHeld(_d.Right, mouth, under, Facing(mouth, Vector3.down));
            yield return _d.MoveHeld(_d.Right, mouth, under, Facing(mouth, upstream));
            yield return Until(() => task.Bottle == BottlePhase.Filled, "frasco lleno");
        }

        /// <summary>La mano libre toca la boca del frasco y se retira.</summary>
        private IEnumerator TouchCap(SampleBottle bottle)
        {
            Vector3 rest = _d.Left.transform.position;
            yield return _d.Reach(_d.Left, bottle.Mouth.position);
            yield return Physics(3);
            yield return _d.Reach(_d.Left, rest);
        }

        /// <summary>La sonda baja por el centro del frasco. Con errores, primero toca el fondo.</summary>
        private IEnumerator Measure(WaterSampleTask task, SampleBottle bottle)
        {
            const float tolerance = 0.004f;
            var probe = Field<ToolItem>(task, "probe");
            Transform bottom = bottle.InnerBottom;
            float depth = Field<AmbientalParameters>(task, "parameters").water.innerHeight;
            // Por el mango, como una persona: su caja de agarre es solo el mango.
            yield return _d.GrabAt(_d.Right, probe, probe.GetComponent<BoxCollider>().bounds.center + Vector3.up * 0.04f);
            yield return Until(() => task.Guide == ProbeGuide.InsertProbe && Lit(task, "bottleGlow") && !Lit(task, "probeGlow"), "la guía pide meter la sonda en el frasco");
            Quaternion down = Quaternion.FromToRotation(probe.transform.up, bottom.up) * probe.Tip.rotation;
            // Baja derecho desde encima de la boca: con 2 cm fuera del eje la punta ya roza la pared (radio interior de 2,8 cm).
            yield return _d.MoveHeld(_d.Right, probe.Tip, bottle.Mouth.position + bottom.up * 0.1f, down, tolerance);
            if (Corrected)
            {
                yield return _d.MoveHeld(_d.Right, probe.Tip, bottom.position + bottom.up * 0.002f, down, tolerance);
                yield return Until(() => Failures(Field<string>(task, "probeEventId")) == 1, "la sonda toca el fondo");
            }
            yield return _d.MoveHeld(_d.Right, probe.Tip, bottom.position + bottom.up * depth * 0.5f, down, tolerance);
            yield return Until(() => task.Probe == ProbePhase.Fixed, "lectura fija");
            yield return _d.Lift(_d.Right, probe);
            yield return _d.Release(_d.Right);
        }

        /// <summary>
        /// Si la tarea espera reposición: el aviso es uno solo para todo lo que falta y el reloj queda detenido hasta tomarlo.
        /// Cada cosa se toma de la mesa (o se escoge con el rayo) y queda en su sitio de trabajo.
        /// </summary>
        private IEnumerator TakeSupplies(WaterSampleTask task)
        {
            var supply = Field<SupplyTable>(task, "supply");
            if (!supply.IsWaiting) yield break;
            KitSupply[] offered = Field<KitSupply[]>(task, "_offered");
            KitInventory kit = Field<FieldKitRecord>(task, "record").Kit;
            Assert.AreEqual(SupplyNotice.For(kit.Lacking(offered.Select(o => o.element).ToArray())), Find<TaskHud>().LastNotice, "Un solo aviso con todo lo que falta.");
            Assert.AreNotEqual((ClockStop)0, Field<TaskClock>(_runner, "_clock").Stops & ClockStop.Supply, "Mientras se repone, el reloj se detiene.");
            foreach (KitSupply item in offered)
            {
                if (Assisted)
                {
                    yield return Point(PickOf(item.item.GetComponentInParent<AssistedCarry>(), item.item));
                    continue;
                }
                // Los guantes se ponen al tomarlos, antes de tocar el frasco.
                if (item.item.TryGetComponent(out WearableItem wearable))
                {
                    yield return Wear(wearable);
                    continue;
                }
                Autohand.Hand hand = _d.Right.IsHolding() ? _d.Left : _d.Right;
                yield return _d.Grab(hand, item.item);
                yield return _d.Release(hand);
            }
            yield return Until(() => !supply.IsWaiting, "todo repuesto");
            Assert.AreEqual((ClockStop)0, Field<TaskClock>(_runner, "_clock").Stops & ClockStop.Supply, "Tomado lo repuesto, el reloj sigue.");
            foreach (KitSupply item in offered.Where(o => o.workSpot != null))
                yield return Until(() => !item.item.IsHeld && Vector3.Distance(item.item.transform.position, item.workSpot.position) < 0.01f, $"{item.item.name} en su sitio");
        }

        private static Quaternion Facing(Transform point, Vector3 direction) => Quaternion.FromToRotation(point.up, direction) * point.rotation;

        private static IEnumerator Choose(ChoiceGroup group, bool correct)
        {
            var options = Field<ChoiceButton[]>(group, "options");
            int expected = Field<int>(group, "expected");
            int index = correct ? expected : (expected + 1) % options.Length;
            yield return Click(Field<SafeButton>(options[index], "button"));
        }

        // ---------- Tarea 3: muestra de suelo ----------

        private IEnumerator Soil(SoilSampleTask task)
        {
            var auger = Field<ToolItem>(task, "auger");
            GameObject soft = Field<GameObject>(task, "softSite"), rocky = Field<GameObject>(task, "rockySite"), tool = Field<GameObject>(task, "augerSite");
            void Sites(bool softOn, bool rockyOn, string when)
            {
                Assert.AreEqual(softOn, soft.activeInHierarchy, $"Suelo blando {when}.");
                Assert.AreEqual(rockyOn, rocky.activeInHierarchy, $"Suelo rocoso {when}.");
                Assert.AreEqual(softOn || rockyOn, tool.activeInHierarchy, $"Barreno {when}.");
            }
            Sites(false, false, "mientras se elige");
            if (Corrected)
            {
                // Elige el suelo rocoso: el barreno golpea la piedra y se vuelve a elegir.
                yield return Click(Field<SafeButton>(task, "rockyRing"));
                yield return Until(() => task.Stage == SoilStage.Rock && !Field<bool>(_runner, "_moving"), "en el suelo rocoso");
                Sites(false, true, "al llegar a la roca");
                yield return RestHands(Field<TaskSpots>(task, "rockySpots").player);
                yield return _d.Place(_d.Right, auger, Field<DropZone>(task, "rockPoint"));
                Assert.AreEqual(1, Failures(Field<string>(task, "siteEventId")), "Perforar en la roca es un error.");
                yield return Until(() => task.Stage == SoilStage.Terrain && !Field<bool>(_runner, "_moving"), "de vuelta al terreno");
                Sites(false, false, "al volver a elegir");
                yield return RestHands(task.PlayerSpot);
            }
            yield return Click(Field<SafeButton>(task, "softRing"));
            yield return Until(() => task.Stage == SoilStage.Clear && !Field<bool>(_runner, "_moving"), "en el suelo blando");
            Sites(true, false, "al llegar al suelo blando");
            Transform person = Field<TaskSpots>(task, "softSpots").player;
            yield return RestHands(person);
            Assert.IsTrue(Field<LeafPile[]>(task, "leaves").All(p => p.IsMarked), "Al llegar, las hojas que hay que quitar brillan.");

            var hole = Field<DropZone>(task, "hole");
            if (Corrected)
            {
                // Clava el barreno sobre la hojarasca: no entra y vuelve a su lugar.
                yield return _d.Place(_d.Right, auger, hole);
                Assert.AreEqual(1, Failures(Field<string>(task, "leavesEventId")), "Perforar sobre la hojarasca es un error.");
                Assert.AreEqual(SoilStage.Clear, task.Stage, "Con hojas encima no se perfora.");
                yield return Until(() => !auger.IsHeld && !hole.Contains(auger), "barreno de vuelta");
            }
            if (Assisted) yield return Point(Field<AssistTarget>(task, "sweepAssist"));
            else yield return Sweep(Field<LeafPile[]>(task, "leaves"), person);
            Assert.IsTrue(Field<LeafPile[]>(task, "leaves").All(p => p.IsSwept), "La hojarasca queda apartada.");
            Assert.IsFalse(Field<LeafPile[]>(task, "leaves").Any(p => p.IsMarked), "Apartadas, ya no brillan.");

            yield return Store(auger, hole);
            yield return Until(() => task.Stage == SoilStage.Drill, "barreno clavado");
            if (Assisted) yield return Point(Field<AssistTarget>(task, "drillAssist"));
            else yield return Drill(task, person);
            yield return Until(() => task.Stage == SoilStage.Extract, "barreno a 20 cm");
            Assert.AreEqual(Field<AmbientalParameters>(task, "parameters").soil.depth, task.Depth, 0.001f, "Llega justo a la marca.");

            if (Assisted) yield return Point(Field<AssistTarget>(task, "bagAssist"));
            else
            {
                yield return _d.GrabAt(_d.Right, auger, auger.transform.position);
                yield return Until(() => task.Stage == SoilStage.Bag, "barreno afuera");
                yield return _d.Hold(_d.Right, auger, Field<HoldTarget>(task, "bagFill"), 0f, () => task.Stage != SoilStage.Bag, 10f);
                yield return Until(() => task.Stage == SoilStage.Seal, "tierra en la bolsa");
                yield return _d.Lift(_d.Right, auger);
                yield return _d.Release(_d.Right);
                yield return Touch(_d.Left, Field<TouchTarget>(task, "seal"));
            }
            yield return Until(() => task.Stage == SoilStage.Label, "bolsa cerrada");
            yield return Click(Field<SafeButton>(task, "labelButton"));
        }

        /// <summary>La mano libre pasa por cada montón que quede, desde arriba.</summary>
        private IEnumerator Sweep(LeafPile[] piles, Transform person)
        {
            foreach (LeafPile pile in piles.Where(p => !p.IsSwept).ToArray())
                if (!pile.IsSwept) yield return Touch(_d.Left, pile.GetComponent<TouchTarget>());
            yield return RestHands(person);
        }

        private IEnumerator Touch(Autohand.Hand hand, TouchTarget target)
        {
            yield return _d.Reach(hand, target.transform.position + Vector3.up * 0.15f, 0.05f);
            yield return _d.Reach(hand, target.GetComponent<Collider>().bounds.center, 0.01f);
            yield return Physics(5);
            yield return _d.Reach(hand, target.transform.position + Vector3.up * 0.15f, 0.05f);
        }

        /// <summary>
        /// Cierra la mano en el mango, gira un cuarto de vuelta, suelta y vuelve; así hasta la marca. Sin errores, toma el
        /// travesaño por una punta y lo hace girar como una manivela. Con errores lo toma del centro y, en el primer agarre,
        /// corre la mano a un lado: el barreno se ladea, avisa una sola vez y, derecho otra vez, sigue.
        /// </summary>
        private IEnumerator Drill(SoilSampleTask task, Transform person)
        {
            var handle = Field<AugerHandle>(task, "handle");
            for (int grip = 0; task.Stage == SoilStage.Drill; grip++)
            {
                Assert.Less(grip, MostGrips, $"El barreno no llegó a la marca: va en {task.Depth:0.000} m.");
                Vector3 shaft = handle.transform.position;
                yield return Grip(_d.Right, Corrected ? shaft : shaft + person.right * CrankArm);
                Assert.IsTrue(handle.IsHeld, "La mano libre cerrada en el mango lo toma.");
                yield return Crank(_d.Right, Corrected ? _d.Right.palmTransform.position : shaft, QuarterTurn);
                if (_plan == Plan.Ideal && grip == 0) yield return LeanWhilePaused(task, person);
                if (Corrected && grip == 0)
                {
                    Vector3 side = person.right * SideLean;
                    float depth = task.Depth;
                    yield return _d.Reach(_d.Right, _d.Right.transform.position + side, 0.05f);
                    yield return Crank(_d.Right, _d.Right.palmTransform.position, QuarterTurn / 2f);
                    Assert.AreEqual(1, Failures(Field<string>(task, "uprightEventId")), "Ladear el barreno es un error.");
                    Assert.AreEqual(depth, task.Depth, 0.001f, "Ladeado no avanza.");
                    yield return _d.Reach(_d.Right, _d.Right.transform.position - side, 0.05f);
                }
                yield return _d.Release(_d.Right);
                if (task.Stage == SoilStage.Drill)
                    yield return Crank(_d.Right, Corrected ? _d.Right.palmTransform.position : shaft, -QuarterTurn * (Corrected && grip == 0 ? 1.5f : 1f));
            }
            Assert.AreEqual(Corrected ? 1 : 0, Failures(Field<string>(task, "uprightEventId")), "El aviso de inclinación sale una vez por ladeo.");
        }

        /// <summary>Con el menú abierto, la mano que sigue en el mango no perfora ni ladea el barreno.</summary>
        private IEnumerator LeanWhilePaused(SoilSampleTask task, Transform person)
        {
            using var menu = new VirtualTrigger(true);
            float depth = task.Depth;
            yield return menu.PressMenu();
            Assert.IsFalse(task.IsRunning, "El menú pausa la tarea.");
            Vector3 side = person.right * SideLean;
            yield return _d.Reach(_d.Right, _d.Right.transform.position + side, 0.05f);
            yield return Crank(_d.Right, _d.Right.palmTransform.position, QuarterTurn / 2f);
            Assert.AreEqual(0, Failures(Field<string>(task, "uprightEventId")), "En pausa no se cuenta la inclinación.");
            Assert.AreEqual(depth, task.Depth, 0.001f, "En pausa no se perfora.");
            yield return _d.Reach(_d.Right, _d.Right.transform.position - side, 0.05f);
            yield return menu.PressMenu();
            Assert.IsTrue(task.IsRunning, "Al cerrar el menú, la tarea sigue.");
        }

        /// <summary>Lleva la palma a un punto y cierra la mano, aunque no haya nada que tomar: como el mango del barreno.</summary>
        private static IEnumerator Grip(Autohand.Hand hand, Vector3 point)
        {
            Assert.IsFalse(hand.IsHolding(), "La mano ya sostiene algo; no puede cerrar en el mango.");
            for (int i = 0; i < 100 && Vector3.Distance(hand.palmTransform.position, point) > 0.03f; i++)
            {
                hand.follow.position = point + hand.transform.position - hand.palmTransform.position;
                yield return new WaitForFixedUpdate();
            }
            hand.Grab();
            yield return Physics(3);
        }

        /// <summary>Gira la mano alrededor de un eje vertical que pasa por <paramref name="pivot"/>, de a poco: la palma, si es el eje; la varilla, si va en una punta.</summary>
        private static IEnumerator Crank(Autohand.Hand hand, Vector3 pivot, float degrees, int steps = 30)
        {
            Vector3 fromPivot = hand.transform.position - pivot;
            Quaternion start = hand.follow.rotation;
            for (int i = 1; i <= steps; i++)
            {
                Quaternion turn = Quaternion.AngleAxis(degrees * i / steps, Vector3.up);
                hand.follow.SetPositionAndRotation(pivot + turn * fromPivot, turn * start);
                yield return new WaitForFixedUpdate();
            }
            yield return Physics(10);
        }

        // ---------- Tarea 4: medición de ruido ----------

        private IEnumerator Noise(NoiseMeasurementTask task)
        {
            var start = Field<SafeButton>(task, "startButton");
            var pause = Field<SafeButton>(task, "pauseButton");
            var save = Field<SafeButton>(task, "saveButton");
            var meter = Field<SoundMeter>(task, "meter");
            string[] interferences = Field<string[]>(task, "interferenceEventIds");
            TimedInterference[] sources = Field<TimedInterference[]>(task, "interferences");
            Assert.IsTrue(sources.All(s => !s.IsPlaying), "Antes de medir no suena ninguna interferencia.");

            if (Corrected)
            {
                // Guarda sin haber medido: no cuenta como error y el aviso dice qué falta.
                yield return Click(save);
                StringAssert.Contains("10 segundos", Find<TaskHud>().LastNotice);
                StringAssert.Contains("0 de 2", meter.SavedText, "Sin medir no se guarda nada.");
                Assert.AreEqual(0, _runner.Events.Where(e => e.Task == 4).Sum(e => e.Failures), "Guardar sin medir no es un error.");
                // Deja correr la primera interferencia sin pausar y, al ver que la captura la incluyó, repite en vez de guardar.
                yield return Click(start);
                string missed = null;
                yield return Until(() => (missed = task.ActiveInterference) != null, "primera interferencia");
                Assert.IsTrue(sources.Single(s => s.Id == missed).IsPlaying, $"{missed} debe verse y oírse.");
                yield return Until(() => task.Phase == NoisePhase.Measured, "captura con interferencia completa", 60f);
                Assert.AreEqual(1, Failures(interferences[0]), "No pausar ante la interferencia es un error.");
                yield return Click(start);
                yield return Until(() => task.Phase == NoisePhase.Measured, "captura repetida completa", 60f);
                Assert.IsNull(task.ActiveInterference, "La captura repetida sale limpia.");
                yield return Click(save);
            }
            else yield return Capture(task, start, pause, save, sources);
            StringAssert.Contains("1 de 2", meter.SavedText);
            yield return Capture(task, start, pause, save, sources);
            StringAssert.Contains("2 de 2", meter.SavedText);
        }

        /// <summary>▶, II al aparecer la interferencia, ▶ de nuevo (espera a que se despeje), 10 s y ✓.</summary>
        private static IEnumerator Capture(NoiseMeasurementTask task, SafeButton start, SafeButton pause, SafeButton save, TimedInterference[] sources)
        {
            yield return Click(start);
            string seen = null;
            yield return Until(() => (seen = task.ActiveInterference) != null, "interferencia", 60f);
            Assert.IsTrue(sources.Single(s => s.Id == seen).IsPlaying, $"{seen} debe verse y oírse.");
            yield return Click(pause);
            Assert.AreEqual(NoisePhase.Ready, task.Phase, "II detiene la captura.");
            yield return Click(start);
            Assert.IsTrue(task.IsStarting || task.Phase == NoisePhase.Measuring, "▶ queda en espera hasta que se despeje.");
            yield return Until(() => task.Phase == NoisePhase.Measured, "captura limpia completa", 60f);
            yield return Click(save);
        }

        // ---------- Tarea 5: residuos y cierre ----------

        private IEnumerator Closing(WasteClosingTask task)
        {
            WasteEntry[] residues = Field<WasteEntry[]>(task, "residues");
            ShelfEntry[] equipment = Field<ShelfEntry[]>(task, "equipment");
            ShelfEntry dirty = equipment.Single(e => e.dirt != null);
            ToolItem cloth = Field<ToolItem[]>(dirty.dirt, "tools").First(t => residues.All(r => r.item != t));
            var finish = Field<SafeButton>(task, "finishButton");

            if (!Corrected)
            {
                foreach (WasteEntry residue in residues) yield return Store(residue.item, residue.bin);
                yield return Clean(cloth, dirty.dirt);
                Assert.IsTrue(dirty.cleanBorder.activeInHierarchy, "Al quedar limpio, el borde se pone verde.");
                foreach (ShelfEntry entry in equipment) yield return Store(entry.item, entry.place);
                yield return Click(finish);
                yield break;
            }

            // La fruta va a la caneca equivocada: no hay aviso y ya no se puede sacar.
            WasteEntry fruit = residues[0];
            DropZone wrongBin = Field<DropZone[]>(task, "bins").First(b => b != fruit.bin);
            yield return Store(fruit.item, wrongBin);
            Assert.IsFalse(fruit.item.GetComponent<Autohand.Grabbable>().isGrabbable, "Lo que cae en una caneca no se vuelve a sacar.");
            // Guarda el equipo sucio y pulsa «Finalizar» con todo lo demás pendiente.
            yield return Store(dirty.item, dirty.place);
            yield return Click(finish);
            Assert.IsTrue(task.IsRunning, "El primer «Finalizar» con pendientes solo pide revisar.");
            yield return Clean(cloth, dirty.dirt);
            foreach (WasteEntry residue in residues.Skip(1)) yield return Store(residue.item, residue.bin);
            foreach (ShelfEntry entry in equipment.Where(e => e != dirty)) yield return Store(entry.item, entry.place);
            yield return Click(finish);
        }
    }
}
#endif
