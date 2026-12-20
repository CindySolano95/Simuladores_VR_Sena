using System.Linq;
using Autohand;
using Sena.Core;
using Sena.EditorTools;
using Sena.Interaction;
using UnityEngine;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using Highlighter = Sena.Interaction.Highlighter;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>Estación 1: banco de la pared con los diez elementos, carro a la derecha y estante de inflamables a la izquierda.</summary>
    public static partial class DieselSceneBuilder
    {
        // El banco está contra el tablero de herramientas de la pared: el tablero de la tarea va más cerca, a la izquierda.
        private static readonly Vector3 HudOverBench = new Vector3(-0.59f, 1.56f, 0.72f);

        private static WorkshopPreparationTask BuildPreparation(Transform station)
        {
            WorkshopPreparationTask task = Setup<WorkshopPreparationTask>(station, 1, out Transform content, 0.62f, new Vector3(0.3f, 1.6f, 0.68f),
                HudOverBench, -40f);
            // El banco es parte del garaje: aquí solo lleva su colisionador.
            BoxCollider bench = Node(content, "Banco", new Vector3(0f, BenchTop / 2f, 0.6f)).gameObject.AddComponent<BoxCollider>();
            bench.size = new Vector3(2.4f, BenchTop, 0.76f);
            Vector3 OnTable(float x, float z) => new Vector3(x, BenchTop, z);

            ToolItem torque = Tool(content, "torquimetro_danado", "Torquímetro", OnTable(-0.53f, 0.35f), 90f);
            ToolItem gauges = Tool(content, "calibrador_galgas", "Calibrador de galgas", OnTable(0.06f, 0.34f));
            ToolItem manual = Tool(content, "manual_servicio", "Manual de servicio", OnTable(0.35f, 0.48f));
            ToolItem cleaner = Tool(content, "limpiador_frenos", "Limpiador de frenos", OnTable(-0.36f, 0.6f));
            ToolItem wrenches = Tool(content, "juego_llaves_mm", "Juego de llaves en mm", OnTable(-0.15f, 0.37f));
            ToolItem overall = Tool(content, "overol", "Overol", OnTable(0.02f, 0.83f));
            ToolItem glasses = Tool(content, "gafas_seguridad", "Gafas de seguridad", OnTable(-0.17f, 0.57f), 180f);
            ToolItem gloves = Tool(content, "guantes_nitrilo", "Guantes de nitrilo", OnTable(0.06f, 0.56f));
            ToolItem boots = Tool(content, "botas_seguridad", "Botas de seguridad", OnTable(0.6f, 0.78f), 180f);

            Named(torque, "Torquímetro", 0.08f);
            Named(gauges, "Calibrador de galgas", 0.06f);
            Named(manual, "Manual", 0.09f);
            Named(cleaner, "Limpiador de frenos", 0.29f);
            Named(wrenches, "Llaves en mm", 0.06f);
            Named(overall, "Overol", 0.12f);
            Named(glasses, "Gafas", 0.11f);
            Named(gloves, "Guantes", 0.09f);
            Named(boots, "Botas", 0.2f);

            ArtModel grinder = Fixed(content, "amoladora", OnTable(-0.58f, 0.78f));
            Particles(grinder.Anchor("ANC_VFX_CHISPAS"), "Chispas", new Color32(0xFF, 0xB0, 0x2E, 0xFF), 40f, 0.35f, 0.9f, 0.006f, 0.6f, 18f);

            ArtModel tray = Fixed(content, "bandeja_personal", OnTable(0.64f, 0.4f));
            Sign(tray.Anchor("ANC_ROTULO"), "M4_rotulo_objetos_personales", "Objetos personales", 0f, UnityEngine.Color.white, 0.0008f);
            Transform deposit = tray.Anchor("ANC_ZONA_DEPOSITO");
            DropZone personalTray = Zone(content, "Zona personal", PlaceOf(content, deposit) + Vector3.up * 0.06f, new Vector3(0.32f, 0.18f, 0.26f),
                new ToolItem[0], new[] { Node(deposit, "Espacio 1", new Vector3(0.05f, 0f, 0f)), Node(deposit, "Espacio 2", new Vector3(-0.05f, 0f, 0f)) });

            ArtModel shelf = Furniture(content, "estante_inflamables", new Vector3(-0.9f, 0f, -0.25f), -90f, ShelfTop);
            Sign(shelf.Anchor("ANC_ROTULO"), "M4_rotulo_inflamables", "Inflamables", 26f, UiAtlas.Theme.ink, 0.0011f);
            Transform shelfSlot = shelf.Anchor("ANC_ZONA_DEPOSITO");
            DropZone flammables = Zone(content, "Zona inflamables", PlaceOf(content, shelfSlot) + Vector3.up * 0.13f, new Vector3(0.5f, 0.3f, 0.42f),
                new[] { cleaner }, new[] { shelfSlot });

            ArtModel cartModel = Furniture(content, "carro_herramientas", new Vector3(0.86f, 0f, -0.25f), 90f);
            DropZone cart = Zone(content, "Zona carro", PlaceOf(content, cartModel.Anchor("ANC_ZONA_CARGA")) + Vector3.up * 0.14f, new Vector3(0.5f, 0.36f, 0.8f),
                new[] { torque, gauges, manual, cleaner, wrenches, glasses, gloves },
                // Cabe todo lo de la mesa, también lo que no debería ir: si algo no entrara, revelaría la respuesta.
                Anchors(cartModel, "SLOT_HERR_", 6).Append(Node(cartModel.Anchor("ANC_ZONA_CARGA"), "Espacio extra", Vector3.zero)).ToArray());

            (WearableItem wearable, string id)[] protection =
            {
                (Wearable(overall, Unseen(content, "Overol puesto")), "MOT.T1.E01"),
                (Wearable(boots, Unseen(content, "Botas puestas")), "MOT.T1.E04")
            };
            (ToolItem item, string id, bool required)[] tools =
            {
                (gauges, "MOT.T1.E07", true), (manual, "MOT.T1.E08", true), (wrenches, "MOT.T1.E09", true), (torque, "MOT.T1.X01", false)
            };
            KitEntry[] packedProtection =
            {
                new KitEntry { item = glasses, eventId = "MOT.T1.E02", errorType = ErrorType.Safety },
                new KitEntry { item = gloves, eventId = "MOT.T1.E03", errorType = ErrorType.Safety }
            };
            HandAccessory watch = Accessory(content, "reloj_pulsera", "Reloj", _left, _right, new Vector3(0f, -0.035f, -0.09f), Vector3.zero, OnTable(0.54f, 0.58f));
            HandAccessory ring = Accessory(content, "anillo", "Anillo", _right, _left, new Vector3(0f, 0.01f, 0.05f), new Vector3(90f, 0f, 0f), OnTable(0.64f, 0.58f));

            RunningButton(task, "closeButton", content, "Cerrar carro", new Vector3(1.0f, 1.3f, -0.2f), 90f);
            Set(task, "protection", protection.Select(p => new ProtectionEntry { wearable = p.wearable, eventId = p.id }).ToArray());
            Set(task, "sequenceEventId", "MOT.T1.E10");
            Set(task, "accessories", new[] { watch, ring });
            Set(task, "personalTray", personalTray);
            Set(task, "accessoriesEventId", "MOT.T1.E05");
            Set(task, "cleaner", cleaner);
            Set(task, "flammablesShelf", flammables);
            Set(task, "flammablesEventId", "MOT.T1.E06");
            Set(task, "entries", tools.Select(t => new KitEntry { item = t.item, eventId = t.id, required = t.required, errorType = ErrorType.EquipmentUse }).ToArray());
            Set(task, "packedProtection", packedProtection);
            Set(task, "cart", cart);
            Highlighter cartGlow = Glow(cartModel.Node.gameObject);
            SetHints(task,
                Hint("MOT.T1.E01", overall), Hint("MOT.T1.E04", boots),
                Hint("MOT.T1.E02", glasses), Hint("MOT.T1.E02", cartGlow), Hint("MOT.T1.E03", gloves), Hint("MOT.T1.E03", cartGlow),
                Hint("MOT.T1.E05", Glow(tray.Node.gameObject)), Hint("MOT.T1.E07", cartGlow));
            Set(task, "sequenceWarning", "Primero ponte el overol y las botas; después, las herramientas.");
            Set(task, "missingWarning", "Aún te falta: {0}.");
            Set(task, "toolsWarning", "Revisa las herramientas del carro.");
            return task;
        }

        /// <summary>Reloj o anillo: se ve en una mano y, al retirarlo con la otra, aparece como objeto.</summary>
        private static HandAccessory Accessory(Transform content, string id, string display, Hand wearer, Hand remover, Vector3 offset, Vector3 wornTurn, Vector3 rest)
        {
            ToolItem item = Tool(content, id, display, rest);
            Transform node = Node(content, display + " puesto", Vector3.zero);
            ArtModel worn = _art.Model(node, _contract.Find(id), Vector3.zero, wornTurn);
            // El nombre también se lee en la mano: muchos no notan que lo traen puesto.
            FloatingName(worn.Node, display, 0.07f);
            Named(item, display, 0.06f);
            GripPoint grip = node.gameObject.AddComponent<GripPoint>();
            Set(grip, "hands", new[] { remover });
            Set(grip, "radius", 0.15f);
            HandAccessory accessory = node.gameObject.AddComponent<HandAccessory>();
            Set(accessory, "wearer", wearer);
            Set(accessory, "offset", offset);
            Set(accessory, "wornVisual", worn.Node.gameObject);
            Set(accessory, "item", item);
            item.gameObject.SetActive(false);
            return accessory;
        }
    }
}
