using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sena.EditorTools;
using UnityEngine;
using static Sena.EditorTools.SceneKit;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>
    /// Ajustes de un modelo entregado para que sirva en las tareas: anclajes tomados de sus propias piezas
    /// y piezas que se usan sueltas. No agrega formas ni cambia materiales, así que el prefab no queda provisional.
    /// </summary>
    internal static class ArtFittings
    {
        // Hacia dónde apunta el eje Y del anclaje.
        private static readonly Vector3 Up = Vector3.zero;
        private static readonly Vector3 Front = new Vector3(90f, 0f, 0f);
        /// <summary>El anclaje de cada perno queda a media altura de su cabeza, donde abraza la llave.</summary>
        public const float BoltHeadMiddle = 0.007f;
        // En el motor, la cabeza de los pernos está hundida: la superficie de la tapa queda por encima de su base.
        private const float CoverAboveBolt = 0.011f;
        private const float InspectionSpread = 0.2f;

        private static readonly Dictionary<string, Action<Transform>> Fittings = new Dictionary<string, Action<Transform>>
        {
            ["motor_diesel"] = Engine
        };

        public static bool TryGet(string id, out Action<Transform> fit) => Fittings.TryGetValue(id, out fit);

        /// <summary>
        /// Motor del modelado: la tapa de válvulas, su tapón, los pernos y el empaque se quitan porque cada estación
        /// los pone como piezas sueltas; antes, sus posiciones dan los anclajes.
        /// </summary>
        private static void Engine(Transform root)
        {
            Bounds cover = PartBounds(root, "Tapa_de_válvulas_independiente");
            Anchor(root, "SLOT_TAPA_VALVULAS", new Vector3(cover.center.x, cover.min.y, cover.center.z), Up);
            Anchor(root, "SLOT_OLVIDO", new Vector3(cover.center.x, cover.max.y, cover.center.z), new Vector3(0f, 90f, 0f));
            Bolts(root, cover.center.z);

            Bounds rail = PartBounds(root, "injeccion");
            Vector3 railFront = new Vector3(rail.center.x, rail.max.y - 0.03f, rail.max.z);
            Anchor(root, "ANC_ZONA_INYECTORES", railFront, Front);
            // La válvula de prueba va sobre el tubo del riel: más abajo, la perilla del manómetro se hunde en la tapa.
            Vector3 valve = new Vector3(railFront.x, rail.max.y - 0.01f, railFront.z);
            Anchor(root, "SLOT_TAPON_SCHRADER", valve, Front);
            Anchor(root, "SLOT_ACOPLE", valve, Front);
            Anchor(root, "ANC_VFX_GOTEO", valve + Vector3.down * 0.02f, Up);
            float reach = Mathf.Min(InspectionSpread, rail.extents.x * 0.8f);
            for (int i = 0; i < 3; i++)
                Anchor(root, $"ANC_INSP_{i + 1:00}", new Vector3(rail.center.x + reach * (1 - i), rail.max.y + 0.02f, rail.max.z), Front);

            Bounds exhaust = PartBounds(root, "tubos");
            Anchor(root, "ANC_ZONA_ESCAPE", new Vector3(exhaust.center.x, exhaust.center.y, exhaust.max.z), Front);
            Anchor(root, "ANC_ZONA_POLEAS", Pulley(root), Front);

            foreach (string part in new[] { "Tapa_de_válvulas_independiente", "tapa", "Empaque_de_la_tapa_de_válvulas_" })
                Remove(Part(root, part));
            foreach (Transform bolt in BoltParts(root)) Remove(bolt);
        }

        /// <summary>Fila del frente de izquierda a derecha y luego la de atrás, como cuenta el orden de aflojado.</summary>
        private static void Bolts(Transform root, float middle)
        {
            List<Bounds> bolts = BoltParts(root).Select(b => BoundsOf(b)).ToList();
            if (bolts.Count != 8) throw new InvalidDataException($"El motor debe traer 8 pernos en la tapa y trae {bolts.Count}.");
            IEnumerable<Bounds> Row(bool front) => bolts.Where(b => b.center.z > middle == front).OrderByDescending(b => b.center.x);
            Bounds[] ordered = Row(true).Concat(Row(false)).ToArray();
            for (int i = 0; i < ordered.Length; i++)
                Anchor(root, $"SLOT_PERNO_{i + 1:00}", new Vector3(ordered[i].center.x, ordered[i].min.y + CoverAboveBolt + BoltHeadMiddle, ordered[i].center.z), Up);
        }

        /// <summary>La polea gira sobre su propio centro: queda dentro de PZ_polea_01, cuyo eje Y es el de giro.</summary>
        private const float PulleyZoneOffset = 0.14f;

        private static Vector3 Pulley(Transform root)
        {
            Transform disc = Part(root, "disco");
            Bounds bounds = BoundsOf(disc);
            Vector3 size = bounds.size;
            Vector3 axis = size.x <= size.y && size.x <= size.z ? Vector3.right : size.y <= size.z ? Vector3.up : Vector3.forward;
            Transform pivot = Node(root, "PZ_polea_01", root.InverseTransformPoint(bounds.center));
            pivot.rotation = Quaternion.FromToRotation(Vector3.up, axis);
            disc.SetParent(pivot, true);
            // La zona de peligro queda por fuera del motor y de su colisionador, frente a la polea.
            Vector3 outward = Vector3.Project(bounds.center - root.position, axis).normalized;
            return bounds.center + outward * PulleyZoneOffset;
        }

        private static IEnumerable<Transform> BoltParts(Transform root) =>
            Part(root, "pernos").GetComponentsInChildren<Renderer>(true).Select(r => r.transform).ToList();

        private static Bounds PartBounds(Transform root, string name) => BoundsOf(Part(root, name));

        private static Transform Part(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name)
            ?? throw new InvalidDataException($"El motor entregado no trae la pieza «{name}».");

        private static void Anchor(Transform root, string name, Vector3 position, Vector3 euler) =>
            Node(root, name, root.InverseTransformPoint(position), euler);

        private static void Remove(Transform part) => UnityEngine.Object.DestroyImmediate(part.gameObject);
    }
}
