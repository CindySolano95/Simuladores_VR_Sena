using System.Linq;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.TaskKit;

namespace Sena.Modulo.Agro.Editor
{
    /// <summary>
    /// Tarea 1: los nueve elementos de la bodega sobre su mesa, en dos filas, la maleta de campo a la derecha y el barreno
    /// parado junto a ella. La maleta acepta los diez: si alguno no cupiera, revelaría la respuesta. La del diseñador es más
    /// pequeña que el overol y las botas, así que la copia va más grande y lo guardado se acomoda en capas.
    /// </summary>
    public static partial class AgroSceneBuilder
    {
        // El tablero de la mesa de la bodega está a 0,86 m.
        private const float KitTable = 0.86f;
        private const float SuitcaseSize = 0.6f;
        // Tres capas de cuatro lugares dentro de la maleta, medidas desde su base.
        private static readonly float[] SuitcaseLayers = { 0.3f, 0.42f, 0.54f };
        private static readonly Vector2 SuitcaseSpacing = new Vector2(0.14f, 0.14f);

        private static AgroKitTask BuildKit(StationStop stop, PackedKit packed)
        {
            AgroKitTask task = Setup<AgroKitTask>(stop, AgroData.Task(1), out Transform content);
            Vector3 KitSpot(int element) => Spot(stop, $"Elemento {element}", KitTable);

            // Adelante lo pequeño y atrás lo grande, para que nada tape a nada. La bodega no tiene plántulas: se copia una del
            // lote, que allá sigue a la vista para la siembra.
            ToolItem sunglasses = Element(task, content, "Gafas de sol", KitSpot(1), null, 0f, "Distractor_Gafas_Sol");
            ToolItem shovel = Element(task, content, "Palín", KitSpot(2), null, 0f, "Bodega_Palin_Hoja", "Bodega_Palin_Mango");
            ToolItem syringe = Element(task, content, "Jeringa", KitSpot(3), "Usada y sin tapa", 0f,
                "Jeringa_Aguja", "Jeringa_Cuerpo", "Jeringa_Embolo", "Jeringa_Suciedad");
            ToolItem seedling = Element(task, content, "Plántulas de café", KitSpot(4), null, 0f, "Plantula_Cafe_Bolsa_2");
            KeepOriginal(Designer("Plantula_Cafe_Bolsa_2"));
            ToolItem clothGloves = Element(task, content, "Guantes de tela", KitSpot(5), null, 0f, "EPP_Guantes_Tela");
            ToolItem shoes = Element(task, content, "Zapatos de tela", KitSpot(6), null, 0f, "Distractor_Zapatos_Tela");
            ToolItem overall = Element(task, content, "Overol impermeable", KitSpot(7), null, 0.3f, "EPP_Overol");
            ToolItem health = Element(task, content, "Kit de salud animal", KitSpot(8), null, 0.3f,
                "Kit_Salud_Animal_Caja", "Kit_Salud_Animal_Asa", "Kit_Salud_Animal_Cruz_H", "Kit_Salud_Animal_Cruz_V");
            ToolItem boots = Element(task, content, "Botas de caucho", KitSpot(9), null, 0.28f, "EPP_Botas_Caucho");
            ToolItem auger = Auger(task, content, Spot(stop, "Barreno", 0f));

            Vector3 suitcasePlace = Spot(stop, "Maleta", KitTable);
            Transform suitcase = Copy(content, "Maleta", suitcasePlace, true, SuitcaseSize, Designer("Maleta_Campo"));
            Copy(suitcase, "Termo", new Vector3(0.1f, SuitcaseLayers[0], 0.1f), true, 0f, Designer("Bodega_Termo_Agua"));
            Transform[] slots = SuitcaseLayers.SelectMany(layer => Slots(suitcase, 2, 2, SuitcaseSpacing, layer)).ToArray();
            DropZone zone = Zone(content, "Zona maleta", suitcasePlace + Vector3.up * SuitcaseSize / 2f, Vector3.one * 0.5f,
                new ToolItem[0], slots);
            Highlighter suitcaseGlow = Glow(suitcase.gameObject);
            Droppable(task, zone, suitcaseGlow);

            RunningButton(task, "closeButton", content, "Cerrar maleta", Spot(stop, "Botón cerrar maleta"));

            (ToolItem item, string id, bool required, ErrorType type)[] kit =
            {
                (overall, "A01", true, ErrorType.Safety), (boots, "A02", true, ErrorType.Safety),
                (auger, "A03", true, ErrorType.EquipmentUse), (shovel, "A04", true, ErrorType.EquipmentUse),
                (seedling, "A05", true, ErrorType.EquipmentUse), (health, "A06", true, ErrorType.EquipmentUse),
                (shoes, "X01", false, ErrorType.Safety), (syringe, "X02", false, ErrorType.Safety),
                (clothGloves, "X03", false, ErrorType.Safety), (sunglasses, "X04", false, ErrorType.Safety)
            };
            Set(task, "parameters", AgroData.Parameters);
            Set(task, "entries", kit.Select(k => new KitEntry { item = k.item, eventId = AgroData.Id(1, k.id), required = k.required, errorType = k.type }).ToArray());
            Set(task, "protection", new[] { overall, boots, shoes, clothGloves, sunglasses });
            Set(task, "sequenceEventId", AgroData.Id(1, "E02"));
            Set(task, "suitcase", zone);
            Set(task, "packed", packed);
            SetHints(task, Hint(AgroData.Id(1, "A01"), overall), Hint(AgroData.Id(1, "A01"), suitcaseGlow),
                Hint(AgroData.Id(1, "A03"), suitcaseGlow));
            Set(task, "sequenceWarning", "Primero guarda tu protección; después, las herramientas.");
            Set(task, "reviewWarning", "Revisa la maleta antes de cerrarla: mira de cerca lo que llevas.");
            Set(task, "hornNotice", "¡El vehículo ya va a salir hacia el lote!");
            Finish(task, content);
            return task;
        }

        /// <summary>
        /// El barreno de la bodega, copiado y parado sobre su broca junto a la mesa, con el mango arriba: así se toma sin agacharse.
        /// El del diseñador está acostado y su malla viene corrida; la copia se centra en lo que se ve.
        /// </summary>
        private static ToolItem Auger(TaskController task, Transform content, Vector3 onFloor)
        {
            Transform node = Copy(content, "Barreno", Vector3.zero, false, 0f, Designer("Barreno_Bodega"));
            Transform model = node.Find("Modelo");
            Transform handle = model.GetComponentsInChildren<Transform>(true).First(t => t.name.EndsWith("_Mango"));
            Quaternion lying = model.localRotation, standing = lying;
            float tallest = 0f;
            foreach (Quaternion turn in new[]
                     {
                         Quaternion.identity, Quaternion.Euler(90f, 0f, 0f), Quaternion.Euler(-90f, 0f, 0f),
                         Quaternion.Euler(0f, 0f, 90f), Quaternion.Euler(0f, 0f, -90f), Quaternion.Euler(180f, 0f, 0f)
                     })
            {
                model.localRotation = turn * lying;
                Bounds whole = BoundsOf(node);
                if (BoundsOf(handle).center.y <= whole.center.y || whole.size.y <= tallest) continue;
                tallest = whole.size.y;
                standing = model.localRotation;
            }
            model.localRotation = standing;
            model.localPosition -= node.InverseTransformPoint(BoundsOf(node).center);

            ToolItem item = Item(node, "Barreno");
            node.localPosition = onFloor + Vector3.up * (BoundsOf(node).extents.y + 0.002f);
            Pickable(task, item);
            return item;
        }
    }
}
