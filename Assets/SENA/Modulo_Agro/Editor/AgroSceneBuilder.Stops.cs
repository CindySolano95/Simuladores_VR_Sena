using System.Linq;
using Sena.EditorTools;
using Sena.Runtime;
using UnityEngine;
using static Sena.EditorTools.StationKit;

namespace Sena.Modulo.Agro.Editor
{
    /// <summary>
    /// Dónde se para la persona en cada tarea de la finca y qué lugares usa. Los puntos se dan desde sus pies: derecha,
    /// altura y frente, y caen sobre las piezas del diseñador (la mesa de la bodega, las zonas del lote, la báscula...).
    /// </summary>
    public static partial class AgroSceneBuilder
    {
        // El hoyo está en el suelo del lote: con los pies 80 cm más abajo queda a la altura de las manos y no hay que agacharse.
        private const float PlantingFeet = -0.8f;
        // La cantina sobre la báscula queda a 0,65 m del suelo: así llega a 0,9 m de los pies.
        private const float WeighingFeet = -0.25f;
        // El tablero de la bomba está a 0,75 m: 10 cm más abajo, el cepillo y la boquilla quedan a 0,86 m.
        private const float PumpFeet = -0.1f;
        // Hacia el lado contrario del trabajo, para no tapar la mesa ni la pared del despacho, ni quedar detrás de las cantinas.
        private const float PanelAside = -95f;
        // En la mesa de la bomba, más a la derecha que de costumbre: la palanca de la bomba tapa el panel a 30°.
        private const float PanelPastPump = 55f;
        // En el estante del lote el panel va a la izquierda: a la derecha está la tabla con las herramientas.
        private const float StoreAside = -45f;
        // Junto al ternero se trabaja agachado: con los pies 50 cm más abajo, la base de la cola queda a la altura de las manos.
        private const float CalfFeet = -0.5f;
        // Frente al comedero, 45 cm más abajo: los restos quedan a 0,87 m y las cajas de los lados a 0,85 m.
        private const float FeederFeet = -0.45f;
        // El panel del ternero bien a la derecha, sobre las cajas del comedero, lejos de la planilla y del bulto. El del
        // comedero, casi de lado a la izquierda: de frente, a 1,05 m, está la cerca norte.
        private const float CalfPanel = 60f, FeederPanel = -75f;

        private static StationStop[] BuildStops(Transform parent) => new[]
        {
            Stop(parent, 1, "T1 Alistamiento", "Bodega", "Aquí te pones la protección y alistas en la maleta lo que necesitas para el trabajo de campo.",
                new Vector3(2.6f, 0f, KitFeet), 0f, 0f, KitPoints()
                    .Append(new StationPoint("Maleta", WorkArea.Support, 0.66f, 0.95f, 0.55f))
                    .Append(new StationPoint("Barreno", WorkArea.Support, 0.5f, 0.92f, 0.15f))
                    .Append(new StationPoint("Botón cerrar maleta", WorkArea.Pointed, 0.7f, 1.6f, 0.55f)).ToArray()),

            Stop(parent, 2, "T2 Elegir zona", "Lote de café", "Aquí eliges dónde sembrar la plántula: en suelo pedregoso, encharcado o suelto.",
                // Frente a la zona encharcada, la del medio: los anillos caen en el centro de cada zona y los de los lados
                // quedan a la misma distancia, así ninguno se ve más a mano que otro.
                new Vector3(18f, 0f, 3f), 90f, 0f,
                new StationPoint("Anillo zona pedregosa", WorkArea.Pointed, 2.8f, 0.05f, 2.5f),
                new StationPoint("Anillo zona encharcada", WorkArea.Pointed, 0f, 0.05f, 2.5f),
                new StationPoint("Anillo zona suelta", WorkArea.Pointed, -2.8f, 0.05f, 2.5f),
                new StationPoint("Guantes", WorkArea.Support, 0.45f, 0.85f, 0.35f)),

            Stop(parent, 2, "T2 Siembra", "Suelo suelto", "Aquí abres el hoyo con el barreno y siembras la plántula. No tienes que agacharte.",
                new Vector3(19.65f, PlantingFeet, 5.8f), 90f, BesideWork,
                new StationPoint("Hoyo", WorkArea.Main, 0f, 0.82f, 0.5f),
                new StationPoint("Mango al empezar", WorkArea.Main, 0f, 1.46f, 0.5f),
                new StationPoint("Cinta", WorkArea.Support, -0.3f, 0.82f, 0.3f),
                new StationPoint("Estaca", WorkArea.Support, 0.45f, 0.82f, 0.3f),
                new StationPoint("Barreno", WorkArea.Support, -0.5f, 0.82f, 0.55f),
                new StationPoint("Plántula", WorkArea.Support, 0.42f, 0.82f, 0.62f),
                new StationPoint("Tierra para tapar", WorkArea.Support, 0.1f, 0.82f, 0.68f),
                new StationPoint("Guantes en el suelo suelto", WorkArea.Support, -0.25f, 0.82f, 0.75f),
                new StationPoint("Tabla de reposición", WorkArea.Support, 0.75f, 0.82f, 0.25f),
                new StationPoint("Lectura de la cinta", WorkArea.Pointed, 0.25f, 1.05f, 0.55f),
                new StationPoint("Planilla", WorkArea.Pointed, 0.5f, 1.3f, 0.75f)),

            Stop(parent, 2, "T2 Guardar", "Estante del lote", "Aquí limpias las herramientas y las guardas en el estante.",
                new Vector3(17.45f, 0f, 3.8f), 0f, StoreAside,
                new StationPoint("Estante arriba", WorkArea.Support, 0f, 1.05f, 0.6f),
                new StationPoint("Trapo", WorkArea.Support, 0.225f, 0.875f, 0.54f),
                new StationPoint("Tabla de apoyo", WorkArea.Support, -0.7f, 0.85f, 0.2f)),

            Stop(parent, 3, "T3 Corral", "Corral de levante", "Aquí revisas a los terneros y señalas lo que pone en riesgo su bienestar.",
                new Vector3(2.65f, 0f, 10.05f), 0f, 0f,
                new StationPoint("Ternero echado", WorkArea.Pointed, -1.37f, 0.23f, 2.55f),
                new StationPoint("Ternero activo", WorkArea.Pointed, 0.54f, 0.49f, 2.05f),
                new StationPoint("Tercer ternero", WorkArea.Pointed, 1.91f, 0.42f, 3.04f),
                new StationPoint("Peligro objeto cortante", WorkArea.Pointed, 0.65f, 0.05f, 0.85f),
                new StationPoint("Peligro zona resbalosa", WorkArea.Pointed, -0.55f, 0.05f, 1.25f),
                new StationPoint("Comedero", WorkArea.Pointed, -0.25f, 0.55f, 3.55f),
                // Los dos lados del acercamiento al ternero echado: al costado, a la altura del hombro, y detrás.
                new StationPoint("Costado del ternero", WorkArea.Pointed, -1.3f, 0.02f, 1.63f),
                new StationPoint("Detrás del ternero", WorkArea.Pointed, -0.32f, 0.02f, 2.89f)),

            Stop(parent, 3, "T3 Ternero", "Ternero echado", "Aquí le tomas la temperatura al ternero y registras lo que observas. No tienes que agacharte.",
                // Al costado del ternero, mirando hacia la base de la cola.
                new Vector3(1.787f, CalfFeet, 11.948f), -20f, CalfPanel,
                new StationPoint("Base de la cola", WorkArea.Main, 0.22f, 0.84f, 0.55f),
                new StationPoint("Guantes", WorkArea.Support, 0.42f, 0.85f, 0.22f),
                new StationPoint("Termómetro", WorkArea.Support, 0.5f, 0.85f, 0.42f),
                new StationPoint("Planilla", WorkArea.Pointed, -0.55f, 1.2f, 0.8f)),

            Stop(parent, 3, "T3 Comedero", "Comedero", "Aquí vacías el comedero, pesas la ración y guardas el termómetro.",
                new Vector3(2.45f, FeederFeet, 12.95f), 0f, FeederPanel,
                new StationPoint("Alimento viejo", WorkArea.Main, -0.05f, 0.87f, 0.65f),
                new StationPoint("Bulto", WorkArea.Support, -0.66f, 0.85f, 0.28f),
                new StationPoint("Palín", WorkArea.Support, -0.38f, 0.85f, 0.26f),
                new StationPoint("Báscula", WorkArea.Support, 0.36f, 0.85f, 0.28f),
                new StationPoint("Termómetro sucio", WorkArea.Support, 0.57f, 0.85f, 0.3f),
                new StationPoint("Balde", WorkArea.Support, 0.8f, 0.85f, 0.28f)),

            Stop(parent, 4, "T4 Verificar bomba", "Surco de fríjol", "Aquí revisas la bomba de espalda antes de aplicar y limpias la boquilla si se tapa.",
                new Vector3(17.6f, PumpFeet, 20.15f), 0f, PanelPastPump,
                new StationPoint("Bomba", WorkArea.Main, 0f, 1.16f, 0.7f),
                new StationPoint("Cepillo", WorkArea.Support, -0.3f, 0.86f, 0.5f),
                new StationPoint("Boquilla de repuesto", WorkArea.Support, 0.3f, 0.86f, 0.5f)),

            Stop(parent, 4, "T4 Aplicación", "Surco de fríjol", "Aquí aplicas sobre el surco, con la boquilla baja y sin salirte de él.",
                new Vector3(17.6f, 0f, 22.4f), 90f, 0f,
                new StationPoint("Boquilla sobre el surco", WorkArea.Main, 0f, 1f, 0.7f),
                new StationPoint("Prueba fuera del surco", WorkArea.Support, -0.5f, 0.9f, 0.4f),
                new StationPoint("Lanza", WorkArea.Support, 0.35f, 1f, 0.3f)),

            Stop(parent, 5, "T5 Pesaje", "Despacho", "Aquí pesas las cantinas de leche y registras cada peso.",
                new Vector3(10.75f, WeighingFeet, 2.2f), 0f, PanelAside,
                new StationPoint("Cantina por pesar A", WorkArea.Support, 0.3f, 1.17f, 0.35f),
                new StationPoint("Cantina por pesar B", WorkArea.Main, 0.25f, 1.17f, 0.72f),
                new StationPoint("Cantina por pesar C", WorkArea.Support, 0.62f, 1.17f, 0.68f),
                new StationPoint("Salida", WorkArea.Support, 0.75f, 1.17f, 0.32f),
                new StationPoint("Cantina en la báscula", WorkArea.Support, -0.57f, 0.9f, 0.38f),
                new StationPoint("Botón Registrar", WorkArea.Support, -0.48f, 1.29f, 0.65f)),

            Stop(parent, 5, "T5 Cierre", "Despacho", "Aquí lavas y desinfectas lo que usaste y lo dejas en su lugar.",
                new Vector3(9.85f, 0f, 2.7f), 0f, PanelAside,
                new StationPoint("Mesa de lavado", WorkArea.Support, -0.35f, 0.93f, 0.3f),
                new StationPoint("Mesa de lavado, al fondo", WorkArea.Support, -0.75f, 0.93f, 0.4f),
                new StationPoint("Termómetro", WorkArea.Support, -0.58f, 0.93f, 0.18f),
                new StationPoint("Guantes usados", WorkArea.Support, -0.78f, 0.93f, 0.4f),
                new StationPoint("Contenedor rojo", WorkArea.Support, 0.65f, 0.85f, 0.3f),
                new StationPoint("Botón finalizar", WorkArea.Pointed, 0.45f, 1.6f, 0.6f),
                new StationPoint("Estante de siluetas", WorkArea.Support, -0.45f, 1.42f, 0.6f),
                new StationPoint("Atomizador", WorkArea.Support, 0.1f, 1.4f, 0.77f),
                new StationPoint("Paño", WorkArea.Support, 0.3f, 1.32f, 0.8f))
        };

        // A 20 cm del borde de la mesa: así la fila de atrás, la de lo grande, queda al alcance sentado.
        private const float KitFeet = 1.75f;

        /// <summary>
        /// Los lugares de la mesa de la bodega: adelante cinco para lo pequeño y atrás cuatro, más separados, para lo grande.
        /// Los del centro quedan al frente de la mirada.
        /// </summary>
        private static StationPoint[] KitPoints()
        {
            (float right, float forward, WorkArea area)[] places =
            {
                (-0.64f, 0.36f, WorkArea.Support), (-0.42f, 0.36f, WorkArea.Support), (-0.2f, 0.36f, WorkArea.Main),
                (0.02f, 0.36f, WorkArea.Main), (0.24f, 0.36f, WorkArea.Support),
                (-0.56f, 0.68f, WorkArea.Support), (-0.3f, 0.68f, WorkArea.Main), (-0.03f, 0.68f, WorkArea.Main),
                (0.24f, 0.68f, WorkArea.Main)
            };
            return places.Select((p, i) => new StationPoint($"Elemento {i + 1}", p.area, p.right, 0.9f, p.forward)).ToArray();
        }
    }
}
