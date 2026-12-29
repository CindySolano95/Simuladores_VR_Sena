using Sena.Runtime;
using UnityEngine;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;

namespace Sena.EditorTools
{
    /// <summary>Un lugar que la tarea reserva junto a la persona, dado desde sus pies: derecha, altura y frente.</summary>
    public readonly struct StationPoint
    {
        public readonly string Name;
        public readonly WorkArea Area;
        public readonly Vector3 Place;

        public StationPoint(string name, WorkArea area, float right, float up, float forward)
        {
            (Name, Area) = (name, area);
            Place = new Vector3(right, up, forward);
        }
    }

    /// <summary>
    /// Arma las paradas de un módulo: dónde se para la persona, dónde va el panel, el piso bajo sus pies y los puntos de
    /// trabajo que revisan las pruebas de alcance. Sale del armador de Monitoreo, ya probado en el visor.
    /// </summary>
    public static class StationKit
    {
        // El panel de Bienvenida, ya probado en el visor, va a 1,45 m. A 1,20 m y con aumento de 1,5 ocupa unos 46° de la
        // vista y su letra más pequeña sigue cumpliendo la regla de lectura.
        public const float PanelDistance = 1.2f;
        public const float PanelScale = 1.5f;
        // Donde el trabajo queda justo al frente, el panel se corre a un lado para no quedar detrás ni encima de él.
        public const float BesideWork = 30f;
        private const float FloorSide = 1.2f, FloorThickness = 0.1f;

        /// <param name="feet">Los pies de la persona. Si quedan bajo el terreno, es para trabajar en el suelo sin agacharse.</param>
        /// <param name="yaw">Hacia dónde mira la persona, en grados.</param>
        /// <param name="panelYaw">Cuánto se corre el panel hacia un lado, en grados; sigue mirando a la persona.</param>
        public static StationStop Stop(Transform parent, int station, string name, string place, string purpose,
            Vector3 feet, float yaw, float panelYaw, params StationPoint[] points)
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
            foreach (StationPoint point in points)
                Set(Node(group, point.Name, point.Place).gameObject.AddComponent<WorkPoint>(), "area", (int)point.Area);
            return stop;
        }

        /// <summary>Los paneles comunes están hechos para leerse de cerca; en las paradas van más lejos y se agrandan en la misma medida.</summary>
        public static T Farther<T>(T panel) where T : Component
        {
            panel.transform.localScale = Vector3.one * PanelScale;
            return panel;
        }
    }
}
