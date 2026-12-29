using Sena.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using Sena.Core;
using Sena.Interaction;
using UnityEngine;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using Object = UnityEngine.Object;

namespace Sena.Modulo.Ambiental.Editor
{
    /// <summary>
    /// Tarea 1: los diez elementos en la mesa del laboratorio, en el orden en que el diseñador los dejó, y la maleta a la derecha.
    /// La maleta acepta los diez: si alguno no cupiera, revelaría la respuesta. Cada uno tiene su lugar en la espuma o en la
    /// tapa; la nevera, que no cabe, va sobre la mesa al lado de la maleta y dejarla ahí también cuenta como guardada.
    /// </summary>
    public static partial class AmbientalSceneBuilder
    {
        // El tablero de la mesa de trabajo del diseñador está a 0,90 m.
        private const float KitTable = 0.9f;
        // La maleta del diseñador está en otra mesa, a 1,8 m: la copia va al borde derecho de la mesa de trabajo.
        private static readonly Vector3 SuitcasePlace = new Vector3(0.7f, KitTable, 0.55f);
        private const float SuitcaseSize = 0.5f;
        private static readonly Vector3 CoolerNudge = new Vector3(-0.04f, 0f, 0f);
        // La cara interior de la tapa abierta se inclina 8,5° hacia atrás: lo que va en ella se acerca en esa dirección.
        private static readonly Vector3 IntoLid = new Vector3(0f, -0.15f, 1f).normalized;
        private static readonly Quaternion OnLid = Quaternion.Euler(-81.47f, 0f, 0f);
        private static readonly Quaternion OnLidSideways = OnLid * Quaternion.Euler(0f, 90f, 0f);
        // Parado, con la pantalla hacia la persona.
        private static readonly Quaternion Standing = Quaternion.Euler(-90f, 0f, 0f);
        // Paso y precisión con que se acerca cada elemento hasta tocar donde se apoya.
        private const float SettleStep = 0.002f, SettleReach = 0.6f;

        /// <summary>Un lugar de la maleta: dónde empieza el elemento, cómo va girado y hacia dónde se acerca hasta apoyarse.</summary>
        private readonly struct Berth
        {
            public readonly ToolItem Item;
            public readonly Vector3 Start;
            public readonly Quaternion Turn;
            public readonly Vector3 Toward;

            public Berth(ToolItem item, Vector3 start, Quaternion turn, Vector3 toward)
            {
                Item = item;
                Start = start;
                Turn = turn;
                Toward = toward;
            }
        }

        private static FieldKitTask BuildKit(StationStop stop, FieldKitRecord record)
        {
            FieldKitTask task = Setup<FieldKitTask>(stop, 1, out Transform content);
            Vector3 KitSpot(int element) => Spot(stop, $"Elemento {element}", KitTable);

            // Fila de adelante y fila de atrás, en el orden de la mesa del diseñador, salvo la nevera: es alta y va en la esquina
            // de atrás, donde no tapa ninguna ficha ni rótulo.
            ToolItem forms = Element(task, content, "Planillas", KitSpot(1), null, 0f, "Planilla_Tabla", "Planilla_Hojas", "Planilla_Clip");
            ToolItem buffer = Element(task, content, "Solución buffer", KitSpot(2), "Vencida", 0f, "Kit_07_Buffer_Vencida");
            ToolItem mask = Element(task, content, "Tapabocas", KitSpot(3), null, 0f, "Kit_10_Tapabocas");
            ToolItem charged = Element(task, content, "Multiparámetro", KitSpot(4), "Batería: 100 %", 0f, "Kit_09_Multiparametro_Cargado");
            // La nevera abrible es más ancha que la de la escena: va un poco más a la orilla, para no tapar el rótulo del esfero.
            ToolItem cooler = Element(task, content, "Nevera de icopor", KitSpot(6) + CoolerNudge, null, 0f, "Kit_08_Nevera_Icopor");
            ToolItem drained = Element(task, content, "Multiparámetro", KitSpot(10), "Batería: 8 %", 0f, "Kit_01_Multiparametro_Descargado");
            ToolItem pen = Element(task, content, "Esfero", KitSpot(7), null, 0f, "Esfero_Cuerpo");
            ToolItem bottle = Element(task, content, "Frasco ámbar", KitSpot(8), null, 0f, "Kit_03_Frasco_Ambar");
            ToolItem nitrile = Element(task, content, "Guantes de nitrilo", KitSpot(9), null, 0f, "Kit_04_Guantes_Nitrilo");
            ToolItem latex = Element(task, content, "Guantes de látex", KitSpot(5), null, 0f, "Kit_05_Guantes_Latex");

            Transform suitcase = Copy(content, "Maleta", SuitcasePlace, true, SuitcaseSize, Designer("Maleta_Kit"));
            DropZone zone = Zone(content, "Zona maleta", SuitcasePlace + Vector3.up * SuitcaseSize / 2f, Vector3.one * SuitcaseSize,
                new ToolItem[0], new Transform[0]);
            Droppable(task, zone, Glow(suitcase.gameObject));
            // El barreno y las bolsas ya vienen en la maleta, acostadas sobre los compartimentos del centro: la tarea 3 nunca
            // queda sin su equipo.
            Transform bags = Copy(suitcase, "Bolsas de muestra", new Vector3(0.02f, 0.2f, -0.095f), true, 0f,
                Designer("Bolsa_Muestra_0", "Bolsa_Muestra_1", "Bolsa_Muestra_2"));
            bags.localRotation = Quaternion.Euler(0f, 90f, 0f);
            // Las celdas de la espuma, vistas desde la persona: el frasco y la solución a la izquierda, los multiparámetros
            // parados en las ranuras, los guantes sobre las bolsas y lo plano en la tapa.
            Vector3 Above(float x, float z) => new Vector3(x, KitTable + 0.4f, z);
            Vector3 BeforeLid(float x, float y, float z) => new Vector3(x, y, z) - IntoLid * 0.03f;
            Pack(content, suitcase, bags, zone, cooler,
                new Berth(bottle, Above(0.54f, 0.42f), Quaternion.identity, Vector3.down),
                new Berth(buffer, Above(0.54f, 0.56f), Quaternion.identity, Vector3.down),
                new Berth(charged, Above(0.69f, 0.6f), Standing, Vector3.down),
                new Berth(drained, Above(0.87f, 0.47f), Quaternion.Euler(-90f, 90f, 0f), Vector3.down),
                new Berth(nitrile, Above(0.715f, 0.45f), Quaternion.identity, Vector3.down),
                new Berth(latex, Above(0.735f, 0.47f) + Vector3.up * 0.05f, Quaternion.identity, Vector3.down),
                new Berth(forms, BeforeLid(0.64f, 1.19f, 0.721f), OnLid, IntoLid),
                new Berth(mask, BeforeLid(0.822f, 1.135f, 0.721f), OnLidSideways, IntoLid),
                new Berth(pen, BeforeLid(0.88f, 1.12f, 0.715f), OnLidSideways, IntoLid));
            // Justo encima de la tapa abierta, para que no tape el botón de cerrar.
            Sign(content, "Equipo de campo: barreno y bolsas", SuitcasePlace + new Vector3(0f, 0.53f, 0f));

            RunningButton(task, "closeButton", content, "Cerrar maleta", Spot(stop, "Botón cerrar maleta"));

            (ToolItem item, string id, bool required, ErrorType type)[] kit =
            {
                (charged, "A01", true, ErrorType.EquipmentUse), (pen, "A02", true, ErrorType.EquipmentUse),
                (bottle, "A03", true, ErrorType.EquipmentUse), (nitrile, "A04", true, ErrorType.Safety),
                (forms, "A05", true, ErrorType.EquipmentUse), (cooler, "A06", true, ErrorType.EquipmentUse),
                (drained, "X01", false, ErrorType.EquipmentUse), (latex, "X02", false, ErrorType.Safety),
                (buffer, "X03", false, ErrorType.EquipmentUse), (mask, "X04", false, ErrorType.Safety)
            };
            Set(task, "parameters", AmbientalData.Parameters);
            Set(task, "entries", kit.Select(k => new KitEntry { item = k.item, eventId = AmbientalData.Id(1, k.id), required = k.required, errorType = k.type }).ToArray());
            Set(task, "protection", new[] { nitrile, latex, mask });
            Set(task, "sequenceEventId", AmbientalData.Id(1, "E02"));
            Set(task, "suitcase", zone);
            // Lo que se guarda, para reponer en el río lo que falte o no sirva.
            Set(task, "record", record);
            Set(task, "supplies", new[]
            {
                new KitSupply { item = nitrile, element = KitElement.Gloves }, new KitSupply { item = bottle, element = KitElement.Bottle },
                new KitSupply { item = charged, element = KitElement.Multiparameter },
                new KitSupply { item = drained, element = KitElement.Multiparameter, usable = false },
                new KitSupply { item = forms, element = KitElement.Forms }, new KitSupply { item = pen, element = KitElement.Pen },
                new KitSupply { item = cooler, element = KitElement.Cooler }
            });
            SetHints(task, Hint(AmbientalData.Id(1, "A04"), nitrile), Hint(AmbientalData.Id(1, "A04"), suitcase),
                Hint(AmbientalData.Id(1, "A01"), suitcase));
            Set(task, "sequenceWarning", "Primero guarda tu protección; después, los equipos.");
            Set(task, "reviewWarning", "Revisa la maleta antes de cerrarla: mira de cerca lo que llevas.");
            Set(task, "hornNotice", "¡El vehículo ya va a salir!");
            Finish(task, content);
            return task;
        }

        /// <summary>
        /// Da a cada elemento su lugar en la maleta: lo acerca desde su punto de partida hasta que toca la espuma, la tapa, las
        /// bolsas o lo ya guardado. Antes asienta las bolsas. La nevera va sobre la mesa, detrás y a la izquierda de la maleta,
        /// y la zona suma un disparador ahí para que dejarla en ese sitio también la guarde.
        /// </summary>
        private static void Pack(Transform content, Transform suitcase, Transform bags, DropZone zone, ToolItem cooler, params Berth[] berths)
        {
            var added = new List<Collider>();
            var probes = new List<GameObject>();
            try
            {
                added.AddRange(Solid(suitcase.Find("Modelo")));
                Physics.SyncTransforms();
                Collider[] bagShapes = Shapes(bags, bags.position, bags.rotation, probes);
                bags.position += Vector3.down * Settle(bags.name, bagShapes, Vector3.down, added);
                added.AddRange(Solid(bags));
                Physics.SyncTransforms();

                var slots = new List<Transform>();
                var owners = new List<ToolItem>();
                var supports = new List<Collider>(added);
                foreach (Berth berth in berths)
                {
                    Vector3 start = content.TransformPoint(berth.Start);
                    Quaternion rotation = content.rotation * berth.Turn;
                    Vector3 toward = content.TransformDirection(berth.Toward);
                    Collider[] shapes = Shapes(berth.Item.transform, start, rotation, probes);
                    float travel = Settle(berth.Item.name, shapes, toward, supports);
                    foreach (Collider shape in shapes) shape.transform.position += toward * travel;
                    supports.AddRange(shapes);
                    Physics.SyncTransforms();
                    slots.Add(Slot(suitcase, berth.Item, start + toward * travel, rotation));
                    owners.Add(berth.Item);
                }

                // La nevera, sin girar, apoyada en la mesa y a un centímetro de la maleta.
                Bounds shell = BoundsOf(suitcase.Find("Modelo/Maleta_Kit")), box = BoundsOf(cooler.transform);
                float table = Designer("Lab_Mesa_Trabajo_Tablero").GetComponent<Renderer>().bounds.max.y;
                var place = new Vector3(shell.min.x - 0.01f - box.extents.x, table + box.extents.y + 0.001f, shell.max.z + 0.005f + box.extents.z);
                slots.Add(Slot(suitcase, cooler, place, content.rotation));
                owners.Add(cooler);
                BoxCollider beside = zone.gameObject.AddComponent<BoxCollider>();
                beside.isTrigger = true;
                beside.center = zone.transform.InverseTransformPoint(place);
                beside.size = box.size + new Vector3(0.03f, 0.04f, 0.03f);

                Set(zone, "slots", slots.ToArray());
                Set(zone, "slotOwners", owners.ToArray());
            }
            finally
            {
                foreach (Collider collider in added) Object.DestroyImmediate(collider);
                foreach (GameObject probe in probes) Object.DestroyImmediate(probe);
            }
        }

        private static Transform Slot(Transform suitcase, ToolItem item, Vector3 position, Quaternion rotation)
        {
            Transform slot = Node(suitcase, "Lugar " + item.name, Vector3.zero);
            slot.SetPositionAndRotation(position, rotation);
            return slot;
        }

        /// <summary>Colisionadores temporales, con la forma exacta de cada malla, para que lo guardado se apoye en ellas.</summary>
        private static IEnumerable<Collider> Solid(Transform root) =>
            root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).Select(f =>
            {
                MeshCollider collider = f.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = f.sharedMesh;
                return (Collider)collider;
            }).ToArray();

        /// <summary>Copias convexas de las mallas de root como quedarían con root en esa posición y giro.</summary>
        private static Collider[] Shapes(Transform root, Vector3 position, Quaternion rotation, List<GameObject> probes)
        {
            Matrix4x4 there = Matrix4x4.TRS(position, rotation, root.lossyScale) * root.worldToLocalMatrix;
            var shapes = new List<Collider>();
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null
                         && f.GetComponent<Renderer>() != null && f.GetComponentInParent<Canvas>(true) == null))
            {
                Matrix4x4 pose = there * filter.transform.localToWorldMatrix;
                var copy = new GameObject("Forma " + filter.name);
                probes.Add(copy);
                copy.transform.SetPositionAndRotation(pose.GetPosition(), pose.rotation);
                copy.transform.localScale = pose.lossyScale;
                MeshCollider collider = copy.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                collider.convex = true;
                shapes.Add(collider);
            }
            Physics.SyncTransforms();
            return shapes.ToArray();
        }

        /// <summary>Cuánto hay que mover las formas en esa dirección para que toquen algo de supports, al cuarto de milímetro.</summary>
        private static float Settle(string name, Collider[] shapes, Vector3 toward, IReadOnlyCollection<Collider> supports)
        {
            bool Touches(float travel)
            {
                foreach (Collider shape in shapes)
                foreach (Collider other in supports)
                    if (Physics.ComputePenetration(shape, shape.transform.position + toward * travel, shape.transform.rotation,
                            other, other.transform.position, other.transform.rotation, out _, out float depth) && depth > 1e-5f) return true;
                return false;
            }

            if (Touches(0f)) throw new InvalidOperationException($"{name} empieza metido en la maleta: sube su punto de partida.");
            for (float free = 0f, next = SettleStep; next <= SettleReach; free = next, next += SettleStep)
            {
                if (!Touches(next)) continue;
                while (next - free > 0.00025f)
                {
                    float middle = (free + next) / 2f;
                    if (Touches(middle)) next = middle;
                    else free = middle;
                }
                return next;
            }
            throw new InvalidOperationException($"{name} no encontró dónde apoyarse en la maleta.");
        }
    }
}
