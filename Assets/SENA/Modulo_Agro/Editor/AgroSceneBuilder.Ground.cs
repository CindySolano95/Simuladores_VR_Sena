using System.Linq;
using Sena.EditorTools;
using UnityEditor;
using UnityEngine;
using static Sena.EditorTools.GroundKit;
using static Sena.EditorTools.TaskKit;

namespace Sena.Modulo.Agro.Editor
{
    /// <summary>
    /// Las tres zonas del lote de café se funden con el suelo (cambio autorizado el 2026-12-29, solo en ellas): cada una
    /// conserva la textura del diseñador, alineada con la del lote, y se desvanece hacia él con un borde irregular. Debajo de
    /// las rocas y los terrones queda horneada una sombra de contacto, y la encharcada tiene agua quieta de verdad: un charco
    /// largo por el medio, plano y oscuro, que refleja lo de alrededor, con el barro mojado y grumoso a los lados. Las tres
    /// reciben el mismo tratamiento de material: lo que las distingue es el suelo, que es lo que hay que saber leer.
    /// Sin luces nuevas ni efectos de pantalla: texturas horneadas al armar la escena.
    /// </summary>
    public static partial class AgroSceneBuilder
    {
        private const int ZoneTexels = 1024, ReliefTexels = 512;
        // Antes que los paneles y anillos, que van en 3000: el suelo nunca los tapa.
        private const int ZoneQueue = 2990;
        // Cuánto del lote entra antes de que la zona se vea entera, y cuánto tarda en aparecer.
        private const float InsetMin = 0.06f, InsetSpread = 0.3f, Feather = 0.26f;
        // El charco largo de la zona encharcada: cuánto se alarga desde el centro hacia cada lado, en metros.
        private const float PoolHalfLength = 0.75f;
        // Agua turbia de barro: parda, y encima el reflejo del cielo y de los árboles.
        private static readonly Color DeepWater = new Color(0.07f, 0.058f, 0.045f, 1f);
        // Cuánto refleja de frente la tierra (lo físico) y el agua. El agua va por encima de lo físico porque el cielo de la
        // escena no es tan brillante como uno real: con lo físico el charco se ve como una mancha oscura y no como agua.
        private const float SoilMirror = 0.04f, WaterMirror = 0.3f;

        private enum Ground { Loose, Mud, Stony }

        private static void IntegrateLot()
        {
            Transform lot = Designer("ENV-A02_Lote_Cafe");
            Renderer[] parts = lot.GetComponentsInChildren<Renderer>(true).Where(r => r.transform.parent == lot).ToArray();
            Renderer Part(string name) => parts.Single(r => r.name == name);
            Renderer[] Many(string prefix) => parts.Where(r => r.name.StartsWith(prefix)).ToArray();

            Color[] lotSoil = Pixels(DesignerTexture("T_soil_dark"), 1024);
            Renderer[] puddles = Many("Zona_Encharcada_Charco");
            // Los charcos sueltos del diseñador se vuelven agua horneada en la zona: se miden con su malla original (un armado
            // anterior pudo cambiarla) y luego se apagan, sin borrarlos.
            foreach (Renderer puddle in puddles) Restore(puddle);
            Vector4[] pools = puddles.Select(Footprint).ToArray();
            Renderer[] rocks = Many("Zona_Pedregosa_Roca");
            Renderer[] clods = Many("Zona_Suelta_Terron");

            // Las rocas primero: su tamaño final decide la sombra que se hornea debajo.
            Renderer stony = Part("Zona_Pedregosa");
            Stones(rocks, rocks.Select(r => VisibleAt(stony, r.bounds.center)).ToArray());

            BakeZone(Part("Zona_Suelta_Drenada"), Ground.Loose, "Zona suelta", lotSoil, lotSoil, clods.Select(Footprint).ToArray(), 0.22f, null);
            BakeZone(Part("Zona_Encharcada"), Ground.Mud, "Zona encharcada", Pixels(DesignerTexture("T_mud"), 1024), lotSoil, new Vector4[0], 0f, pools);
            BakeZone(stony, Ground.Stony, "Zona pedregosa", Pixels(DesignerTexture("T_soil_rocky"), 1024), lotSoil, rocks.Select(Footprint).ToArray(), 0.4f, null);
            foreach (Renderer puddle in puddles) puddle.gameObject.SetActive(false);
        }

        /// <summary>Devuelve una pieza del diseñador a como viene en su modelo: su malla, su material y encendida.</summary>
        private static void Restore(Renderer piece)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(piece))
            {
                PrefabUtility.RevertObjectOverride(piece.GetComponent<MeshFilter>(), InteractionMode.AutomatedAction);
                PrefabUtility.RevertObjectOverride(piece, InteractionMode.AutomatedAction);
            }
            piece.gameObject.SetActive(true);
        }

        private static Texture DesignerTexture(string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/SENA/Modulo_Agro/Models/Textures/{name}.png")
            ?? throw new MissingReferenceException($"No está la textura del diseñador {name}.");

        /// <summary>Centro y radios en el suelo: x, z, radio en x, radio en z.</summary>
        private static Vector4 Footprint(Renderer r) => new Vector4(r.bounds.center.x, r.bounds.center.z, r.bounds.extents.x, r.bounds.extents.z);

        private static float VisibleAt(Renderer zone, Vector3 point)
        {
            Bounds local = zone.GetComponent<MeshFilter>().sharedMesh.bounds;
            Vector3 l = zone.transform.InverseTransformPoint(point);
            return Visible(Mathf.InverseLerp(local.min.x, local.max.x, l.x), Mathf.InverseLerp(local.min.y, local.max.y, l.y), point, local.size);
        }

        /// <summary>Hornea la zona y le pone su material. Los charcos solo cuentan en la zona encharcada.</summary>
        private static void BakeZone(Renderer zone, Ground kind, string name, Color[] own, Color[] lotSoil, Vector4[] contacts, float contactStrength, Vector4[] pools)
        {
            Mesh mesh = zone.GetComponent<MeshFilter>().sharedMesh;
            Vector2[] uv = mesh.uv;
            Vector2 uvMin = new Vector2(uv.Min(u => u.x), uv.Min(u => u.y)), uvMax = new Vector2(uv.Max(u => u.x), uv.Max(u => u.y));
            Vector2 uvSize = uvMax - uvMin;
            Bounds local = mesh.bounds;
            Transform t = zone.transform;
            // Las coordenadas de textura siguen los ejes x e y de la malla, como mostró el inventario de la escena.
            Vector3 World(float s, float v) => t.TransformPoint(new Vector3(Mathf.Lerp(local.min.x, local.max.x, s), Mathf.Lerp(local.min.y, local.max.y, v), 0f));
            Vector3 sun = Vector3.ProjectOnPlane(Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .First(l => l.type == LightType.Directional).transform.forward, Vector3.up).normalized;
            Vector3 center = zone.bounds.center;

            int n = ZoneTexels;
            var color = new Color[n * n];
            var height = new float[n * n];
            var gloss = new float[n * n];
            var mirror = new float[n * n];
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float s = (i + 0.5f) / n, v = (j + 0.5f) / n;
                Vector3 p = World(s, v);
                float u = uvMin.x + s * uvSize.x, w = uvMin.y + v * uvSize.y;
                Color c = Sample(own, 1024, u, w);
                float big = Fbm(p.x * 1.2f, p.z * 1.2f), fine = Fbm(p.x * 9f, p.z * 9f, 3);
                float alpha = Visible(s, v, p, local.size);
                float smooth = 0.08f, relief = -1f, reflect = SoilMirror;
                switch (kind)
                {
                    case Ground.Loose:
                        // Tierra recién trabajada: un poco más oscura y grumosa que el resto del lote.
                        c *= Mathf.Lerp(0.8f, 0.97f, big) * Mathf.Lerp(0.9f, 1.08f, fine);
                        smooth = 0.04f + 0.05f * fine;
                        break;
                    case Ground.Mud:
                        float d = WaterDistance(p, center, pools);
                        // Alrededor del agua la zona se ve entera: el agua nunca se desvanece en el lote como una mancha.
                        alpha = Mathf.Max(alpha, 1f - Smooth(0.02f, 0.2f, d));
                        float water = Smooth(0.004f, -0.004f, d), soaked = 1f - Smooth(0f, 0.5f, d);
                        float clump = Fbm(p.x * 6f + 2f, p.z * 6f + 9f);
                        // Manchas de barro empapado, sueltas por la zona, que brillan sin llegar a ser agua.
                        float patch = Smooth(0.55f, 0.7f, Fbm(p.x * 2.5f + 4f, p.z * 2.5f + 1f));
                        // Barro grumoso, más oscuro y mojado cuanto más cerca del agua.
                        Color mud = c * Mathf.Lerp(0.8f, 1f, big) * Mathf.Lerp(0.82f, 1.1f, clump)
                                    * Mathf.Lerp(0.95f, 0.72f, Mathf.Max(soaked, 0.6f * patch));
                        // En la orilla se transparenta el barro del fondo; hacia adentro el agua es más honda.
                        Color pool = Color.Lerp(mud * 0.6f, DeepWater, Smooth(0f, 0.1f, -d));
                        c = Color.Lerp(mud, pool, water);
                        reflect = Mathf.Lerp(SoilMirror, WaterMirror, water);
                        smooth = Mathf.Lerp(0.34f + 0.1f * clump + 0.4f * Mathf.Max(soaked, 0.6f * patch), 0.95f, water);
                        // El agua queda plana y más abajo; el barro sube en grumos desde la orilla.
                        relief = Mathf.Lerp(0.15f, 0.45f + 0.4f * (clump - 0.5f) + 0.06f * fine, Smooth(0f, 0.12f, d));
                        break;
                    case Ground.Stony:
                        // La grava del diseñador, acercada al color del lote para que no se vea un parche gris.
                        c = Color.Lerp(c, Sample(lotSoil, 1024, u, w), 0.4f) * Mathf.Lerp(0.85f, 1.05f, big) * Mathf.Lerp(0.9f, 1.07f, fine);
                        smooth = 0.1f + 0.06f * fine;
                        break;
                }
                // Sombra de contacto horneada: más oscura justo al borde de lo que se apoya, corrida hacia donde da el sol.
                // La más cercana manda: donde se juntan varias piedras no se acumula hasta quedar negro.
                float touch = 0f;
                foreach (Vector4 f in contacts) touch = Mathf.Max(touch, Near(p - sun * 0.25f * Mathf.Max(f.z, f.w), f, 0.7f));
                c *= 1f - contactStrength * touch;
                c.a = alpha;
                color[j * n + i] = c;
                height[j * n + i] = relief >= 0f ? relief : (c.r + c.g + c.b) / 3f;
                // Donde la zona se desvanece también se apaga el brillo: el reflejo no dibuja el cuadro.
                gloss[j * n + i] = smooth * alpha;
                mirror[j * n + i] = reflect;
            }

            Texture2D baseMap = Save($"{name} (color)", color, n, TextureUse.Color);
            int r = ReliefTexels, step = n / r;
            float[] smallHeight = new float[r * r];
            var mask = new Color[r * r];
            for (int j = 0; j < r; j++)
            for (int i = 0; i < r; i++)
            {
                smallHeight[j * r + i] = height[j * step * n + i * step];
                float m = mirror[j * step * n + i * step];
                mask[j * r + i] = new Color(m, m, m, gloss[j * step * n + i * step]);
            }
            Texture2D normal = Save($"{name} (relieve)", NormalsFrom(smallHeight, r, kind == Ground.Stony ? 9f : 6f), r, TextureUse.Normal);
            Texture2D glossMap = Save($"{name} (brillo)", mask, r, TextureUse.Mask);

            Material material = OwnMaterial($"{name} (integrada)", "Universal Render Pipeline/Lit");
            material.SetTexture("_BaseMap", baseMap);
            material.SetColor("_BaseColor", Color.white);
            // La textura cubre la zona de punta a punta: se ajusta a las coordenadas que trae la malla.
            Vector2 scale = new Vector2(1f / uvSize.x, 1f / uvSize.y), offset = new Vector2(-uvMin.x / uvSize.x, -uvMin.y / uvSize.y);
            material.SetTextureScale("_BaseMap", scale);
            material.SetTextureOffset("_BaseMap", offset);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 1f);
            material.EnableKeyword("_NORMALMAP");
            // Flujo especular: cuánto refleja cada punto va en la textura, y el brillo en su alfa.
            material.SetFloat("_WorkflowMode", 0f);
            material.EnableKeyword("_SPECULAR_SETUP");
            material.SetTexture("_MetallicGlossMap", null);
            material.SetTexture("_SpecGlossMap", glossMap);
            material.SetColor("_SpecColor", Color.white);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 1f);
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            material.SetFloat("_EnvironmentReflections", 1f);
            material.SetFloat("_ReceiveShadows", 1f);
            Blend(material, ZoneQueue);
            zone.sharedMaterial = material;
        }

        /// <summary>
        /// Qué tanto se ve la zona en un punto: entera en el centro y desvanecida hacia el lote. El contorno es un cuadro de
        /// esquinas redondas que entra más o menos según el ruido del lugar, así que no corta en línea recta.
        /// </summary>
        private static float Visible(float s, float v, Vector3 p, Vector3 size)
        {
            float x = Mathf.Abs(s * 2f - 1f), y = Mathf.Abs(v * 2f - 1f);
            float round = Mathf.Pow(Mathf.Pow(x, 5f) + Mathf.Pow(y, 5f), 0.2f);
            float toEdge = (1f - round) * Mathf.Min(size.x, size.y) / 2f;
            float inset = InsetMin + InsetSpread * Mathf.Clamp01(Fbm(p.x * 0.9f + 3.1f, p.z * 0.9f + 7.7f) * 1.25f - 0.12f)
                          + 0.08f * (Fbm(p.x * 4f, p.z * 4f, 2) - 0.5f);
            return Smooth(0f, Feather, toEdge - inset);
        }

        /// <summary>1 sobre el borde de una huella en el suelo y 0 a la distancia dada por fuera de ella.</summary>
        private static float Near(Vector3 p, Vector4 footprint, float reach)
        {
            float dx = (p.x - footprint.x) / Mathf.Max(footprint.z, 0.01f), dz = (p.z - footprint.y) / Mathf.Max(footprint.w, 0.01f);
            float inside = Mathf.Sqrt(dx * dx + dz * dz);
            float outside = Mathf.Max(0f, inside - 1f) * (footprint.z + footprint.w) / 2f;
            return 1f - Smooth(0f, reach * (footprint.z + footprint.w), outside);
        }

        /// <summary>
        /// Cuánto le falta a un punto para quedar en el agua, en metros (negativo adentro): un charco largo por el medio de la
        /// zona, hacia el fondo como el surco de la era, que se ensancha y se angosta; los charcos del diseñador se le juntan,
        /// más pequeños. La orilla se tuerce con ruido para no verse dibujada.
        /// </summary>
        private static float WaterDistance(Vector3 p, Vector3 center, Vector4[] pools)
        {
            float along = (p.x - center.x) / PoolHalfLength;
            float middle = center.z + 0.24f * (Fbm(p.x * 0.7f + 11f, 3.3f) - 0.5f);
            float half = (0.2f + 0.14f * Fbm(p.x * 1.6f + 5f, 8.1f)) * Mathf.Sqrt(Mathf.Clamp01(1f - along * along));
            float d = Mathf.Max(Mathf.Abs(p.z - middle) - half, (Mathf.Abs(along) - 1f) * PoolHalfLength);
            foreach (Vector4 f in pools) d = SmoothMin(d, Ellipse(p, f, 0.5f), 0.08f);
            return d + 0.025f * (Fbm(p.x * 14f, p.z * 14f, 3) - 0.5f);
        }

        /// <summary>Distancia aproximada al borde de una huella achicada por el factor dado (negativa adentro).</summary>
        private static float Ellipse(Vector3 p, Vector4 footprint, float scale)
        {
            float ex = Mathf.Max(footprint.z * scale, 0.01f), ez = Mathf.Max(footprint.w * scale, 0.01f);
            float dx = (p.x - footprint.x) / ex, dz = (p.z - footprint.y) / ez;
            return (Mathf.Sqrt(dx * dx + dz * dz) - 1f) * Mathf.Min(ex, ez);
        }

        /// <summary>Unión suave de dos distancias: los charcos se juntan sin esquinas.</summary>
        private static float SmoothMin(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        /// <summary>
        /// Las rocas, en tres tonos parecidos, y más pequeñas hacia el borde de la zona: se ralean como en un suelo real
        /// en vez de acabarse en una línea.
        /// </summary>
        private static void Stones(Renderer[] rocks, float[] visible)
        {
            Texture2D grain = Grain();
            Color stone = new Color(0.46f, 0.43f, 0.39f);
            Color[] tints = { new Color(1f, 1f, 1f), new Color(1.06f, 1.0f, 0.92f), new Color(0.9f, 0.9f, 0.9f) };
            Material[] variants = tints.Select((tint, i) =>
            {
                Material m = OwnMaterial($"Roca del lote {i + 1}", "Universal Render Pipeline/Lit");
                m.SetColor("_BaseColor", stone * tint);
                m.SetTexture("_BaseMap", grain);
                m.SetTextureScale("_BaseMap", new Vector2(3f, 3f));
                m.SetFloat("_Smoothness", 0.14f);
                m.SetFloat("_Metallic", 0f);
                return m;
            }).ToArray();
            for (int i = 0; i < rocks.Length; i++)
            {
                rocks[i].sharedMaterial = variants[i % variants.Length];
                rocks[i].transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, Smooth(0.1f, 0.75f, visible[i]));
            }
        }

        /// <summary>Grano de piedra: manchas finas claras y oscuras que rompen el color plano.</summary>
        private static Texture2D Grain()
        {
            const int size = 256;
            var pixels = new Color[size * size];
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                // Ruido que se repite sin costura: se mezclan cuatro copias desplazadas.
                float x = i / (float)size, y = j / (float)size;
                float Tile(float a, float b) => Fbm(a * 8f, b * 8f);
                float g = Mathf.Lerp(Mathf.Lerp(Tile(x, y), Tile(x - 1f, y), x), Mathf.Lerp(Tile(x, y - 1f), Tile(x - 1f, y - 1f), x), y);
                float k = Mathf.Lerp(0.78f, 1.12f, g);
                pixels[j * size + i] = new Color(k, k, k, 1f);
            }
            Texture2D grain = Save("Grano de roca", pixels, size, TextureUse.Color);
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(grain));
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();
            return grain;
        }
    }
}
