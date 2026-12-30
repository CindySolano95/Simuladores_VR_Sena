#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;
using static Sena.Tests.PlayMode.HandDriver;
using Object = UnityEngine.Object;

namespace Sena.Modulo.Agro.PlayTests
{
    internal enum Plan
    {
        /// <summary>Todo bien, sin agarrar nada: con el rayo y el gatillo del modo de asistencia.</summary>
        Assisted,
        /// <summary>Solo pulsa «Comenzar» y deja que el tiempo se agote.</summary>
        Idle
    }

    /// <summary>
    /// Recorre las tareas de M02 como lo haría una persona con la asistencia. El rayo se reemplaza por lo mismo que hace el
    /// puntero: sostener el gatillo sobre un destino que esté disponible. Lo que a mano se sostiene (el gatillo de la lanza,
    /// el bulto sobre el balde) se sostiene cuadro a cuadro y se suelta dejando de sostenerlo.
    /// </summary>
    internal sealed class AgroWalkthrough
    {
        // Lo que tarda en aparecer un destino: los traslados entre paradas toman unos segundos.
        private const float ArrivalSeconds = 30f;

        private readonly Plan _plan;

        public AgroWalkthrough(Plan plan) => _plan = plan;

        public IEnumerator RunTask(TaskController task)
        {
            if (_plan == Plan.Idle) yield break;
            if (task is AgroKitTask kit) yield return Kit(kit);
            else if (task is PlantingTask planting) yield return Planting(planting);
            else if (task is CalfTask calf) yield return Calf(calf);
            else if (task is PumpSprayTask pump) yield return Pump(pump);
            else if (task is MilkDispatchTask dispatch) yield return Dispatch(dispatch);
            else Assert.Fail($"No hay recorrido para {task.name}.");
        }

        // ---------- Acciones comunes ----------

        /// <summary>
        /// Lo que hace el puntero: solo responde un destino disponible, avanza mientras se sostiene el gatillo y, completado
        /// el gesto, no sigue aunque la persona no suelte. Espera a que el destino aparezca, como la persona que llega.
        /// </summary>
        private static IEnumerator Point(AssistTarget target)
        {
            Assert.IsNotNull(target, "Falta el destino del rayo.");
            yield return Until(() => target.IsAvailable, $"{target.name} responde al rayo", ArrivalSeconds);
            float end = Time.time + target.Seconds * 3f;
            while (target.IsAvailable && Time.time < end)
            {
                if (target.Hold(Time.deltaTime)) break;
                yield return null;
            }
            // El puntero no vuelve a empezar hasta que se suelte el gatillo.
            yield return null;
        }

        /// <summary>Sostiene el gatillo sobre el destino mientras haga falta; al dejar de sostenerlo, se suelta.</summary>
        private static IEnumerator Hold(AssistTarget target, Func<bool> keep, string what, float seconds = 60f)
        {
            yield return Until(() => target.IsAvailable, $"{target.name} responde al rayo", ArrivalSeconds);
            float end = Time.realtimeSinceStartup + seconds;
            while (keep())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"Tiempo agotado sosteniendo: {what}");
                Assert.IsTrue(target.IsAvailable, $"{target.name} dejó de responder mientras se sostenía ({what}).");
                target.Hold(Time.deltaTime);
                yield return null;
            }
            // Un cuadro sin sostener es soltar.
            yield return null;
            yield return null;
        }

        private static AssistedCarry CarryOf(ToolItem item) =>
            Object.FindObjectsByType<AssistedCarry>(FindObjectsInactive.Include)
                .Single(c => Field<AssistedPick[]>(c, "items").Any(p => p.item == item));

        private static AssistTarget PickOf(ToolItem item) =>
            Field<AssistedPick[]>(CarryOf(item), "items").Single(p => p.item == item).target;

        private static IEnumerator Choose(ToolItem item)
        {
            AssistedCarry carry = CarryOf(item);
            if (carry.Chosen == item) yield break;
            yield return Point(PickOf(item));
            Assert.AreEqual(item, carry.Chosen, $"{item.name} no quedó escogido.");
        }

        private static IEnumerator Store(ToolItem item, DropZone zone)
        {
            yield return Choose(item);
            AssistedCarry carry = CarryOf(item);
            yield return Point(Field<AssistedDrop[]>(carry, "zones").Single(d => d.zone == zone).target);
            yield return Until(() => zone.Contains(item), $"{item.name} en {zone.name}");
        }

        private static IEnumerator Clean(ToolItem tool, RubSurface surface)
        {
            AssistTarget rub = surface.GetComponent<AssistTarget>();
            // Sin nada escogido, la suciedad no responde al rayo. Con la herramienta ya en la mano, sigue con la siguiente.
            if (CarryOf(tool).Chosen == null) Assert.IsFalse(rub.IsAvailable, $"{surface.name} responde sin herramienta.");
            yield return Choose(tool);
            yield return Point(rub);
            yield return Until(() => surface.IsClean, $"{surface.name} limpia");
        }

        private static IEnumerator Fill(RecordForm form)
        {
            foreach (ChoiceGroup field in Field<ChoiceGroup[]>(form, "fields"))
            {
                var options = Field<ChoiceButton[]>(field, "options");
                yield return Click(Field<SafeButton>(options[Field<int>(field, "expected")], "button"));
            }
            yield return Click(Field<SafeButton>(form, "recordButton"));
        }

        /// <summary>Guarda lo que queda: primero limpia lo sucio, luego cada cosa en su lugar.</summary>
        private static IEnumerator Shelve(ShelfEntry[] equipment)
        {
            foreach (ShelfEntry dirty in equipment.Where(e => e.dirt != null))
                yield return Clean(Field<ToolItem[]>(dirty.dirt, "tools").First(), dirty.dirt);
            foreach (ShelfEntry entry in equipment) yield return Store(entry.item, entry.place);
        }

        // ---------- Tarea 1: la maleta ----------

        private static IEnumerator Kit(AgroKitTask task)
        {
            KitEntry[] entries = Field<KitEntry[]>(task, "entries");
            ToolItem[] protection = Field<ToolItem[]>(task, "protection");
            var suitcase = Field<DropZone>(task, "suitcase");
            // La protección va primero.
            foreach (KitEntry entry in entries.Where(e => e.required).OrderBy(e => protection.Contains(e.item) ? 0 : 1))
                yield return Store(entry.item, suitcase);
            yield return Click(Field<SafeButton>(task, "closeButton"));
        }

        // ---------- Tarea 2: siembra ----------

        private static IEnumerator Planting(PlantingTask task)
        {
            yield return Point(Field<AssistTarget>(task, "glovesAssist"));
            yield return Click(Field<SafeButton>(task, "looseRing"));
            yield return Point(Field<AssistTarget>(task, "tapeAssist"));
            yield return Store(Field<ToolItem>(task, "stake"), Field<DropZone>(task, "stakeZone"));
            yield return Store(Field<ToolItem>(task, "auger"), Field<DropZone>(task, "hole"));
            yield return Point(Field<AssistTarget>(task, "drillAssist"));
            yield return Point(Field<AssistTarget>(task, "unbagAssist"));
            yield return Store(Field<ToolItem>(task, "seedling"), Field<DropZone>(task, "seedlingZone"));
            yield return Point(Field<AssistTarget>(task, "coverAssist"));
            yield return Until(() => task.Stage == PlantingStage.Record, "planilla de la siembra");
            yield return Fill(Field<RecordForm>(task, "form"));
            yield return Until(() => task.Stage == PlantingStage.Store, "en la bodega");
            yield return Shelve(Field<ShelfEntry[]>(task, "equipment"));
        }

        // ---------- Tarea 3: terneros ----------

        private static IEnumerator Calf(CalfTask task)
        {
            yield return Click(Field<SafeButton>(task, "weakRing"));
            yield return Until(() => task.Stage == CalfStage.Approach, "acercamiento");
            yield return Click(Field<SafeButton>(task, "sideRing"));
            yield return Until(() => task.Stage == CalfStage.Hazard, "revisión del corral");
            yield return Click(Field<SafeButton[]>(task, "hazardPlaces")[Field<int>(task, "_hazard")]);
            yield return Until(() => task.Stage == CalfStage.Temperature, "junto al ternero");
            yield return Point(Field<AssistTarget>(task, "glovesAssist"));
            yield return Point(Field<AssistTarget>(task, "probeAssist"));
            yield return Until(() => task.Stage == CalfStage.Record, "planilla del ternero");
            yield return Fill(Field<RecordForm>(task, "form"));
            yield return Until(() => task.Stage == CalfStage.Feed, "en el comedero");

            yield return Clean(Field<ToolItem>(task, "shovel"), Field<RubSurface>(task, "oldFood"));
            var bucket = Field<ToolItem>(task, "bucket");
            yield return Store(bucket, Field<DropZone>(task, "plate"));
            yield return Click(Field<SafeButton>(task, "tareButton"));

            // El bulto sobre el balde hasta la ración; luego el balde sobre el comedero hasta servir.
            var sack = Field<PourSpout>(task, "sackSpout");
            var job = Field<CalfJob>(task, "_job");
            double ration = Field<AgroParameters>(task, "parameters").calves.ration;
            yield return Choose(sack.Item);
            yield return Hold(PourOf(sack), () => job.Scale.Contents < ration, "bulto sobre el balde");
            yield return Choose(bucket);
            yield return Hold(PourOf(Field<PourSpout>(task, "bucketSpout")), () => task.Stage == CalfStage.Feed, "balde sobre el comedero");

            yield return Until(() => task.Stage == CalfStage.Store, "guardar el termómetro");
            var dirt = Field<RubSurface>(task, "thermometerDirt");
            yield return Clean(Field<ToolItem[]>(dirt, "tools").First(), dirt);
            yield return Store(Field<ToolItem>(task, "thermometer"), Field<DropZone>(task, "kitPlace"));
        }

        /// <summary>El destino del rayo que vierte lo de este pico.</summary>
        private static AssistTarget PourOf(PourSpout spout) =>
            Field<AssistedHold>(Object.FindObjectsByType<AssistedPour>(FindObjectsInactive.Include)
                .Single(p => Field<PourSpout>(p, "spout") == spout), "hold").Target;

        // ---------- Tarea 4: bomba de espalda ----------

        private static IEnumerator Pump(PumpSprayTask task)
        {
            var job = Field<SprayJob>(task, "_job");
            AssistTarget TouchOf(string field) => Field<TouchTarget>(task, field).GetComponent<AssistTarget>();
            string Place() => Field<object>(task, "_place").ToString();

            yield return Point(TouchOf("lid"));
            yield return Point(TouchOf("leaks"));
            yield return Pressurize(job, TouchOf("lever"));
            yield return Until(() => Place() == "Furrow", "en el surco", ArrivalSeconds);

            // La prueba fuera del surco, y después las aplicaciones: ante cada evento adverso se suelta el gatillo.
            yield return Hold(Field<AssistedHold>(task, "testHold").Target, () => !job.Tested, "prueba fuera del surco");
            AssistTarget furrow = Field<AssistedHold>(task, "furrowHold").Target;
            int applied = job.Applied;
            float end = Time.realtimeSinceStartup + 300f;
            while (task.IsRunning)
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail("Tiempo agotado aplicando sobre el surco.");
                if (Place() == "Service")
                {
                    // La boquilla se tapó: en la mesa se abre el alivio, se limpia con el cepillo y se vuelve a dar presión.
                    if (job.IsPressurized) yield return Point(TouchOf("reliefValve"));
                    var dirt = Field<RubSurface>(task, "nozzleDirt");
                    yield return Clean(Field<ToolItem[]>(dirt, "tools").First(), dirt);
                    yield return Pressurize(job, TouchOf("lever"));
                    yield return Until(() => Place() == "Furrow", "de vuelta en el surco", ArrivalSeconds);
                    continue;
                }
                // Terminada una aplicación se suelta el gatillo y se vuelve a apretar para la siguiente, como a mano.
                if (job.Applied != applied)
                {
                    applied = job.Applied;
                    yield return null;
                    yield return null;
                    continue;
                }
                if (job.ActiveInterference != null || !furrow.IsAvailable)
                {
                    yield return null;
                    continue;
                }
                furrow.Hold(Time.deltaTime);
                yield return null;
            }
        }

        private static IEnumerator Pressurize(SprayJob job, AssistTarget lever)
        {
            for (int strokes = 0; !job.IsPressurized; strokes++)
            {
                Assert.Less(strokes, 30, "La palanca no da presión.");
                yield return Point(lever);
            }
        }

        // ---------- Tarea 5: despacho de leche y cierre ----------

        private static IEnumerator Dispatch(MilkDispatchTask task)
        {
            var scale = Field<DropZone>(task, "scale");
            var exit = Field<DropZone>(task, "exit");
            var register = Field<SafeButton>(task, "registerButton");
            foreach (MilkCan can in Field<MilkCan[]>(task, "cans"))
            {
                yield return Store(can.item, scale);
                yield return Click(register);
                yield return Store(can.item, exit);
            }

            WasteEntry[] residues = Field<WasteEntry[]>(task, "residues");
            foreach (WasteEntry residue in residues) yield return Store(residue.item, residue.bin);
            yield return Shelve(Field<ShelfEntry[]>(task, "equipment"));
            yield return Click(Field<SafeButton>(task, "finishButton"));
        }
    }
}
#endif
