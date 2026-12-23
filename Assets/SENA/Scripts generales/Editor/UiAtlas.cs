using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sena.Runtime;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

namespace Sena.EditorTools
{
    /// <summary>
    /// Prepara para Unity las interfaces entregadas: agrupa los PNG en una textura por tramo, con los bordes del
    /// manifiesto, y crea las fuentes y el tema. Los archivos entregados solo se leen.
    /// </summary>
    public static class UiAtlas
    {
        private const string Source = "Assets/SENA/UI/SENA_OV_Atlas_UI_v1/";
        private const string Output = "Assets/SENA/UI/Generado/";
        private const string ThemePath = "Assets/SENA/DATA/Comun/Tema.asset";
        private const string Extra = "áéíóúüñÁÉÍÓÚÜÑ¿¡°·…–—−“”‘’«»•×";
        private const float PixelsPerUnit = 200f;

        // Para otro módulo se agrega aquí su carpeta.
        private static readonly (string pack, string[] folders)[] Packs =
        {
            ("Comun", new[] { "02_Comun", "03_Induccion", "04_Pasillo" }),
            ("Resultados", new[] { "01_Identidad/logo", "06_Resultados" }),
            ("M5", new[] { "05_Modulos/M5_Teleinformatica" }),
            ("M4", new[] { "05_Modulos/M4_Diesel" }),
            ("M1", new[] { "05_Modulos/M1_Monitoreo" })
        };

        public static UiTheme Theme => AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);

        public static Sprite Sprite(string name)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Output}Sprites/{name}.asset");
            return sprite != null ? sprite : throw new FileNotFoundException($"No existe el sprite {name}. Usa SENA > Interfaz > Actualizar.");
        }

        [MenuItem("SENA/Interfaz/Actualizar")]
        public static void Refresh()
        {
            Directory.CreateDirectory(Output + "Fuentes");
            foreach ((string pack, string[] _) in Packs) RefreshPack(pack);
            BuildTheme();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Genera los sprites de un solo tramo, sin tocar los de los demás módulos.</summary>
        public static void RefreshPack(string pack)
        {
            string[] folders = Packs.First(p => p.pack == pack).folders;
            Directory.CreateDirectory(Output + "Sprites");
            AssetDatabase.Refresh();
            IEnumerable<Item> items = File.ReadAllLines(Source + "manifiesto_assets.csv").Skip(1).Select(Item.Parse).Where(i => i != null);
            Pack(pack, items.Where(i => folders.Any(i.Folder.StartsWith) && !i.IsFloorDecal && !i.IsUnusedLogo).ToList());
            AssetDatabase.SaveAssets();
        }

        private static void Pack(string pack, List<Item> items)
        {
            Texture2D[] textures = items.Select(i => i.Load()).ToArray();
            var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Rect[] areas = sheet.PackTextures(textures, 8, 2048);
            string path = $"{Output}{pack}.png";
            int width = sheet.width, height = sheet.height;
            if (Mathf.Abs(areas[0].width * width - textures[0].width) > 0.5f) throw new InvalidOperationException($"{pack} no cabe en 2048.");
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            foreach (Texture2D texture in textures) Object.DestroyImmediate(texture);
            Object.DestroyImmediate(sheet);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.maxTextureSize = 2048;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.ASTC_4x4
            });
            importer.SaveAndReimport();

            Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            for (int i = 0; i < items.Count; i++)
            {
                Rect area = areas[i];
                var rect = new Rect(Mathf.Round(area.x * width), Mathf.Round(area.y * height), Mathf.Round(area.width * width), Mathf.Round(area.height * height));
                Save(UnityEngine.Sprite.Create(atlas, rect, Vector2.one * 0.5f, PixelsPerUnit, 0, SpriteMeshType.FullRect, items[i].Border), items[i].Name);
            }
        }

        /// <summary>Conserva el archivo existente para no perder las referencias de las escenas.</summary>
        private static void Save(Sprite sprite, string name)
        {
            sprite.name = name;
            string path = $"{Output}Sprites/{name}.asset";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing == null) AssetDatabase.CreateAsset(sprite, path);
            else
            {
                EditorUtility.CopySerialized(sprite, existing);
                Object.DestroyImmediate(sprite);
            }
        }

        private static void BuildTheme()
        {
            UiTheme theme = Theme;
            if (theme == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ThemePath));
                theme = ScriptableObject.CreateInstance<UiTheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }
            ThemeFile file = JsonUtility.FromJson<ThemeFile>(File.ReadAllText(Source + "01_Identidad/tema/ID_tema_ui.json"));
            theme.text = Parse(file.colores.blanco);
            theme.darkText = Parse(file.colores.azul);
            theme.ink = Parse(file.colores.tinta_texto);
            theme.kicker = Parse(file.roles.kicker);
            theme.guide = Parse(file.roles.silueta_guia);
            theme.attention = Parse(file.roles.aviso);

            theme.bold = Font("WorkSans-Bold");
            theme.extraBold = Font("WorkSans-ExtraBold");
            theme.regular = Font("WorkSans-Regular");
            theme.regular.fontWeightTable[7].regularTypeface = theme.bold;
            EditorUtility.SetDirty(theme.regular);

            theme.stepPending = Sprite("IN_practica_estado_pendiente");
            theme.stepDone = Sprite("IN_practica_estado_hecho");
            theme.segmentPending = Sprite("CM_segmento_progreso_pendiente_9s");
            theme.segmentCurrent = Sprite("CM_segmento_progreso_actual_9s");
            theme.segmentDone = Sprite("CM_segmento_progreso_hecho_9s");
            theme.ringGoal = Sprite("CM_anillo_tiempo_relleno_verde");
            theme.ringTolerance = Sprite("CM_anillo_tiempo_relleno_ambar");
            theme.warning = Notice("aviso", "IC_alerta", file.roles.aviso);
            theme.block = Notice("bloqueo", "IC_bloqueo", file.roles.bloqueo);
            theme.ok = Notice("ok", "IC_check_circulo", file.roles.ok);
            EditorUtility.SetDirty(theme);
        }

        private static NoticeStyle Notice(string kind, string icon, string color) =>
            new NoticeStyle { frame = Sprite($"CM_pnl_toast_{kind}_9s"), icon = Sprite(icon), color = Parse(color) };

        private static Color Parse(string html) => ColorUtility.TryParseHtmlString(html, out Color color) ? color : throw new FormatException(html);

        private static TMP_FontAsset Font(string name)
        {
            string path = $"{Output}Fuentes/{name}.asset";
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font != null) return font;
            var source = AssetDatabase.LoadAssetAtPath<Font>($"{Source}01_Identidad/tipografia/{name}.ttf");
            font = TMP_FontAsset.CreateFontAsset(source, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            string characters = new string(Enumerable.Range(32, 95).Select(c => (char)c).ToArray()) + Extra;
            if (!font.TryAddCharacters(characters, out string missing)) Debug.LogWarning($"{name} no tiene: {missing}");
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.name = name;
            AssetDatabase.CreateAsset(font, path);
            font.atlasTexture.name = name + " Atlas";
            font.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            return font;
        }

        /// <summary>Un renglón del manifiesto.</summary>
        private sealed class Item
        {
            public string Name;
            public string Folder;
            public Vector4 Border;
            private string _type;

            public bool IsFloorDecal => _type == "textura" && Folder.StartsWith("02_Comun");
            public bool IsUnusedLogo => Name.StartsWith("ID_logo") && Name != "ID_logo_sena_blanco";

            public static Item Parse(string line)
            {
                string[] cells = line.Split(';');
                if (cells.Length < 8 || cells[2] == "referencia") return null;
                float[] border = cells[7].Split('·').Where(v => v.Trim().Length > 0).Select(v => float.Parse(v.Trim())).ToArray();
                return new Item
                {
                    Name = Path.GetFileNameWithoutExtension(cells[0]), Folder = cells[1], _type = cells[2],
                    Border = border.Length == 4 ? new Vector4(border[0], border[1], border[2], border[3]) : Vector4.zero
                };
            }

            public Texture2D Load()
            {
                string path = Directory.GetFiles(Source + Folder, Name + ".png", SearchOption.AllDirectories).First();
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                texture.LoadImage(File.ReadAllBytes(path));
                if (PlayerSettings.colorSpace == ColorSpace.Linear) MatchDesign(texture);
                return texture;
            }

            /// <summary>
            /// El diseño mezcla transparencias en espacio gamma y el proyecto en lineal. Las piezas translúcidas se ajustan
            /// para verse igual que en las referencias; las opacas no cambian.
            /// </summary>
            private static void MatchDesign(Texture2D texture)
            {
                Color32[] pixels = texture.GetPixels32();
                int common = pixels.Where(p => p.a > 0).GroupBy(p => p.a).OrderByDescending(g => g.Count()).First().Key;
                if (common >= 253) return;
                for (int i = 0; i < pixels.Length; i++)
                {
                    // Los tableros oscuros van sobre la escena, que es clara; lo blanco va sobre el panel azul.
                    bool dark = Mathf.Max(pixels[i].r, pixels[i].g) < 90;
                    float from = dark ? 0.75f : 0.2f;
                    float to = dark ? 0.2f : Mathf.Max(pixels[i].r, pixels[i].g, pixels[i].b) / 255f;
                    float start = Mathf.GammaToLinearSpace(from);
                    float mixed = Mathf.GammaToLinearSpace(Mathf.Lerp(from, to, pixels[i].a / 255f));
                    pixels[i].a = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01((mixed - start) / (Mathf.GammaToLinearSpace(to) - start)));
                }
                texture.SetPixels32(pixels);
            }
        }

#pragma warning disable 0649
        // Nombres iguales a los del archivo de tema.
        [Serializable]
        private sealed class ThemeFile
        {
            public Colors colores;
            public Roles roles;
        }

        [Serializable]
        private sealed class Colors
        {
            public string azul;
            public string blanco;
            public string tinta_texto;
        }

        [Serializable]
        private sealed class Roles
        {
            public string kicker;
            public string silueta_guia;
            public string aviso;
            public string bloqueo;
            public string ok;
        }
#pragma warning restore 0649
    }
}
