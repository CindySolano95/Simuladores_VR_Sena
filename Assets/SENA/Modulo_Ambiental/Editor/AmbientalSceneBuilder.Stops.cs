using Sena.Runtime;
using System.Linq;
using UnityEngine;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;

namespace Sena.Modulo.Ambiental.Editor
{
    /// <summary>
    /// Dónde se para la persona en cada tarea y qué lugares usa. Los puntos se dan desde sus pies: derecha, altura y frente.
    /// En el río y en el suelo el piso de la persona queda más abajo que el terreno, para trabajar sin agacharse.
    /// </summary>
    public static partial class AmbientalSceneBuilder
    {
        // El panel de Bienvenida, ya probado en el visor, va a 1,45 m. Aquí, a 1,20 m y con el mismo aumento, ocupa unos 46°
        // de la vista y su letra más pequeña sigue cumpliendo la regla de lectura del plan.
        private const float PanelDistance = 1.2f;
        public const float PanelScale = 1.5f;
        // Donde el trabajo queda justo al frente, el panel se corre a la derecha para no quedar detrás ni encima de él.
        private const float BesideWork = 30f;
        private const float FloorSide = 1.2f, FloorThickness = 0.1f;

        // El agua está en -0,60: queda a 0,90 m de los pies y el frasco sumergido, a 0,80 m.
        private const float RiverFeet = -1.5f;
        // El barreno mide 1 m y baja 20 cm: el mango empieza cerca de los ojos y termina a la altura del pecho.
        private const float SoilFeet = -0.5f;

        private readonly struct Point
        {
            public readonly string Name;
            public readonly WorkArea Area;
            public readonly Vector3 Place;

            public Point(string name, WorkArea area, float right, float up, float forward)
            {
                (Name, Area) = (name, area);
                Place = new Vector3(right, up, forward);
            }
        }

        private static StationStop[] BuildStops(Transform parent) => new[]
        {
            Stop(parent, 1, "T1 Alistamiento", "Laboratorio", "Aquí eliges lo que necesitas para la salida de campo y lo guardas en la maleta.",
                new Vector3(3.42f, 0f, 1.95f), 0f, KitPoints()
                    .Append(new Point("Maleta", WorkArea.Support, 0.66f, 0.95f, 0.5f))
                    .Append(new Point("Botón cerrar maleta", WorkArea.Pointed, 0.7f, 1.6f, 0.55f)).ToArray()),

            Stop(parent, 2, "T2 Elegir orilla", "Orilla del río", "Aquí eliges el lugar más seguro para acercarte al agua: plano, rocoso o lodoso.",
                new Vector3(10f, 0f, 22f), 0f,
                new Point("Anillo zona plana", WorkArea.Pointed, -2.4f, 0.05f, 2.7f),
                new Point("Anillo zona rocosa", WorkArea.Pointed, 0f, 0.05f, 2f),
                new Point("Anillo zona lodosa", WorkArea.Pointed, 2.5f, 0.05f, 2.7f)),

            Stop(parent, 2, "T2 Muestra de agua", "Junto al agua", "Aquí llenas el frasco, mides la temperatura y registras la muestra. No tienes que agacharte.",
                new Vector3(7.6f, RiverFeet, 26.4f), 0f,
                new Point("Superficie del agua", WorkArea.Main, 0f, 0.9f, 0.5f),
                new Point("Frasco bajo el agua", WorkArea.Main, 0f, 0.8f, 0.5f),
                new Point("Planilla", WorkArea.Main, 0.15f, 1.1f, 0.5f),
                new Point("Soporte del frasco", WorkArea.Main, -0.2f, 1f, 0.45f),
                new Point("Multiparámetro", WorkArea.Support, -0.42f, 1f, 0.62f),
                new Point("Guantes y frasco", WorkArea.Support, -0.55f, 1f, 0.3f),
                new Point("Mesa de reposición", WorkArea.Support, 0.5f, 1f, 0.5f),
                new Point("Nevera", WorkArea.Support, 0.62f, 1f, 0.22f)),

            Stop(parent, 3, "T3 Elegir terreno", "Terreno abierto", "Aquí eliges dónde perforar: en suelo blando o en suelo rocoso.",
                new Vector3(-19.4f, 0f, 6f), 270f,
                new Point("Anillo suelo blando", WorkArea.Pointed, 1.5f, 0.05f, 1.7f),
                new Point("Anillo suelo rocoso", WorkArea.Pointed, -1.7f, 0.05f, 1.7f)),

            Stop(parent, 3, "T3 Suelo blando", "Suelo blando", "Aquí retiras las hojas, giras el barreno y guardas la tierra en la bolsa.",
                new Vector3(-21.5f, SoilFeet, 7.5f), 270f, SoilPoints()
                    .Append(new Point("Hojarasca", WorkArea.Main, 0f, 0.8f, 0.5f))
                    .Append(new Point("Bolsa", WorkArea.Support, 0.5f, 1f, 0.4f))
                    .Append(new Point("Etiquetado rápido", WorkArea.Support, 0.55f, 1.25f, 0.5f)).ToArray()),

            Stop(parent, 3, "T3 Suelo rocoso", "Suelo rocoso", "Si el barreno golpea roca, lo sientes en la mano y cambias de sitio.",
                new Vector3(-21.1f, SoilFeet, 4.5f), 270f, SoilPoints()),

            Stop(parent, 4, "T4 Medicion de ruido", "Zona industrial", "Aquí mides el ruido de la fábrica y pausas si algo ajeno interfiere.",
                new Vector3(40f, 0f, -4.5f), 180f, BesideWork,
                new Point("Pantalla del sonómetro", WorkArea.Main, 0f, ScreenHeight, 0.67f),
                new Point("Botones del sonómetro", WorkArea.Main, 0f, KeysHeight, 0.67f)),

            Stop(parent, 5, "T5 Residuos y cierre", "Laboratorio", "Aquí separas los residuos, limpias los equipos y los guardas en su lugar.",
                new Vector3(6.85f, 0f, 4.15f), 60f,
                new Point("Caneca blanca", WorkArea.Support, -0.68f, 0.85f, 0.22f),
                new Point("Caneca verde", WorkArea.Support, -0.5f, 0.85f, 0.5f),
                new Point("Caneca negra", WorkArea.Support, -0.19f, 0.85f, 0.72f),
                new Point("Residuo 1", WorkArea.Main, 0.1f, 0.95f, 0.42f),
                new Point("Residuo 2", WorkArea.Main, 0.24f, 0.95f, 0.45f),
                new Point("Residuo 3", WorkArea.Main, 0.12f, 0.95f, 0.6f),
                new Point("Residuo 4", WorkArea.Main, 0.28f, 0.95f, 0.6f),
                new Point("Equipo por limpiar", WorkArea.Support, 0.5f, 0.95f, 0.42f),
                new Point("Estante de siluetas", WorkArea.Support, 0.66f, 1.37f, 0.25f),
                new Point("Botón finalizar", WorkArea.Pointed, 0.55f, 1.4f, 0.6f))
        };

        /// <summary>Diez elementos en dos filas; los de los extremos se ven girando un poco la cabeza.</summary>
        private static Point[] KitPoints()
        {
            float[] columns = { -0.62f, -0.4f, -0.18f, 0.04f, 0.26f }, rows = { 0.42f, 0.62f };
            return rows.SelectMany((row, r) => columns.Select((column, c) =>
                new Point($"Elemento {r * columns.Length + c + 1}", IsAhead(r, c) ? WorkArea.Main : WorkArea.Support, column, 0.95f, row))).ToArray();
        }

        private static bool IsAhead(int row, int column) => column == 2 || column == 3 || (column == 4 && row == 1);

        private static Point[] SoilPoints() => new[]
        {
            new Point("Mango al empezar", WorkArea.Main, 0f, 1.46f, 0.5f),
            new Point("Mango al llegar a 20 cm", WorkArea.Main, 0f, 1.26f, 0.5f),
            new Point("Barreno guardado", WorkArea.Support, -0.6f, 1.1f, 0.2f)
        };

        private static StationStop Stop(Transform parent, int station, string name, string place, string purpose, Vector3 feet, float yaw, params Point[] points) =>
            Stop(parent, station, name, place, purpose, feet, yaw, 0f, points);

        /// <param name="panelYaw">Cuánto se corre el panel hacia un lado, en grados; sigue mirando a la persona.</param>
        private static StationStop Stop(Transform parent, int station, string name, string place, string purpose, Vector3 feet, float yaw, float panelYaw, params Point[] points)
        {
            Transform node = Node(parent, name, feet, new Vector3(0f, yaw, 0f));
            StationStop stop = node.gameObject.AddComponent<StationStop>();
            Set(stop, "station", station);
            Set(stop, "place", place);
            Set(stop, "purpose", purpose);
            Set(stop, "playerSpot", Node(node, "Persona", Vector3.zero));
            Quaternion aside = Quaternion.Euler(0f, panelYaw, 0f);
            Set(stop, "panelSpot", Node(node, "Panel", aside * Vector3.forward * PanelDistance, aside.eulerAngles));

            BoxCollider floor = Node(node, "Piso", Vector3.down * (FloorThickness / 2f)).gameObject.AddComponent<BoxCollider>();
            floor.size = new Vector3(FloorSide, FloorThickness, FloorSide);

            Transform group = Node(node, "Puntos de trabajo", Vector3.zero);
            foreach (Point point in points)
                Set(Node(group, point.Name, point.Place).gameObject.AddComponent<WorkPoint>(), "area", (int)point.Area);
            return stop;
        }
    }
}
