using System.Linq;
using Sena.EditorTools;
using Sena.Interaction;
using UnityEngine;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.UiKit;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>
    /// Estación 5: lo usado en el servicio queda en el carro de la izquierda, los lugares de guardado en el escritorio
    /// de la derecha, la caja de desechos al frente a la izquierda y el motor, ya tapado, al frente.
    /// </summary>
    public static partial class DieselSceneBuilder
    {
        private const float DrawerTravel = 0.26f;

        private static ServiceClosingTask BuildClosing(Transform station)
        {
            ServiceClosingTask task = Setup<ServiceClosingTask>(station, 5, out Transform content, 0.5f, new Vector3(0f, 1.72f, 1f));
            ToolItem forgotten = ClosedEngine(content);

            // Lo que quedó del servicio.
            Vector3 cartPlace = new Vector3(-0.82f, 0f, -0.14f);
            ArtModel cart = Furniture(content, "carro_herramientas", cartPlace, -90f);
            float cartTop = PlaceOf(content, cart.Anchor("ANC_ZONA_CARGA")).y;
            Vector3 OnCart(float x, float z) => new Vector3(-x, cartTop, z);
            ArtModel boltTray = Fixed(content, "bandeja_personal", OnCart(0.7f, 0.14f), -90f);
            ToolItem usedBolts = UsedBolts(content, PlaceOf(content, boltTray.Anchor("ANC_ZONA_DEPOSITO")));
            ToolItem micrometer = Tool(content, "micrometro", "Micrómetro", OnCart(0.67f, -0.1f), -90f);
            ToolItem scanner = Tool(content, "escaner_obd2", "Escáner", OnCart(0.69f, -0.26f), -90f);
            ScannerDisplay(PartOf(scanner, "ANC_PANTALLA"));
            ToolItem manual = Tool(content, "manual_servicio", "Manual de servicio", OnCart(0.7f, -0.45f), -90f);
            Transform toolSlot = Node(content, "Lugar de la herramienta", OnCart(0.96f, -0.1f), new Vector3(0f, 180f, 0f));
            DropZone toolPlace = Zone(content, "Zona carro", OnCart(0.82f, -0.14f) + Vector3.up * 0.14f, new Vector3(0.62f, 0.36f, 0.9f),
                new[] { forgotten }, new[] { toolSlot }, Silhouette(forgotten, toolSlot));

            // Lugares de guardado.
            ArtModel waste = Furniture(content, "caja_desechos", new Vector3(-0.74f, 0f, 0.62f), -50f, 0.5f);
            Tag(content, "Caja de desechos técnicos", PlaceOf(content, waste.Anchor("ANC_ROTULO")), new Vector3(0f, -50f, 0f), 0.0009f);
            ArtModel desk = Furniture(content, "escritorio_cajon", new Vector3(0.88f, 0f, 0f), 90f);
            float deskTop = _contract.Find("escritorio_cajon").placeholderSize.y;
            Vector3 OnDesk(float x, float z) => new Vector3(x, deskTop, z);
            ArtModel microCase = Fixed(content, "estuche_micrometro", OnDesk(0.72f, 0.36f), 90f);
            ArtModel charger = Fixed(content, "base_carga_escaner", OnDesk(0.7f, -0.38f), 90f);
            ToolItem cloth = Tool(content, "pano_microfibra", "Paño de microfibra", OnDesk(0.68f, 0.12f), 90f);
            ArtModel tablet = Fixed(content, "tableta", OnDesk(0.92f, -0.02f), 90f);
            Transform drawer = desk.Anchor("PZ_cajon");
            Vector3 drawerClosed = drawer.localPosition;
            drawer.localPosition += Vector3.forward * DrawerTravel;

            StorageEntry[] entries =
            {
                Store(content, usedBolts, "Zona desechos", waste.Anchor("ANC_ZONA_DEPOSITO"), 0.28f, new Vector3(0.52f, 0.5f, 0.52f), waste.Node,
                    "MOT.T5.E01", "Faltan los pernos usados: llévalos a la caja de desechos técnicos."),
                Store(content, micrometer, "Zona estuche", microCase.Anchor("SLOT_MICROMETRO"), 0.08f, new Vector3(0.28f, 0.28f, 0.3f), microCase.Node,
                    "MOT.T5.E04", "Falta guardar el micrómetro en su estuche."),
                Store(content, scanner, "Zona base", charger.Anchor("SLOT_ESCANER"), 0.04f, new Vector3(0.3f, 0.34f, 0.28f), charger.Node,
                    "MOT.T5.E05", "Falta dejar el escáner en su base de carga."),
                Store(content, manual, "Zona cajon", desk.Anchor("SLOT_MANUAL"), 0.1f, new Vector3(0.42f, 0.34f, 0.46f), drawer,
                    "MOT.T5.E06", "Falta guardar el manual de servicio en el cajón.")
            };
            CleaningEntry[] cleanings =
            {
                Soil(micrometer, cloth, "MOT.T5.E02", new Vector2(0.1f, 0.02f), 0.021f, 4, 0.01f, new Vector3(0.17f, 0.09f, 0.1f)),
                Soil(scanner, cloth, "MOT.T5.E03", new Vector2(0.08f, 0.17f), 0.044f, 6, 0.016f, new Vector3(0.15f, 0.11f, 0.24f))
            };

            Set(task, "entries", entries);
            Set(task, "cleanings", cleanings);
            Set(task, "manual", manual);
            Set(task, "drawer", drawer);
            Set(task, "drawerClosed", drawerClosed);
            Set(task, "forgotten", forgotten);
            Set(task, "forgottenHighlight", forgotten.GetComponent<Highlighter>());
            Set(task, "forgottenPlace", toolPlace);
            Set(task, "workOrder", Form(content, "Orden de trabajo", new Vector3(1.02f, 1.32f, 0f), 90f, DieselData.Parameters.workOrder, false, null));
            Set(task, "finishAttempt", RunningButton(task, "finishButton", content, "Finalizar", new Vector3(0.64f, 1.32f, 0.6f), 45f).gameObject.AddComponent<InactivePress>());
            SetHints(task,
                Hint("MOT.T5.E01", usedBolts), Hint("MOT.T5.E02", cloth), Hint("MOT.T5.E03", cloth), Hint("MOT.T5.E04", micrometer),
                Hint("MOT.T5.E05", scanner), Hint("MOT.T5.E06", manual), Hint("MOT.T5.E07", forgotten), Hint("MOT.T5.E08", Glow(tablet.Node.gameObject)));
            return task;
        }

        /// <summary>Motor con la tapa y los pernos puestos. Encima quedó una llave.</summary>
        private static ToolItem ClosedEngine(Transform content)
        {
            ArtModel bench = Furniture(content, "banco_bajo", new Vector3(0f, 0f, 0.82f));
            ArtModel engine = Furniture(content, "motor_diesel", PlaceOf(content, bench.Anchor("SLOT_MOTOR")));
            Fixed(content, "tapa_valvulas", PlaceOf(content, engine.Anchor("SLOT_TAPA_VALVULAS")));
            foreach (Transform anchor in Anchors(engine, "SLOT_PERNO_", 8)) Fixed(content, "perno_tapa", PlaceOf(content, anchor) + Vector3.down * 0.03f);
            return Tool(content, "llave_mm", "Llave 13 mm", PlaceOf(content, engine.Anchor("SLOT_OLVIDO")), 90f);
        }

        /// <summary>Los ocho pernos viejos se toman juntos.</summary>
        private static ToolItem UsedBolts(Transform content, Vector3 rest)
        {
            Transform node = Node(content, "Pernos", Vector3.zero);
            foreach (int i in Enumerable.Range(0, 8))
                _art.Model(node, _contract.Find("perno_tapa"), new Vector3((i % 4 - 1.5f) * 0.026f, 0.009f, i / 4 * 0.045f - 0.04f), new Vector3(90f, (i * 37) % 30 - 15f, 0f));
            return AsTool(node, "Pernos usados", rest, -90f, null);
        }

        private static StorageEntry Store(Transform content, ToolItem item, string zone, Transform slot, float zoneHeight, Vector3 zoneSize, Transform place,
            string eventId, string missingWarning) => new StorageEntry
        {
            item = item,
            place = Zone(content, zone, PlaceOf(content, slot) + Vector3.up * zoneHeight, zoneSize, new[] { item }, new[] { slot }),
            placeHighlight = Glow(place.gameObject),
            eventId = eventId,
            missingWarning = missingWarning
        };

        /// <summary>Manchas de grasa pegadas al equipo: se limpia apoyado en la mesa o sostenido en la otra mano.</summary>
        private static CleaningEntry Soil(ToolItem item, ToolItem cloth, string eventId, Vector2 area, float height, int count, float smallest, Vector3 reach) =>
            new CleaningEntry
            {
                item = item,
                dirt = Rub(item.transform, "Suciedad", Vector3.up * height, reach, new[] { cloth }, 0.5f, Grime(item.transform, area, height, count, smallest)),
                eventId = eventId
            };
    }
}
