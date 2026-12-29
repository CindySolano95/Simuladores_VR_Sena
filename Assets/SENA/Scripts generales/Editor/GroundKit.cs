using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Sena.EditorTools
{
    /// <summary>
    /// Para que lo puesto sobre el suelo no se vea pegado, sin luces nuevas ni efectos de pantalla: ruido para romper lo
    /// uniforme, texturas horneadas al armar la escena y sombras de contacto suaves.
    /// Todo queda en la carpeta de lo generado; las texturas del diseñador solo se leen.
    /// </summary>
    public static class GroundKit
    {
        public enum TextureUse { Color, Normal, Mask }

        private const string ShadowName = "Sombra de contacto";

        /// <summary>Ruido fractal entre 0 y 1: manchas grandes con detalle encima.</summary>
        public static float Fbm(float x, float y, int octaves = 4)
        {
            float sum = 0f, amplitude = 0.5f, frequency = 1f, total = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += amplitude * Mathf.PerlinNoise(x * frequency + 17.31f * i + 101.7f, y * frequency + 9.13f * i + 53.9f);
                total += amplitude;
                frequency *= 2f;
                amplitude *= 0.5f;
            }
            return sum / total;
        }

        public static float Smooth(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Los píxeles de una textura, sin cambiar cómo se importa: se copia en la tarjeta y se lee la copia.</summary>
        public static Color[] Pixels(Texture source, int size)
        {
            RenderTexture rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, rt);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;
            var copy = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            copy.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            copy.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            Color[] pixels = copy.GetPixels();
            Object.DestroyImmediate(copy);
            return pixels;
        }

        /// <summary>Muestra bilineal de una textura que se repite, con coordenadas de textura como las de la malla.</summary>
        public static Color Sample(Color[] pixels, int size, float u, float v)
        {
            float x = (u - Mathf.Floor(u)) * size - 0.5f, y = (v - Mathf.Floor(v)) * size - 0.5f;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            Color At(int i, int j) => pixels[((j % size + size) % size) * size + (i % size + size) % size];
            return Color.Lerp(Color.Lerp(At(x0, y0), At(x0 + 1, y0), fx), Color.Lerp(At(x0, y0 + 1), At(x0 + 1, y0 + 1), fx), fy);
        }

        /// <summary>Normales a partir de una altura por píxel, para la textura de relieve.</summary>
        public static Color[] NormalsFrom(float[] height, int size, float strength)
        {
            var normals = new Color[height.Length];
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float dx = height[j * size + Mathf.Min(i + 1, size - 1)] - height[j * size + Mathf.Max(i - 1, 0)];
                float dy = height[Mathf.Min(j + 1, size - 1) * size + i] - height[Mathf.Max(j - 1, 0) * size + i];
                Vector3 n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                normals[j * size + i] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
            return normals;
        }

        /// <summary>Guarda una textura generada y la importa como se va a usar. Si ya existía, se reemplaza su contenido.</summary>
        public static Texture2D Save(string name, Color[] pixels, int size, TextureUse use)
        {
            string folder = SceneKit.Output + "/Texturas";
            Directory.CreateDirectory(folder);
            string path = $"{folder}/{name}.png";
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, use != TextureUse.Color);
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = use == TextureUse.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = use == TextureUse.Color;
            importer.alphaIsTransparency = use == TextureUse.Color;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = size;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Material propio que se actualiza en cada armado sin cambiar de identificador.</summary>
        public static Material OwnMaterial(string name, string shader)
        {
            string folder = SceneKit.Output + "/Materiales";
            Directory.CreateDirectory(folder);
            string path = $"{folder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }
            else material.shader = Shader.Find(shader);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// Mezcla transparente de URP Lit: lo de abajo se ve donde la textura se desvanece, y el reflejo se desvanece con ella.
        /// URP conserva el reflejo entero por defecto (premultiplicado): en un suelo que brilla eso dibuja el cuadro de la malla.
        /// El orden va también como desfase, porque URP lo recalcula al revisar el material.
        /// </summary>
        public static void Blend(Material material, int queue)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_BlendModePreserveSpecular", 0f);
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.SetFloat("_QueueOffset", queue - (int)UnityEngine.Rendering.RenderQueue.Transparent);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = queue;
        }

        /// <summary>
        /// Sombra de contacto: un degradé oscuro acostado bajo lo que se apoya en el suelo. No es una luz ni un efecto de
        /// pantalla: una sola malla transparente sin sombras propias.
        /// </summary>
        public static GameObject ContactShadow(Transform parent, string name, Vector3 localCenter, Vector2 size, float strength = 0.5f)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = localCenter;
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Material material = OwnMaterial(ShadowName, "Universal Render Pipeline/Unlit");
            material.SetTexture("_BaseMap", ShadowTexture());
            material.SetColor("_BaseColor", new Color(0f, 0f, 0f, strength));
            // Antes que los paneles (3000), que no escriben profundidad: la sombra nunca los oscurece.
            Blend(material, 2995);
            renderer.sharedMaterial = material;
            return quad;
        }

        private static Texture2D ShadowTexture()
        {
            string path = $"{SceneKit.Output}/Texturas/{ShadowName}.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            const int size = 128;
            var pixels = new Color[size * size];
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float x = (i + 0.5f) / size * 2f - 1f, y = (j + 0.5f) / size * 2f - 1f;
                // Borde de caja redondeado: más oscuro justo bajo el objeto y desvanecido hacia afuera.
                float r = Mathf.Pow(Mathf.Pow(Mathf.Abs(x), 4f) + Mathf.Pow(Mathf.Abs(y), 4f), 0.25f);
                float a = Mathf.Pow(1f - Smooth(0.45f, 1f, r), 1.6f);
                pixels[j * size + i] = new Color(1f, 1f, 1f, a);
            }
            return Save(ShadowName, pixels, size, TextureUse.Color);
        }
    }
}
