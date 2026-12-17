using System;
using System.Collections.Generic;
using System.IO;
using Sena.EditorTools;
using UnityEngine;
using static Sena.EditorTools.SceneKit;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>
    /// Arma los prefabs del contrato con sus anclajes. Las recetas son lo que todavía falta por entregar;
    /// un modelo sin entregar y sin receta es una caja de su tamaño.
    /// </summary>
    internal static class GrayboxFactory
    {
        private static readonly Dictionary<string, Action<Transform>> Recipes = new Dictionary<string, Action<Transform>>
        {
            ["motor_diesel"] = Engine,
            ["manual_servicio"] = root =>
            {
                Box(root, 0f, 0.015f, 0f, 0.21f, 0.03f, 0.28f, Blue);
                Box(root, 0f, 0.0305f, 0.04f, 0.15f, 0.001f, 0.08f, Light);
            },
            // Cabezal partido y óxido: se nota al mirarlo de cerca.
            ["torquimetro_danado"] = root =>
            {
                Rod(root, 0f, 0.02f, 0.13f, 0.03f, 0.05f, Rust);
                Rod(root, 0f, 0.02f, -0.02f, 0.034f, 0.02f, Rust);
                Box(root, 0.004f, 0.022f, 0.165f, 0.036f, 0.034f, 0.004f, Dark, new Vector3(0f, 25f, 0f));
            },
            ["amoladora"] = root =>
            {
                Box(root, 0f, 0.03f, 0f, 0.2f, 0.06f, 0.2f, Dark);
                Cyl(root, 0f, 0.17f, 0f, 0.14f, 0.2f, Green, new Vector3(0f, 0f, 90f));
                foreach (float x in new[] { -0.16f, 0.16f }) Cyl(root, x, 0.17f, 0f, 0.24f, 0.04f, Metal, new Vector3(0f, 0f, 90f));
            },
            ["acople_manometro"] = root =>
            {
                Rod(root, 0f, 0.015f, 0.04f, 0.016f, 0.08f, Metal);
                Transform ring = Node(root, "PZ_rosca_seguridad", new Vector3(0f, 0.015f, 0.05f), -Along);
                Shape(ring, "Anillo", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.036f, 0.01f, 0.036f), Color(Yellow));
                for (int i = 0; i < 4; i++)
                    Shape(ring, "Moleteado", PrimitiveType.Cube, Vector3.zero, new Vector3(0.042f, 0.016f, 0.005f), Color(Dark), new Vector3(0f, i * 45f, 0f));
            },
            ["puerto_obd2"] = root =>
            {
                Box(root, 0f, 0.0125f, 0.0125f, 0.05f, 0.025f, 0.025f, Light);
                Box(root, 0f, 0.0125f, 0.027f, 0.038f, 0.014f, 0.006f, Dark);
            },
            ["pistola_aire"] = root =>
            {
                Box(root, 0f, 0.055f, -0.05f, 0.028f, 0.11f, 0.04f, Yellow, new Vector3(-12f, 0f, 0f));
                Box(root, 0f, 0.13f, -0.01f, 0.034f, 0.036f, 0.13f, Yellow);
                Rod(root, 0f, 0.13f, 0.085f, 0.012f, 0.07f, Metal);
                Box(root, 0f, 0.1f, -0.015f, 0.01f, 0.035f, 0.01f, Dark);
            },
            ["tapa_valvulas"] = root =>
            {
                Box(root, 0f, 0.006f, 0f, 0.5f, 0.012f, 0.2f, Dark);
                Box(root, 0f, 0.036f, 0f, 0.48f, 0.05f, 0.18f, Blue);
                for (int i = -2; i <= 2; i++) Box(root, i * 0.065f, 0.063f, 0f, 0.012f, 0.006f, 0.07f, Dark);
                Cyl(root, -0.19f, 0.068f, 0f, 0.05f, 0.02f, Dark);
            },
            // La junta entregada no trae la marca de desgaste.
            ["junta_tapa"] = root =>
            {
                Transform mark = Node(root, "PZ_marca_desgaste", new Vector3(-0.17f, 0.002f, 0.075f));
                Shape(mark, "Desgaste", PrimitiveType.Cube, Vector3.zero, new Vector3(0.07f, 0.004f, 0.022f), Color(Red));
            },
            ["perno_tapa"] = root =>
            {
                Cyl(root, 0f, 0.0125f, 0f, 0.01f, 0.025f, Metal);
                Cyl(root, 0f, 0.029f, 0f, 0.018f, 0.01f, Metal);
                Box(root, 0f, 0.0345f, 0f, 0.012f, 0.001f, 0.003f, Dark);
            },
            // La bandeja entregada no trae tapa. Gira sobre el borde posterior.
            ["bandeja_piezas"] = root =>
            {
                Transform hinge = Node(root, "PZ_tapa_bandeja", new Vector3(0f, 0.085f, -0.155f));
                Shape(hinge, "Tapa", PrimitiveType.Cube, new Vector3(0f, 0f, 0.155f), new Vector3(0.6f, 0.006f, 0.31f), Color(Glass));
                Shape(hinge, "Manija", PrimitiveType.Cube, new Vector3(0f, 0.008f, 0.29f), new Vector3(0.12f, 0.012f, 0.014f), Color(Dark));
            },
            // El equipo entregado hace de mango; falta la varilla que entra al escape.
            ["sonda_emisiones"] = root =>
            {
                Rod(root, 0f, 0.02f, 0.11f, 0.012f, 0.18f, Metal);
                Rod(root, 0f, 0.02f, 0.03f, 0.024f, 0.03f, Dark);
            },
            ["tubo_escape"] = root =>
            {
                Rod(root, 0f, 0.04f, 0.15f, 0.08f, 0.3f, Metal);
                Rod(root, 0f, 0.04f, 0.2995f, 0.068f, 0.002f, Dark);
                Rod(root, 0f, 0.04f, 0.03f, 0.092f, 0.03f, Rust);
            },
            ["monitor_emisiones"] = root =>
            {
                Box(root, 0f, 0.225f, 0f, 0.68f, 0.45f, 0.06f, Dark);
                Box(root, 0f, 0.225f, 0.0295f, 0.66f, 0.43f, 0.002f, Light);
            },
            ["soporte_analizador"] = root =>
            {
                Box(root, 0f, 0.03f, 0f, 0.6f, 0.06f, 0.4f, Dark);
                Cyl(root, 0f, 0.62f, 0f, 0.06f, 1.16f, Metal);
                Box(root, 0f, 1.19f, 0.08f, 0.3f, 0.02f, 0.2f, Metal);
            },
            // Respaldo, apoyo y luz de carga: el escáner queda de pie, recostado hacia atrás.
            ["base_carga_escaner"] = root =>
            {
                Box(root, 0f, 0.01f, 0f, 0.15f, 0.02f, 0.12f, Dark);
                Box(root, 0f, 0.07f, -0.045f, 0.1f, 0.12f, 0.012f, Dark, new Vector3(-20f, 0f, 0f));
                Box(root, 0f, 0.028f, 0.048f, 0.12f, 0.02f, 0.01f, Dark);
                Box(root, 0.055f, 0.021f, 0.052f, 0.012f, 0.003f, 0.008f, Green);
            },
            // El cajón sale por el frente: su nodo está en el borde del frente, a la altura del fondo.
            ["escritorio_cajon"] = root =>
            {
                Box(root, 0f, 0.735f, 0f, 1.2f, 0.03f, 0.6f, Light);
                foreach (float x in new[] { -0.585f, 0.585f }) Box(root, x, 0.36f, 0f, 0.03f, 0.72f, 0.56f, Dark);
                Box(root, 0f, 0.5f, -0.27f, 1.14f, 0.4f, 0.02f, Dark);
                foreach (float x in new[] { -0.205f, 0.205f }) Box(root, x, 0.655f, 0f, 0.02f, 0.13f, 0.56f, Dark);
                Transform drawer = Node(root, "PZ_cajon", new Vector3(0f, 0.6f, 0.3f));
                Box(drawer, 0f, 0.005f, -0.17f, 0.36f, 0.01f, 0.32f, Metal);
                Box(drawer, 0f, 0.05f, -0.33f, 0.36f, 0.09f, 0.01f, Metal);
                foreach (float x in new[] { -0.178f, 0.178f }) Box(drawer, x, 0.045f, -0.17f, 0.008f, 0.08f, 0.32f, Metal);
                Box(drawer, 0f, 0.055f, -0.005f, 0.39f, 0.12f, 0.015f, Blue);
                Box(drawer, 0f, 0.06f, 0.012f, 0.12f, 0.014f, 0.02f, Metal);
            }
        };

        private const string Dark = "#2B3036", Metal = "#B9BEC2", Light = "#E9E6DE", Blue = "#1F5FA8", Green = "#3C6E57", Yellow = "#FDC300", Rust = "#9A5B2A", Red = "#E5483D", Glass = "#A9C4D480";

        /// <summary>Gira un cilindro para que su eje siga a +Z.</summary>
        private static readonly Vector3 Along = new Vector3(90f, 0f, 0f);

        /// <summary>Crea el prefab con los modelos entregados y, si algo falta, lo completa con formas y lo marca como provisional.</summary>
        public static GameObject Create(ModelSpec spec, ArtPiece[] delivered)
        {
            Transform root = Node(null, Path.GetFileNameWithoutExtension(spec.file), Vector3.zero);
            Vector3 size = spec.placeholderSize;
            foreach (ArtPiece piece in delivered ?? Array.Empty<ArtPiece>()) ArtAdapter.Place(root, piece);
            bool hasRecipe = Recipes.TryGetValue(DieselArtContract.IdOf(spec), out Action<Transform> recipe);
            if (hasRecipe) recipe(root);
            else if (delivered == null) Box(root, 0f, size.y / 2f, 0f, size.x, size.y, size.z, Metal);
            if (hasRecipe || delivered == null) Node(root, ModelKit.PlaceholderMarker, Vector3.zero);
            foreach (AnchorSpec anchor in spec.anchors)
                if (root.Find(anchor.name) == null) Node(root, anchor.name, anchor.position, anchor.euler);
            return root.gameObject;
        }

        /// <summary>Lo que el bloque entregado no trae: poleas con correa, múltiple de escape y riel de inyección.</summary>
        private static void Engine(Transform root)
        {
            // Poleas y correa, a la izquierda de la persona.
            foreach ((float y, float size) in new[] { (0.16f, 0.18f), (0.38f, 0.13f) })
            {
                Transform pulley = Node(root, $"PZ_polea_{(y < 0.3f ? "01" : "02")}", new Vector3(0.3f, y, 0.3f), Along);
                Shape(pulley, "Disco", PrimitiveType.Cylinder, Vector3.zero, new Vector3(size, 0.02f, size), Color(Metal));
                Shape(pulley, "Radio", PrimitiveType.Cube, new Vector3(0f, 0.021f, 0f), new Vector3(size * 0.9f, 0.004f, 0.02f), Color(Dark));
                Rod(root, 0.3f, y, 0.22f, 0.03f, 0.16f, Dark);
            }
            foreach (float x in new[] { 0.236f, 0.364f }) Box(root, x, 0.27f, 0.3f, 0.012f, 0.22f, 0.02f, Dark);
            // Múltiple de escape, a la derecha.
            Rod(root, -0.3f, 0.36f, 0.28f, 0.08f, 0.12f, Rust);
            Cyl(root, -0.3f, 0.22f, 0.3f, 0.06f, 0.28f, Rust);
            // Riel de inyección, al frente, con mangueras y válvula de prueba.
            Cyl(root, 0f, 0.5f, 0.24f, 0.035f, 0.5f, Metal, new Vector3(0f, 0f, 90f));
            foreach (float x in new[] { -0.2f, 0f, 0.2f }) Cyl(root, x, 0.54f, 0.19f, 0.018f, 0.12f, Dark, new Vector3(-50f, 0f, 0f));
            Rod(root, 0f, 0.5f, 0.275f, 0.016f, 0.04f, Metal);
        }

        private static void Box(Transform root, float x, float y, float z, float width, float height, float depth, string color, Vector3 euler = default) =>
            Shape(root, "Caja", PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(width, height, depth), Color(color), euler);

        /// <summary>Cilindro vertical, salvo que se indique un giro.</summary>
        private static void Cyl(Transform root, float x, float y, float z, float diameter, float length, string color, Vector3 euler = default) =>
            Shape(root, "Cilindro", PrimitiveType.Cylinder, new Vector3(x, y, z), new Vector3(diameter, length / 2f, diameter), Color(color), euler);

        /// <summary>Cilindro a lo largo de +Z.</summary>
        private static void Rod(Transform root, float x, float y, float z, float diameter, float length, string color) =>
            Cyl(root, x, y, z, diameter, length, color, Along);

        private static Material Color(string html) => SceneKit.Color("Graybox " + html.Substring(1), html);
    }
}
