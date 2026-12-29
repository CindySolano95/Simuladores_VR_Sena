using System.Linq;
using Sena.EditorTools;
using Sena.Interaction;
using Sena.Runtime;
using TMPro;
using UnityEngine;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.TaskKit;
using static Sena.EditorTools.UiKit;
using Highlighter = Sena.Interaction.Highlighter;
using Object = UnityEngine.Object;

namespace Sena.Modulo.Agro.Editor
{
    /// <summary>
    /// Tarea 5 en dos paradas del despacho. En el pesaje, las tres cantinas sobre su tarima, la báscula de plataforma a la
    /// izquierda con su pantalla y «REGISTRAR», y la salida en la misma tarima. En el cierre, la mesa de lavado con lo que se
    /// usó, el contenedor rojo a la derecha, el paño en su soporte y las siluetas sobre la repisa.
    /// Todo cuelga del contenido del pesaje: el cierre es la misma tarea, solo que la persona pasa a la otra parada.
    /// </summary>
    public static partial class AgroSceneBuilder
    {
        // Desde los pies del pesaje, que están 25 cm bajo el piso: la tarima de las cantinas, la plataforma de la báscula y el piso.
        private const float CanPallet = 0.70f, ScaleTop = 0.45f, DispatchFloor = 0.27f;
        // Desde los pies del cierre: la mesa de lavado, la repisa de las siluetas y el piso.
        private const float WashTable = 0.90f, ShelfTop = 1.385f, ClosingFloor = 0.02f;
        // La boca del contenedor rojo, desde su base.
        private const float RedBinMouth = 0.62f;

        private static readonly string[] CanPoints = { "Cantina por pesar A", "Cantina por pesar B", "Cantina por pesar C" };
        // El despacho de las cantinas va a las franjas de salida del diseñador, detrás de la persona: así la salida de la tarima
        // queda libre para la siguiente.
        private static readonly Vector2[] DispatchedPlaces = { new Vector2(0.62f, -1.6f), new Vector2(0.98f, -1.6f), new Vector2(0.8f, -1.15f) };

        private static MilkDispatchTask BuildDispatch(StationStop weighingStop, StationStop closingStop)
        {
            MilkDispatchTask task = Setup<MilkDispatchTask>(weighingStop, AgroData.Task(5), out Transform weighing);
            Transform closing = Node(weighing, "Cierre", Vector3.zero);
            closing.SetPositionAndRotation(closingStop.PlayerSpot.position, closingStop.PlayerSpot.rotation);

            ToolItem[] cans = BuildWeighing(task, weighingStop, weighing, out GameObject registerCanvas);
            BuildWashing(task, closingStop, closing, registerCanvas, cans);

            Set(task, "parameters", AgroData.Parameters);
            Set(task, "closingSpots", SpotsOf(closingStop));
            Set(task, "pendingWarning", "Aún queda algo por hacer. Revisa la mesa de lavado, el contenedor y la repisa.");
            Finish(task, weighing);
            return task;
        }

        // ---------- Pesaje ----------

        private static ToolItem[] BuildWeighing(MilkDispatchTask task, StationStop stop, Transform content, out GameObject registerCanvas)
        {
            float canMass = AgroData.Parameters.dispatch.canMass;
            ToolItem[] cans = Enumerable.Range(0, CanPoints.Length).Select(i =>
            {
                string source = $"Cantina_Leche_{i}";
                ToolItem can = Element(task, content, $"Cantina {i + 1}", Spot(stop, CanPoints[i], CanPallet), null, 0f,
                    source, source + "_Asa_A", source + "_Asa_B");
                can.GetComponent<Rigidbody>().mass = canMass;
                RaiseCaption(can);
                return can;
            }).ToArray();
            float canHalf = BoundsOf(cans[0].transform).extents.y;
            Vector3 canSize = BoundsOf(cans[0].transform).size;

            // La báscula del diseñador queda donde está: la cantina se apoya sobre su plataforma.
            Vector3 onScale = Spot(stop, "Cantina en la báscula", ScaleTop) + Vector3.up * canHalf;
            DropZone scale = Zone(content, "Zona báscula", onScale, new Vector3(0.5f, canSize.y + 0.12f, 0.5f), cans,
                new[] { Node(content, "Sobre la báscula", onScale) });
            Droppable(task, scale);

            TMP_Text screen = ScaleScreen(content, Spot(stop, "Botón Registrar") + new Vector3(-0.1f, 0.19f, -0.06f));
            Vector3 button = Spot(stop, "Botón Registrar");
            // Un poco hacia la persona, para que el botón no quede dentro del cabezal de la báscula.
            button -= new Vector3(button.x, 0f, button.z).normalized * 0.07f;
            SafeButton register = RunningButton(task, "registerButton", content, "REGISTRAR", button);
            registerCanvas = register.transform.parent.gameObject;

            Vector3 exitPlace = Spot(stop, "Salida", CanPallet);
            Vector3 onExit = exitPlace + Vector3.up * canHalf;
            DropZone exit = Zone(content, "Zona salida", onExit, new Vector3(0.4f, canSize.y + 0.12f, 0.36f), cans,
                new[] { Node(content, "En la salida", onExit) });
            Highlighter exitGlow = Glow(Shape(content, "Salida", PrimitiveType.Cube, exitPlace + Vector3.up * 0.003f,
                new Vector3(0.38f, 0.004f, 0.34f), Color("Salida", "#3CD26E")));
            Droppable(task, exit, exitGlow);
            Sign(content, "Salida", exitPlace + Vector3.up * (canSize.y + 0.2f));

            Transform[] dispatched = DispatchedPlaces.Select((p, i) =>
                Node(content, $"Cantina despachada {i + 1}", new Vector3(p.x, DispatchFloor + canHalf, p.y))).ToArray();

            Set(task, "cans", cans.Select((can, i) => new MilkCan { item = can, eventId = AgroData.Id(5, $"P0{i + 1}") }).ToArray());
            Set(task, "scale", scale);
            Set(task, "scaleScreen", screen);
            Set(task, "exit", exit);
            Set(task, "dispatched", dispatched);
            return cans;
        }

        /// <summary>La pantalla de la báscula, justo sobre la del diseñador: el peso y lo que sigue.</summary>
        private static TMP_Text ScaleScreen(Transform content, Vector3 position)
        {
            float yaw = Mathf.Atan2(position.x, position.z) * Mathf.Rad2Deg;
            RectTransform canvas = Canvas(content, "Pantalla de la báscula", position, new Vector2(520, 190), new Vector3(0f, yaw, 0f), 0.0006f, false);
            Panel(canvas, "CM_pnl_etiqueta_objeto_9s", Vector2.zero, canvas.sizeDelta);
            return Label(canvas, "0,0 kg", Vector2.zero, canvas.sizeDelta - new Vector2(40f, 20f), 40, TextAlignmentOptions.Center, true, UiAtlas.Theme.darkText);
        }

        /// <summary>El nombre de una cantina se ve sobre su tapa: a la altura de siempre quedaría dentro de ella.</summary>
        private static void RaiseCaption(ToolItem item)
        {
            Transform caption = item.transform.Find("Etiqueta " + item.DisplayName);
            caption.localPosition = Vector3.up * (BoundsOf(item.transform).extents.y + 0.1f);
        }

        // ---------- Cierre ----------

        private static void BuildWashing(MilkDispatchTask task, StationStop stop, Transform content, GameObject registerCanvas, ToolItem[] cans)
        {
            ToolItem gloves = Element(task, content, "Guantes usados", Spot(stop, "Guantes usados", WashTable), null, 0f, "Guantes_Nitrilo_Usados");
            ToolItem shovel = Lying(task, content, "Palín", Spot(stop, "Mesa de lavado", WashTable), 90f,
                "Despacho_Palin_Sucio_Hoja", "Despacho_Palin_Sucio_Mango");
            ToolItem thermometer = Element(task, content, "Termómetro", Spot(stop, "Termómetro", WashTable), null, 0.18f,
                "Termometro_Sucio_Cuerpo", "Termometro_Sucio_Punta");
            // El balde sucio del diseñador queda en su lugar, entre el palín y los guantes.

            // El paño queda colgado en su soporte, donde lo dejó el diseñador.
            Transform clothNode = Copy(content, "Paño", Vector3.zero, false, 0f, Designer("Desinfeccion_Pano"));
            ToolItem cloth = Item(clothNode, "Paño");
            clothNode.localPosition = Spot(stop, "Paño");
            Pickable(task, cloth);

            (DropZone redBin, Highlighter binGlow) = RedBin(task, content, Spot(stop, "Contenedor rojo", ClosingFloor), gloves);

            // Las siluetas se sacan del equipo limpio; después se le ponen las manchas.
            float shelfDepth = Spot(stop, "Estante de siluetas").z + 0.08f;
            ShelfEntry[] equipment =
            {
                Shelved(task, content, shovel, new Vector3(-0.55f, ShelfTop, shelfDepth)),
                Shelved(task, content, thermometer, new Vector3(-0.25f, ShelfTop, shelfDepth))
            };
            (equipment[0].dirt, equipment[0].cleanBorder) = Soil(task, shovel, cloth);
            (equipment[1].dirt, equipment[1].cleanBorder) = Soil(task, thermometer, cloth);

            // «Finalizar jornada» aparece al llegar a la mesa de lavado, no mientras se pesa.
            Transform controls = Node(content, "Controles del cierre", Vector3.zero);
            RunningButton(task, "finishButton", controls, "Finalizar jornada", Spot(stop, "Botón finalizar"), registerCanvas);
            Set(task, "closingControls", controls.gameObject);

            Set(task, "residues", new[] { new WasteEntry { item = gloves, bin = redBin, eventId = AgroData.Id(5, "E02") } });
            Set(task, "bins", new[] { redBin });
            Set(task, "equipment", equipment);
            Set(task, "cleanEventId", AgroData.Id(5, "E03"));
            Set(task, "shelfEventId", AgroData.Id(5, "E04"));
            Set(task, "finishEventId", AgroData.Id(5, "E05"));

            SetHints(task,
                Hint(AgroData.Id(5, "P01"), cans[0]), Hint(AgroData.Id(5, "P02"), cans[1]), Hint(AgroData.Id(5, "P03"), cans[2]),
                Hint(AgroData.Id(5, "E02"), gloves), Hint(AgroData.Id(5, "E02"), binGlow),
                Hint(AgroData.Id(5, "E03"), cloth), Hint(AgroData.Id(5, "E04"), shovel));
        }

        /// <summary>Objeto que se toma y que va acostado de otra manera: se gira su modelo, no el nodo, para que encaje sin girar en su silueta.</summary>
        private static ToolItem Lying(TaskController task, Transform content, string display, Vector3 onSurface, float yaw, params string[] sources)
        {
            Transform node = Copy(content, display, Vector3.zero, false, 0f, Designer(sources));
            Transform model = node.Find("Modelo");
            model.localRotation = Quaternion.Euler(0f, yaw, 0f) * model.localRotation;
            model.localPosition -= node.InverseTransformPoint(BoundsOf(node).center);
            ToolItem item = Item(node, display);
            node.localPosition = onSurface + Vector3.up * (BoundsOf(node).extents.y + 0.002f);
            Pickable(task, item);
            return item;
        }

        /// <summary>
        /// El contenedor rojo de riesgo biológico, copiado al alcance con su rótulo hacia la persona y abierto. Lo que
        /// entra ya no sale.
        /// </summary>
        private static (DropZone zone, Highlighter glow) RedBin(TaskController task, Transform content, Vector3 place, params ToolItem[] waste)
        {
            const string source = "Contenedor_Riesgo_Biologico";
            Transform bin = Copy(content, "Contenedor rojo", place, true, 0f, Designer(source, source + "_Rotulo", source + "_Tapa"));
            // La copia va sin tapa: así se ve abierto. Una tapa parada taparía los paneles del pesaje, que queda detrás. La tapa
            // original se oculta con el resto del contenedor.
            Object.DestroyImmediate(bin.GetComponentsInChildren<Transform>(true).First(t => t.name == source + "_Tapa").gameObject);
            bin.localEulerAngles = new Vector3(0f, Mathf.Atan2(place.x, place.z) * Mathf.Rad2Deg, 0f);

            // La zona llega por encima de la boca: se suelta con la mano a la altura de la cintura.
            DropZone zone = Zone(content, "Zona contenedor rojo", place + Vector3.up * (RedBinMouth + 0.13f), new Vector3(0.45f, 0.4f, 0.42f),
                waste, Slots(bin, 1, 1, Vector2.zero, RedBinMouth - 0.2f), null, true);
            Highlighter glow = Glow(bin.gameObject);
            Droppable(task, zone, glow);
            return (zone, glow);
        }
    }
}
