using System;
using System.Collections.Generic;
using System.IO;
using Sena.EditorTools;
using UnityEngine;
using static Sena.EditorTools.SceneKit;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>
    /// Modelos provisionales hechos con formas simples, al tamaño del contrato y con sus anclajes.
    /// Los que no tienen una forma propia son una caja.
    /// </summary>
    internal static class GrayboxFactory
    {
        private static readonly Dictionary<string, Action<Transform>> Recipes = new Dictionary<string, Action<Transform>>
        {
            ["motor_diesel"] = Engine,
            ["carro_herramientas"] = root =>
            {
                foreach (float y in new[] { 0.15f, 0.48f, 0.83f }) Box(root, 0f, y, 0f, 0.75f, 0.04f, 0.45f, Red);
                Posts(root, 0.71f, 0.83f, 0.41f, Dark);
            },
            ["manual_servicio"] = root =>
            {
                Box(root, 0f, 0.015f, 0f, 0.21f, 0.03f, 0.28f, Blue);
                Box(root, 0f, 0.0305f, 0.04f, 0.15f, 0.001f, 0.08f, Light);
            },
            ["escaner_obd2"] = root =>
            {
                Box(root, 0f, 0.02f, 0f, 0.12f, 0.04f, 0.22f, Dark);
                Box(root, 0f, 0.0405f, -0.06f, 0.06f, 0.001f, 0.04f, Yellow);
            },
            ["mesa_taller"] = root => Table(root, 1.6f, 0.9f, 0.8f),
            ["banco_trabajo"] = root => Table(root, 1.6f, 0.9f, 0.6f),
            ["torquimetro_danado"] = root =>
            {
                Rod(root, 0f, 0.025f, -0.13f, 0.035f, 0.18f, Red);
                Rod(root, 0f, 0.025f, 0.05f, 0.016f, 0.2f, Metal);
                Cyl(root, 0f, 0.025f, 0.19f, 0.05f, 0.04f, Metal);
                // Cabezal partido y óxido: se nota al mirarlo de cerca.
                Box(root, 0.012f, 0.034f, 0.12f, 0.03f, 0.012f, 0.05f, Rust);
                Box(root, 0f, 0.046f, 0.19f, 0.052f, 0.006f, 0.008f, Dark);
            },
            ["calibrador_galgas"] = root =>
            {
                Box(root, 0f, 0.01f, -0.015f, 0.03f, 0.02f, 0.08f, Metal);
                for (int i = -1; i <= 1; i++) Box(root, i * 0.009f, 0.01f + i * 0.005f, 0.035f, 0.008f, 0.002f, 0.04f, Light);
            },
            ["overol"] = root =>
            {
                Box(root, 0f, 0.05f, 0.02f, 0.22f, 0.1f, 0.26f, Blue);
                foreach (float x in new[] { -0.143f, 0.143f }) Box(root, x, 0.035f, 0.07f, 0.064f, 0.07f, 0.16f, Blue);
                Box(root, 0f, 0.101f, 0.02f, 0.22f, 0.002f, 0.03f, Yellow);
            },
            ["gafas_seguridad"] = root =>
            {
                foreach (float x in new[] { -0.037f, 0.037f }) Box(root, x, 0.025f, 0.075f, 0.066f, 0.045f, 0.012f, Glass);
                foreach (float x in new[] { -0.072f, 0.072f }) Box(root, x, 0.035f, 0f, 0.005f, 0.012f, 0.16f, Dark);
            },
            ["guantes_nitrilo"] = root =>
            {
                foreach (float x in new[] { -0.032f, 0.032f })
                {
                    Box(root, x, 0.014f, -0.03f, 0.052f, 0.026f, 0.17f, Purple);
                    for (int i = -1; i <= 1; i++) Box(root, x + i * 0.017f, 0.013f, 0.09f, 0.013f, 0.02f, 0.07f, Purple);
                }
            },
            ["limpiador_frenos"] = root =>
            {
                Cyl(root, 0f, 0.1f, 0f, 0.07f, 0.2f, Red);
                Cyl(root, 0f, 0.22f, 0f, 0.035f, 0.05f, Light);
                Box(root, 0f, 0.11f, 0.034f, 0.04f, 0.06f, 0.004f, Yellow);
            },
            ["juego_llaves_mm"] = root =>
            {
                Box(root, 0f, 0.008f, 0f, 0.3f, 0.016f, 0.2f, Dark);
                for (int i = 0; i < 6; i++) Box(root, -0.12f + i * 0.048f, 0.021f, 0f, 0.016f, 0.01f, 0.17f - i * 0.018f, Metal);
            },
            ["botas_seguridad"] = root =>
            {
                foreach (float x in new[] { -0.08f, 0.08f })
                {
                    Box(root, x, 0.05f, 0.02f, 0.11f, 0.1f, 0.26f, Brown);
                    Box(root, x, 0.19f, -0.06f, 0.1f, 0.2f, 0.12f, Brown);
                    Box(root, x, 0.01f, 0.02f, 0.12f, 0.02f, 0.28f, Dark);
                }
            },
            ["reloj_pulsera"] = root =>
            {
                Cyl(root, 0f, 0.006f, 0f, 0.04f, 0.012f, Metal);
                Cyl(root, 0f, 0.0125f, 0f, 0.032f, 0.001f, Light);
                foreach (float z in new[] { -0.03f, 0.03f }) Box(root, 0f, 0.004f, z, 0.02f, 0.005f, 0.035f, Brown);
            },
            ["anillo"] = root => Cyl(root, 0f, 0.003f, 0f, 0.022f, 0.006f, Yellow),
            ["bandeja_personal"] = root => Tray(root, 0.25f, 0.04f, 0.18f, Blue),
            ["estante_inflamables"] = root =>
            {
                Shelf(root, 0.6f, 1f, 0.35f, Yellow, 0.03f, 0.35f, 0.7f, 0.98f);
            },
            ["amoladora"] = root =>
            {
                Box(root, 0f, 0.03f, 0f, 0.2f, 0.06f, 0.2f, Dark);
                Cyl(root, 0f, 0.17f, 0f, 0.14f, 0.2f, Green, new Vector3(0f, 0f, 90f));
                foreach (float x in new[] { -0.16f, 0.16f }) Cyl(root, x, 0.17f, 0f, 0.24f, 0.04f, Metal, new Vector3(0f, 0f, 90f));
            },
            ["banco_pruebas"] = root => Table(root, 1.2f, 0.7f, 0.8f),
            ["tapon_schrader"] = root => Cyl(root, 0f, 0.0075f, 0f, 0.022f, 0.02f, Dark),
            ["manometro_combustible"] = root =>
            {
                Cyl(root, 0f, 0.04f, 0f, 0.08f, 0.05f, Dark, Along);
                Cyl(root, 0f, 0.04f, -0.0255f, 0.07f, 0.002f, Light, Along);
                Box(root, 0.008f, 0.047f, -0.027f, 0.003f, 0.028f, 0.001f, Red, new Vector3(0f, 0f, -40f));
            },
            ["acople_manometro"] = root =>
            {
                Rod(root, 0f, 0.015f, 0.04f, 0.016f, 0.08f, Metal);
                Transform ring = Node(root, "PZ_rosca_seguridad", new Vector3(0f, 0.015f, 0.05f), -Along);
                Shape(ring, "Anillo", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.036f, 0.01f, 0.036f), Color(Yellow));
                for (int i = 0; i < 4; i++)
                    Shape(ring, "Moleteado", PrimitiveType.Cube, Vector3.zero, new Vector3(0.042f, 0.016f, 0.005f), Color(Dark), new Vector3(0f, i * 45f, 0f));
            },
            ["conector_obd2"] = root =>
            {
                Box(root, 0f, 0.01f, 0.025f, 0.045f, 0.02f, 0.05f, Dark);
                Box(root, 0f, 0.01f, 0.055f, 0.036f, 0.012f, 0.01f, Blue);
            },
            ["puerto_obd2"] = root =>
            {
                Box(root, 0f, 0.0125f, 0.0125f, 0.05f, 0.025f, 0.025f, Light);
                Box(root, 0f, 0.0125f, 0.027f, 0.038f, 0.014f, 0.006f, Dark);
            },
            ["estante_limpieza"] = root => Shelf(root, 0.8f, 1.2f, 0.4f, Light, 0.03f, 0.5f, 0.99f),

            ["piso_bahia"] = root =>
            {
                Box(root, 0f, 0.005f, 0f, 8f, 0.01f, 8f, Floor);
                foreach (float x in new[] { -1.9f, 1.9f }) Box(root, x, 0.011f, 0f, 0.1f, 0.002f, 8f, Yellow);
            },
            ["nave"] = root =>
            {
                Box(root, 0f, 1.6f, -4f, 8f, 3.2f, 0.1f, Wall);
                Box(root, 0f, 1.6f, 4f, 8f, 3.2f, 0.1f, Wall);
                foreach (float x in new[] { -4f, 4f }) Box(root, x, 1.6f, 0f, 0.1f, 3.2f, 8f, Wall);
                Box(root, 0f, 3.2f, 0f, 8f, 0.05f, 8f, Light);
                Box(root, 0f, 0.5f, -3.94f, 8f, 1f, 0.02f, Green);
            },
            ["vehiculo_diesel"] = root =>
            {
                Box(root, 0f, 0.95f, -0.5f, 1.9f, 1f, 3.2f, Light);
                Box(root, 0f, 1.1f, 1.6f, 1.9f, 1.5f, 1.1f, Blue);
                Box(root, 0f, 1.5f, 2.16f, 1.6f, 0.6f, 0.02f, Glass);
                foreach (float x in new[] { -0.85f, 0.85f })
                    foreach (float z in new[] { -1.4f, 1.5f }) Cyl(root, x, 0.4f, z, 0.8f, 0.26f, Dark, new Vector3(0f, 0f, 90f));
            },
            ["estanteria"] = root =>
            {
                Shelf(root, 1.4f, 1.9f, 0.45f, Blue, 0.1f, 0.7f, 1.3f, 1.88f);
                for (int i = 0; i < 6; i++) Box(root, -0.45f + i % 3 * 0.45f, 0.84f + i / 3 * 0.6f, 0f, 0.32f, 0.24f, 0.3f, i % 2 == 0 ? Brown : Dark);
            },
            ["panel_herramientas"] = root =>
            {
                Box(root, 0f, 0.5f, 0f, 1.8f, 1f, 0.04f, Green);
                for (int i = 0; i < 8; i++) Box(root, -0.7f + i * 0.2f, 0.55f, 0.03f, 0.03f, 0.5f - i % 3 * 0.1f, 0.015f, Metal);
            },
            ["compresor"] = root =>
            {
                Cyl(root, 0f, 0.3f, 0f, 0.4f, 0.9f, Red, new Vector3(0f, 0f, 90f));
                Box(root, 0f, 0.62f, 0f, 0.4f, 0.3f, 0.3f, Dark);
            },
            ["extintor"] = root =>
            {
                Cyl(root, 0f, 0.22f, 0f, 0.16f, 0.44f, Red);
                Cyl(root, 0f, 0.49f, 0f, 0.05f, 0.1f, Dark);
            }
        };

        private const string Dark = "#2B3036", Metal = "#B9BEC2", Light = "#E9E6DE", Red = "#B3261E", Blue = "#1F5FA8", Green = "#3C6E57",
            Yellow = "#FDC300", Brown = "#7A5A3C", Purple = "#6A4FA3", Rust = "#9A5B2A", Glass = "#A9D6E5A0", Floor = "#8E9499", Wall = "#D5DADD";

        /// <summary>Gira un cilindro para que su eje siga a +Z.</summary>
        private static readonly Vector3 Along = new Vector3(90f, 0f, 0f);

        public static GameObject Create(ModelSpec spec)
        {
            string name = Path.GetFileNameWithoutExtension(spec.file);
            Transform root = Node(null, name, Vector3.zero);
            Node(root, ModelKit.PlaceholderMarker, Vector3.zero);
            Vector3 size = spec.placeholderSize;
            if (Recipes.TryGetValue(name.Substring("MOT_".Length), out Action<Transform> recipe)) recipe(root);
            else Box(root, 0f, size.y / 2f, 0f, size.x, size.y, size.z, Metal);
            foreach (AnchorSpec anchor in spec.anchors)
                if (root.Find(anchor.name) == null) Node(root, anchor.name, anchor.position, anchor.euler);
            return root.gameObject;
        }

        private static void Engine(Transform root)
        {
            Box(root, 0f, 0.26f, 0f, 0.62f, 0.44f, 0.5f, Green);
            Box(root, 0f, 0.04f, 0f, 0.56f, 0.08f, 0.44f, Dark);
            Box(root, 0f, 0.57f, 0f, 0.6f, 0.18f, 0.34f, Metal);
            Box(root, 0f, 0.7f, 0f, 0.55f, 0.08f, 0.22f, Dark);
            // Poleas y correa, a la izquierda de la persona.
            foreach ((float y, float size) in new[] { (0.22f, 0.2f), (0.45f, 0.14f) })
            {
                Transform pulley = Node(root, $"PZ_polea_{(y < 0.3f ? "01" : "02")}", new Vector3(0.3f, y, 0.3f), Along);
                Shape(pulley, "Disco", PrimitiveType.Cylinder, Vector3.zero, new Vector3(size, 0.02f, size), Color(Metal));
                Shape(pulley, "Radio", PrimitiveType.Cube, new Vector3(0f, 0.021f, 0f), new Vector3(size * 0.9f, 0.004f, 0.02f), Color(Dark));
            }
            foreach (float x in new[] { 0.235f, 0.365f }) Box(root, x, 0.335f, 0.3f, 0.012f, 0.23f, 0.02f, Dark);
            // Múltiple de escape, a la derecha.
            Rod(root, -0.3f, 0.42f, 0.28f, 0.09f, 0.14f, Rust);
            Cyl(root, -0.36f, 0.42f, 0f, 0.1f, 0.5f, Rust, Along);
            // Riel de inyección, al frente, con mangueras y válvula de prueba.
            Cyl(root, 0f, 0.55f, 0.33f, 0.035f, 0.5f, Metal, new Vector3(0f, 0f, 90f));
            foreach (float x in new[] { -0.2f, 0f, 0.2f }) Cyl(root, x, 0.6f, 0.3f, 0.018f, 0.12f, Dark, new Vector3(-30f, 0f, 0f));
            Rod(root, 0f, 0.55f, 0.365f, 0.016f, 0.04f, Metal);
        }

        private static void Table(Transform root, float width, float height, float depth)
        {
            Box(root, 0f, height - 0.025f, 0f, width, 0.05f, depth, Metal);
            Box(root, 0f, 0.2f, 0f, width - 0.1f, 0.03f, depth - 0.1f, Dark);
            Posts(root, width - 0.06f, height - 0.05f, depth - 0.06f, Blue);
        }

        private static void Shelf(Transform root, float width, float height, float depth, string color, params float[] levels)
        {
            foreach (float y in levels) Box(root, 0f, y, 0f, width, 0.03f, depth, color);
            foreach (float x in new[] { -width / 2f + 0.01f, width / 2f - 0.01f }) Box(root, x, height / 2f, 0f, 0.02f, height, depth, color);
            Box(root, 0f, height / 2f, -depth / 2f + 0.005f, width, height, 0.01f, color);
        }

        private static void Tray(Transform root, float width, float height, float depth, string color)
        {
            Box(root, 0f, 0.005f, 0f, width, 0.01f, depth, color);
            foreach (float x in new[] { -width / 2f + 0.005f, width / 2f - 0.005f }) Box(root, x, height / 2f, 0f, 0.01f, height, depth, color);
            foreach (float z in new[] { -depth / 2f + 0.005f, depth / 2f - 0.005f }) Box(root, 0f, height / 2f, z, width, height, 0.01f, color);
        }

        private static void Posts(Transform root, float width, float height, float depth, string color)
        {
            foreach (float x in new[] { -width / 2f, width / 2f })
                foreach (float z in new[] { -depth / 2f, depth / 2f }) Box(root, x, height / 2f, z, 0.04f, height, 0.04f, color);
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
