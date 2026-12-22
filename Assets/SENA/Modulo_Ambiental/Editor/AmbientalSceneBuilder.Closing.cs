using System.Linq;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;
using Highlighter = Sena.Interaction.Highlighter;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;

namespace Sena.Modulo.Ambiental.Editor
{
    /// <summary>
    /// Tarea 5: los residuos sobre la mesa de residuos del diseñador, las tres canecas a la izquierda y el estante a la derecha.
    /// Las canecas y el estante del diseñador quedan a más de un metro: van copias al alcance, mirando a la persona.
    /// </summary>
    public static partial class AmbientalSceneBuilder
    {
        private const float WasteTable = 0.9f;
        private const float BinTop = 0.74f;
        // Lo que hay que recorrer frotando, y lo que dura el mismo gesto con la asistencia.
        private const float RubDistance = 0.5f, RubSeconds = 3f, RubAbove = 0.08f;

        private static WasteClosingTask BuildClosing(StationStop stop)
        {
            WasteClosingTask task = Setup<WasteClosingTask>(stop, 5, out Transform content);
            Vector3 OnTable(float x, float z) => new Vector3(x, WasteTable, z);

            ToolItem fruit = Element(task, content, "Restos de fruta", Spot(stop, "Residuo 1", WasteTable), null, 0f, "Residuo_Restos_Fruta");
            ToolItem napkins = Element(task, content, "Servilletas", Spot(stop, "Residuo 2", WasteTable), null, 0f, "Residuo_Servilletas");
            ToolItem wrapper = Element(task, content, "Envoltura limpia", Spot(stop, "Residuo 4", WasteTable), null, 0f, "Residuo_Envoltura");
            ToolItem gloves = Element(task, content, "Guantes usados", Spot(stop, "Residuo 3", WasteTable), null, 0f, "Residuo_Guantes_Usados");
            ToolItem[] waste = { fruit, napkins, wrapper, gloves };

            DropZone white = Bin(task, content, "Caneca blanca", new Vector3(-0.95f, 0f, 0.22f), waste, "Caneca_Aprovechables_Blanca");
            DropZone green = Bin(task, content, "Caneca verde", new Vector3(-0.68f, 0f, 0.68f), waste, "Caneca_Organicos_Verde");
            DropZone black = Bin(task, content, "Caneca negra", new Vector3(-0.25f, 0f, 0.96f), waste, "Caneca_No_Aprovechables_Negra");

            ToolItem cloth = Cloth(task, content, OnTable(-0.05f, 0.66f));
            ToolItem meter = Element(task, content, "Multiparámetro", Spot(stop, "Equipo por limpiar", WasteTable), null, 0f, "Kit_09_Multiparametro_Cargado");
            ToolItem cooler = Element(task, content, "Nevera de icopor", OnTable(0.66f, 0.64f), null, 0f, "Kit_08_Nevera_Icopor");

            // El estante pintado del diseñador sigue en su pared; esta repisa es la que se alcanza. Va a la derecha y alta, como
            // repisa de pared: por encima de la mirada al equipo sucio y con espacio para limpiarlo debajo.
            const float shelfBase = 1.35f, onShelf = shelfBase + 0.02f;
            Transform shelf = Copy(content, "Estante", new Vector3(0.7f, shelfBase, 0.25f), true, 0.45f, Designer("Estante_Siluetas_Repisa"));
            shelf.localEulerAngles = new Vector3(0f, 90f, 0f);
            Originals.Remove(Designer("Estante_Siluetas_Repisa").gameObject);
            // Las siluetas se sacan del equipo limpio; después se le ponen las manchas.
            ShelfEntry[] equipment =
            {
                Shelved(task, content, meter, new Vector3(0.52f, onShelf, 0.18f)),
                Shelved(task, content, cooler, new Vector3(0.84f, onShelf, 0.36f))
            };
            (equipment[0].dirt, equipment[0].cleanBorder) = Soil(task, meter, cloth, napkins);

            RunningButton(task, "finishButton", content, "Finalizar jornada", Spot(stop, "Botón finalizar"));

            Set(task, "residues", new[]
            {
                new WasteEntry { item = fruit, bin = green, eventId = AmbientalData.Id(5, "R01") },
                new WasteEntry { item = napkins, bin = black, eventId = AmbientalData.Id(5, "R02") },
                new WasteEntry { item = wrapper, bin = white, eventId = AmbientalData.Id(5, "R03") },
                new WasteEntry { item = gloves, bin = black, eventId = AmbientalData.Id(5, "R04") }
            });
            Set(task, "bins", new[] { white, green, black });
            Set(task, "equipment", equipment);
            Set(task, "cleanEventId", AmbientalData.Id(5, "E02"));
            Set(task, "shelfEventId", AmbientalData.Id(5, "E03"));
            Set(task, "finishEventId", AmbientalData.Id(5, "E04"));
            SetHints(task, Hint(AmbientalData.Id(5, "R01"), fruit), Hint(AmbientalData.Id(5, "E02"), cloth), Hint(AmbientalData.Id(5, "E02"), meter),
                Hint(AmbientalData.Id(5, "E03"), Glow(shelf.gameObject)));
            Set(task, "pendingWarning", "Aún queda algo por hacer. Revisa la mesa, los equipos y el estante.");
            Finish(task, content);
            return task;
        }

        /// <summary>Caneca copiada con su rótulo mirando a la persona. Recibe cualquier residuo y ya no lo devuelve.</summary>
        private static DropZone Bin(TaskController task, Transform content, string name, Vector3 place, ToolItem[] waste, string source)
        {
            Transform bin = Copy(content, name, place, true, 0f, Designer(source, source + "_Rotulo", source + "_Tapa_Aro"));
            bin.localEulerAngles = new Vector3(0f, Mathf.Atan2(place.x, place.z) * Mathf.Rad2Deg, 0f);
            // La zona llega por encima de la boca: el residuo se suelta con la mano a la altura de la cintura.
            DropZone zone = Zone(content, "Zona " + name, place + Vector3.up * (BinTop - 0.05f), new Vector3(0.42f, 0.5f, 0.42f),
                waste, Slots(bin, 2, 2, new Vector2(0.12f, 0.12f), BinTop - 0.25f), null, true);
            Droppable(task, zone, Glow(bin.gameObject));
            return zone;
        }

        private static ToolItem Cloth(TaskController task, Transform content, Vector3 onTable)
        {
            Transform node = Node(content, "Pañuelo", Vector3.zero);
            Shape(node, "Tela", PrimitiveType.Cube, Vector3.zero, new Vector3(0.16f, 0.01f, 0.14f), Color("Pañuelo", "#E8E2D2"));
            ToolItem item = Item(node, "Pañuelo");
            node.localPosition = onTable + Vector3.up * 0.007f;
            Pickable(task, item);
            return item;
        }

        /// <summary>Manchas sobre el equipo y su borde naranja, que es la última en irse. Al quedar limpio aparece el verde.</summary>
        private static (RubSurface dirt, GameObject clean) Soil(TaskController task, ToolItem item, params ToolItem[] tools)
        {
            Bounds bounds = BoundsOf(item.transform);
            Vector3 top = item.transform.InverseTransformPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
            Transform stains = Node(item.transform, "Manchas", Vector3.zero);
            Material mud = Color("Barro", "#6B5134");
            GameObject[] patches = Enumerable.Range(0, 6).Select(i =>
                Shape(stains, "Mancha", PrimitiveType.Cylinder,
                    top + new Vector3(((i % 3) - 1) * bounds.size.x * 0.28f, 0.001f, ((i / 3) - 0.5f) * bounds.size.z * 0.4f),
                    new Vector3(0.035f, 0.0008f, 0.03f), mud, new Vector3(0f, i * 50f, 0f))).ToArray();
            GameObject dirty = Border(item, "Borde sucio", Mat("Borde sucio", "SENA/Outline", new Color32(0xFF, 0x8A, 0x1F, 0xFF)));
            GameObject clean = Border(item, "Borde limpio", Mat("Borde limpio", "SENA/Outline", new Color32(0x3C, 0xD2, 0x6E, 0xFF)));
            clean.SetActive(false);

            // Como en los otros módulos, la zona sube unos centímetros sobre el equipo: entre la tela y la carcasa
            // quedan los dedos que la sostienen, y la mano no puede atravesar el equipo para llegar más abajo.
            Vector3 zone = bounds.size + new Vector3(0.03f, RubAbove + 0.015f, 0.03f);
            Vector3 middle = bounds.center + Vector3.up * (RubAbove - 0.015f) * 0.5f;
            RubSurface surface = Rub(item.transform, "Suciedad", item.transform.InverseTransformPoint(middle),
                zone, tools, RubDistance, patches.Append(dirty).ToArray());
            AssistTarget target = surface.gameObject.AddComponent<AssistTarget>();
            Set(target, "task", task);
            Set(target, "seconds", RubSeconds);
            AssistedRub rub = surface.gameObject.AddComponent<AssistedRub>();
            Set(rub, "surface", surface);
            Set(rub, "target", target);
            return (surface, clean);
        }

        /// <summary>Contorno fijo de un color, hecho con las mismas mallas del equipo.</summary>
        private static GameObject Border(ToolItem item, string name, Material outline)
        {
            Transform border = Node(item.transform, name, Vector3.zero);
            foreach (MeshFilter source in item.GetComponentsInChildren<MeshFilter>(true)
                         .Where(f => f.GetComponentsInParent<Transform>(true).All(t => t.name != "Manchas" && !t.name.StartsWith("Borde"))).ToArray())
            {
                var copy = new GameObject(source.name);
                copy.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                copy.AddComponent<MeshRenderer>().sharedMaterials = Enumerable.Repeat(outline, source.sharedMesh.subMeshCount).ToArray();
                copy.transform.SetParent(source.transform, false);
                copy.transform.SetParent(border, true);
            }
            return border.gameObject;
        }

        /// <summary>Silueta del equipo en la repisa: solo lo recibe a él.</summary>
        private static ShelfEntry Shelved(TaskController task, Transform content, ToolItem item, Vector3 place)
        {
            Transform slot = Node(content, "Silueta " + item.DisplayName, place + Vector3.up * BoundsOf(item.transform).extents.y);
            DropZone zone = Zone(content, "Zona " + item.DisplayName, slot.localPosition, BoundsOf(item.transform).size + Vector3.one * 0.06f,
                new[] { item }, new[] { slot }, Silhouette(item, slot));
            Droppable(task, zone);
            return new ShelfEntry { item = item, place = zone };
        }
    }
}
