#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using Autohand;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;
using static Sena.Modulo.Diesel.PlayTests.DieselDriver;

namespace Sena.Modulo.Diesel.PlayTests
{
    internal enum Plan
    {
        /// <summary>Todo bien a la primera.</summary>
        Ideal,
        /// <summary>Errores conocidos que la persona corrige.</summary>
        Corrected,
        /// <summary>Solo pulsa «Comenzar» y deja que el tiempo se agote.</summary>
        Idle
    }

    /// <summary>Recorre las tareas de M04 como lo haría una persona.</summary>
    internal sealed partial class DieselWalkthrough
    {
        private const int FirstGlovedTask = 2;

        private readonly DieselDriver _d;
        private readonly ModuleRunner _runner;
        private readonly Plan _plan;

        public DieselWalkthrough(DieselDriver driver, ModuleRunner runner, Plan plan)
        {
            _d = driver;
            _runner = runner;
            _plan = plan;
        }

        private bool Corrected => _plan == Plan.Corrected;

        private bool Resolved(string id) => _runner.Events.First(e => e.Id == id).Resolved;

        private int Failures(string id) => _runner.Events.First(e => e.Id == id).Failures;

        private IEnumerator Failed(string id) => Until(() => Failures(id) == 1, $"falla de {id}");

        public IEnumerator RunTask(int index)
        {
            if (_plan == Plan.Idle) yield break;
            Func<IEnumerator>[] tasks = { Preparation, Inspection, ValveCover, Emissions, Closing };
            yield return RestHands();
            // Los guantes se ponen en la estación 2 y siguen puestos hasta terminar el servicio.
            if (index >= FirstGlovedTask) AssertGloved();
            yield return tasks[index]();
            yield return _d.Release(_d.Right);
            yield return _d.Release(_d.Left);
        }

        // ---------- Acciones comunes ----------

        /// <summary>Deja las dos manos junto al cuerpo, como llega una persona a cada estación.</summary>
        private IEnumerator RestHands()
        {
            Transform person = Field<Transform>(Field<TaskController[]>(_runner, "tasks")[_runner.TaskIndex], "playerSpot");
            yield return _d.Reach(_d.Left, person.TransformPoint(new Vector3(-0.25f, 1f, 0.1f)));
            yield return _d.Reach(_d.Right, person.TransformPoint(new Vector3(0.25f, 1f, 0.1f)));
        }

        private IEnumerator Store(ToolItem item, DropZone zone)
        {
            yield return _d.Place(_d.Right, item, zone);
            yield return Until(() => zone.Contains(item), $"{item.name} en {zone.name}");
        }

        private IEnumerator Wear(WearableItem wearable)
        {
            var item = wearable.GetComponent<ToolItem>();
            yield return _d.Grab(_d.Right, item);
            if (wearable.Place == WearPlace.Face)
            {
                // Las gafas se llevan a la cara.
                Transform head = UnityEngine.Object.FindAnyObjectByType<AutoHandRig>().Head;
                yield return _d.MoveHeld(_d.Right, item.transform, head.position + head.forward * 0.1f);
            }
            else yield return _d.Reach(_d.Left, item.transform.position + Vector3.left * 0.05f);
            yield return Until(() => wearable.IsWorn, $"{item.name} puesto");
            if (item.name.StartsWith("Guantes")) AssertGloved();
            yield return RestHands();
        }

        private void AssertGloved()
        {
            foreach (Hand hand in new[] { _d.Left, _d.Right })
                Assert.AreEqual("Guante", hand.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial.name, "Con los guantes puestos, la mano se ve enguantada.");
        }

        private IEnumerator TakeOff(HandAccessory accessory, Hand remover, DropZone tray)
        {
            yield return _d.Grip(remover, accessory.GetComponent<GripPoint>());
            Assert.IsTrue(accessory.Item.IsHeld, $"{accessory.name} no pasó a la otra mano.");
            yield return _d.Place(remover, accessory.Item, tray);
            yield return Until(() => tray.Contains(accessory.Item), $"{accessory.Item.name} en la bandeja");
        }

        private static IEnumerator Choose(ChoiceGroup group, bool correct)
        {
            var options = Field<ChoiceButton[]>(group, "options");
            int expected = Field<int>(group, "expected");
            int index = correct ? expected : (expected + 1) % options.Length;
            yield return Click(Field<SafeButton>(options[index], "button"));
        }

        // ---------- Tarea 1: alistamiento ----------

        private IEnumerator Preparation()
        {
            var task = Find<WorkshopPreparationTask>();
            var cart = Field<DropZone>(task, "cart");
            var tray = Field<DropZone>(task, "personalTray");
            var close = Field<SafeButton>(task, "closeButton");
            ToolItem[] tools = Field<KitEntry[]>(task, "entries").Where(e => e.required).Select(e => e.item).ToArray();
            ToolItem[] gear = Field<KitEntry[]>(task, "packedProtection").Select(e => e.item).ToArray();
            HandAccessory[] accessories = Field<HandAccessory[]>(task, "accessories");

            // Error de secuencia: carga una herramienta antes de protegerse.
            if (Corrected) yield return Store(tools[0], cart);
            yield return TakeOff(accessories[0], _d.Right, tray);
            yield return TakeOff(accessories[1], _d.Left, tray);
            foreach (ProtectionEntry entry in Field<ProtectionEntry[]>(task, "protection")) yield return Wear(entry.wearable);
            yield return Store(Field<ToolItem>(task, "cleaner"), Field<DropZone>(task, "flammablesShelf"));
            yield return Store(gear[0], cart);
            if (!Corrected) yield return Store(gear[1], cart);
            for (int i = Corrected ? 1 : 0; i < tools.Length - 1; i++) yield return Store(tools[i], cart);
            if (Corrected)
            {
                // Cierra con pendientes: el primer cierre avisa; luego los completa y cierra de nuevo.
                yield return Click(close);
                string notice = Find<TaskHud>().LastNotice;
                StringAssert.Contains("guantes", notice, "El aviso debe nombrar la protección que falta.");
                StringAssert.DoesNotContain("gafas", notice, "Las gafas ya están en el carro.");
                StringAssert.DoesNotContain(tools[tools.Length - 1].DisplayName.ToLowerInvariant(), notice, "El aviso no revela qué herramienta falta.");
                yield return Store(gear[1], cart);
            }
            yield return Store(tools[tools.Length - 1], cart);
            yield return Click(close);
        }

        // ---------- Tarea 2: inspección técnica ----------

        private IEnumerator Inspection()
        {
            var task = Find<TechnicalInspectionTask>();
            var zones = Field<WorkZone[]>(task, "zones");
            var cap = Field<ToolItem>(task, "cap");
            var gauge = Field<ToolItem>(task, "gauge");
            var connector = Field<ToolItem>(task, "connector");
            var port = Field<DropZone>(task, "scannerPort");
            var form = Field<RecordForm>(task, "form");

            InspectionPoint[] points = Field<InspectionPoint[]>(task, "points");
            foreach (InspectionPoint point in points) yield return Click(Field<SafeButton>(point, "button"));
            yield return Until(() => zones[0].gameObject.activeInHierarchy, "zonas de trabajo visibles");
            Assert.IsTrue(points.All(p => !p.gameObject.activeInHierarchy), "Las marcas «Revisado» no deben tapar las zonas.");
            if (Corrected)
            {
                yield return Approach(zones.First(z => !z.IsSafe));
                yield return Failed("MOT.T2.E02");
            }
            yield return Approach(zones.First(z => z.IsSafe));
            yield return Until(() => Resolved("MOT.T2.E02"), "zona segura");

            if (Corrected)
            {
                yield return _d.Grab(_d.Right, cap, returned: true);
                yield return Failed("MOT.T2.E03");
                yield return Until(() => !cap.IsHeld, "tapón de vuelta");
            }
            foreach (WearableItem item in Field<WearableItem[]>(task, "protection")) yield return Wear(item);

            yield return _d.Grab(_d.Right, cap);
            yield return _d.MoveHeld(_d.Right, cap.transform, Field<Transform>(task, "capRest").position);
            yield return _d.Release(_d.Right);
            yield return Store(gauge, Field<DropZone>(task, "coupling"));
            if (Corrected)
            {
                // Conecta con la rosca suelta: hay fuga y el conector vuelve a su lugar.
                yield return _d.Place(_d.Right, connector, port);
                yield return Failed("MOT.T2.E05");
                yield return Until(() => !port.Contains(connector) && !connector.IsHeld, "conector de vuelta");
            }
            yield return Tighten(Field<TwistRing>(task, "thread"));
            yield return Store(connector, port);
            yield return Until(() => form.isActiveAndEnabled, "planilla");

            ChoiceGroup[] fields = Field<ChoiceGroup[]>(form, "fields");
            var record = Field<SafeButton>(form, "recordButton");
            if (Corrected)
            {
                foreach (ChoiceGroup field in fields) yield return Choose(field, false);
                yield return Click(record);
                yield return Failed("MOT.T2.E07");
            }
            foreach (ChoiceGroup field in fields) yield return Choose(field, true);
            yield return Click(record);
            yield return Until(() => Resolved("MOT.T2.E07"), "medición registrada");
            AssertShowsWhereToStore(gauge, Field<Highlighter>(task, "shelfHighlight"), zones);

            if (Corrected)
            {
                yield return Click(Field<SafeButton>(task, "finishButton"));
                yield return Failed("MOT.T2.E08");
            }
            yield return _d.Place(_d.Right, gauge, Field<DropZone>(task, "shelf"));
        }

        /// <summary>Al terminar de medir, brillan solo el objeto y su destino, y un aviso nombra los dos.</summary>
        private static void AssertShowsWhereToStore(ToolItem gauge, Highlighter shelf, WorkZone[] zones)
        {
            Assert.IsTrue(IsGlowing(gauge.GetComponent<Highlighter>()), "El manómetro debe brillar: es lo que falta guardar.");
            Assert.IsTrue(IsGlowing(shelf), "El estante debe brillar: ahí se guarda el manómetro.");
            Assert.IsFalse(IsGlowing(Field<Highlighter>(zones.First(z => z.IsSafe), "highlight")), "El riel ya no se usa: no debe brillar.");
            string notice = Find<TaskHud>().LastNotice;
            StringAssert.Contains("manómetro", notice);
            StringAssert.Contains("estante de limpieza", notice);
        }

        private static bool IsGlowing(Highlighter highlight)
        {
            GameObject[] copies = Field<GameObject[]>(highlight, "_copies");
            return copies != null && copies.Any(c => c.activeSelf);
        }

        /// <summary>Acerca la mano de frente, para no cruzar las otras zonas, y la retira.</summary>
        private IEnumerator Approach(WorkZone zone)
        {
            // Las zonas recién aparecidas no cuentan el contacto del primer medio segundo.
            yield return new WaitForSeconds(0.6f);
            // Se toca la marca que se ve.
            Vector3 target = zone.transform.TransformPoint(zone.GetComponent<SphereCollider>().center);
            Vector3 front = target + Vector3.back * 0.35f;
            yield return _d.Reach(_d.Right, front);
            yield return _d.Reach(_d.Right, target);
            yield return Physics(20);
            AssertFree(_d.Right, zone.name);
            yield return _d.Reach(_d.Right, front);
        }

        /// <summary>La mano llega a donde está el control y gira con él: ningún colisionador la frena.</summary>
        private static void AssertFree(Hand hand, string place)
        {
            Assert.Less(Vector3.Distance(hand.transform.position, hand.follow.position), FreeHandGap, $"Algo frena la mano en {place}.");
            Assert.Less(Quaternion.Angle(hand.transform.rotation, hand.follow.rotation), FreeHandAngle, $"Algo impide girar la mano en {place}.");
        }

        /// <summary>Gira la rosca en dos tandas, soltando y volviendo a tomar, como con una muñeca real.</summary>
        private IEnumerator Tighten(TwistRing ring)
        {
            var grip = ring.GetComponent<GripPoint>();
            Quaternion rest = _d.Right.follow.rotation;
            for (int i = 0; i < 6 && !ring.IsComplete; i++)
            {
                yield return _d.Grip(_d.Right, grip);
                yield return _d.Twist(_d.Right, ring.transform.up, 45f);
                AssertFree(_d.Right, "la perilla");
                yield return _d.Release(_d.Right);
                _d.Right.follow.rotation = rest;
                yield return Physics(20);
            }
            Assert.IsTrue(ring.IsComplete, "La rosca no quedó ajustada.");
        }
    }
}
#endif
