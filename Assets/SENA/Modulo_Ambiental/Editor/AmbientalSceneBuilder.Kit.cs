using System.Linq;
using Sena.Core;
using Sena.Interaction;
using UnityEngine;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;

namespace Sena.Modulo.Ambiental.Editor
{
    /// <summary>
    /// Tarea 1: los diez elementos en la mesa del laboratorio, en el orden en que el diseñador los dejó, y la maleta a la derecha.
    /// La maleta acepta los diez: si alguno no cupiera, revelaría la respuesta.
    /// </summary>
    public static partial class AmbientalSceneBuilder
    {
        // El tablero de la mesa de trabajo del diseñador está a 0,90 m.
        private const float KitTable = 0.9f;
        // La maleta del diseñador está en otra mesa, a 1,8 m: la copia va al borde derecho de la mesa de trabajo.
        private static readonly Vector3 SuitcasePlace = new Vector3(0.7f, KitTable, 0.55f);
        private const float SuitcaseSize = 0.5f;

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
            ToolItem cooler = Element(task, content, "Nevera de icopor", KitSpot(6), null, 0f, "Kit_08_Nevera_Icopor");
            ToolItem drained = Element(task, content, "Multiparámetro", KitSpot(10), "Batería: 8 %", 0f, "Kit_01_Multiparametro_Descargado");
            ToolItem pen = Element(task, content, "Esfero", KitSpot(7), null, 0f, "Esfero_Cuerpo");
            ToolItem bottle = Element(task, content, "Frasco ámbar", KitSpot(8), null, 0f, "Kit_03_Frasco_Ambar");
            ToolItem nitrile = Element(task, content, "Guantes de nitrilo", KitSpot(9), null, 0f, "Kit_04_Guantes_Nitrilo");
            ToolItem latex = Element(task, content, "Guantes de látex", KitSpot(5), null, 0f, "Kit_05_Guantes_Latex");

            Transform suitcase = Copy(content, "Maleta", SuitcasePlace, true, SuitcaseSize, Designer("Maleta_Kit"));
            float inside = 0.08f;
            DropZone zone = Zone(content, "Zona maleta", SuitcasePlace + Vector3.up * SuitcaseSize / 2f, Vector3.one * SuitcaseSize,
                new ToolItem[0], Slots(suitcase, 5, 2, new Vector2(0.09f, 0.2f), inside));
            Droppable(task, zone, Glow(suitcase.gameObject));
            // El barreno y las bolsas ya vienen en la maleta: la tarea 3 nunca queda sin su equipo.
            Copy(suitcase, "Bolsas de muestra", new Vector3(0.17f, inside, -0.1f), true, 0f, Designer("Bolsa_Muestra_0", "Bolsa_Muestra_1", "Bolsa_Muestra_2"));
            Sign(content, "Equipo de campo: barreno y bolsas", SuitcasePlace + new Vector3(0f, SuitcaseSize + 0.08f, 0f));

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
    }
}
