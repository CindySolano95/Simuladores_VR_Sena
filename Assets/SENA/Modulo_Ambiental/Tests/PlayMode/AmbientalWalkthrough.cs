#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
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
        Idle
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

        private bool Corrected => _plan == Plan.Corrected;
        private bool Assisted => _plan == Plan.Assisted;

        private int Failures(string id) => _runner.Events.First(e => e.Id == id).Failures;

        public IEnumerator RunTask(TaskController task)
        {
            if (_plan == Plan.Idle) yield break;
            yield return RestHands(task);
            if (task is FieldKitTask kit) yield return Kit(kit);
            else if (task is NoiseMeasurementTask noise) yield return Noise(noise);
            else if (task is WasteClosingTask closing) yield return Closing(closing);
            else Assert.Fail($"No hay recorrido para {task.name}.");
            yield return _d.Release(_d.Right);
            yield return _d.Release(_d.Left);
        }

        // ---------- Acciones comunes ----------

        private IEnumerator RestHands(TaskController task)
        {
            Transform person = task.PlayerSpot;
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

        // ---------- Tarea 4: medición de ruido ----------

        private IEnumerator Noise(NoiseMeasurementTask task)
        {
            var start = Field<SafeButton>(task, "startButton");
            var pause = Field<SafeButton>(task, "pauseButton");
            var save = Field<SafeButton>(task, "saveButton");
            var meter = Field<SoundMeter>(task, "meter");
            string[] interferences = Field<string[]>(task, "interferenceEventIds");
            NoiseInterference[] sources = Field<NoiseInterference[]>(task, "interferences");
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
        private static IEnumerator Capture(NoiseMeasurementTask task, SafeButton start, SafeButton pause, SafeButton save, NoiseInterference[] sources)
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
