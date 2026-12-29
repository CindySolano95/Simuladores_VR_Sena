using System.IO;
using System.Linq;
using NUnit.Framework;
using Sena.Tests.Editor;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Agro.Tests
{
    /// <summary>
    /// Las tres zonas del lote de café, integradas al suelo (autorizado el 2026-12-29): reciben el mismo tratamiento, sus
    /// bordes y su brillo se funden con el lote en vez de cortar en cuadro, y solo la encharcada tiene agua quieta a la vista,
    /// rodeada de barro mojado: es lo que la persona tiene que reconocer mirando.
    /// </summary>
    public sealed class AgroGroundTests
    {
        private static readonly string[] Zones = { "Zona_Suelta_Drenada", "Zona_Encharcada", "Zona_Pedregosa" };
        private OpenedScene _opened;
        private Renderer[] _lot;

        [OneTimeSetUp]
        public void OpenScene()
        {
            _opened = new OpenedScene(AgroSceneTests.ScenePath);
            _lot = SceneAudit.AllComponents<Renderer>(_opened.Scene).Where(r => r.transform.parent != null && r.transform.parent.name == "ENV-A02_Lote_Cafe").ToArray();
        }

        [OneTimeTearDown]
        public void CloseScene() => _opened?.Dispose();

        private Renderer Zone(string name) => _lot.Single(r => r.name == name);

        /// <summary>Ninguna zona se distingue por cómo está hecha: mismo sombreador, misma mezcla, mismo orden.</summary>
        [Test]
        public void LasTresZonas_TienenElMismoTratamiento()
        {
            Material[] materials = Zones.Select(z => Zone(z).sharedMaterial).ToArray();
            foreach (Material m in materials) StringAssert.StartsWith("Assets/SENA/Modulo_Agro/Generado/", AssetDatabase.GetAssetPath(m), m.name);
            Assert.AreEqual(1, materials.Select(m => m.shader).Distinct().Count());
            // Flujo especular en las tres: el agua puede reflejar más que la tierra sin que una zona lleve otro material.
            foreach (Material m in materials) Assert.IsTrue(m.IsKeywordEnabled("_SPECULAR_SETUP"), m.name);
            Assert.AreEqual(1, materials.Select(m => $"{m.GetFloat("_Surface")}|{m.renderQueue}|{m.GetFloat("_SrcBlend")}|{m.GetFloat("_DstBlend")}").Distinct().Count());
            foreach (Material m in materials)
            {
                // Antes que los anillos y paneles (3000): el suelo nunca los tapa.
                Assert.AreEqual(2990, m.renderQueue, m.name);
                Assert.IsFalse(m.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON"), $"{m.name}: el reflejo no se desvanece con el borde y deja ver el cuadro.");
            }
        }

        /// <summary>Donde la zona ya no se ve tampoco brilla: si no, el reflejo dibuja el cuadro sobre el lote.</summary>
        [TestCaseSource(nameof(Zones))]
        public void ElBrillo_SeDesvaneceConElBorde(string zone)
        {
            Texture2D gloss = Png(Zone(zone).sharedMaterial.GetTexture("_SpecGlossMap"));
            float G(float u, float v) => gloss.GetPixelBilinear(u, v).a;
            Assert.Less(new[] { G(0.01f, 0.01f), G(0.99f, 0.01f), G(0.01f, 0.99f), G(0.99f, 0.99f), G(0.5f, 0.005f), G(0.005f, 0.5f) }.Max(), 0.02f);
            Object.DestroyImmediate(gloss);
        }

        /// <summary>El borde de cada zona se desvanece, y no a la misma distancia en todo el contorno: no es un cuadro pegado.</summary>
        [TestCaseSource(nameof(Zones))]
        public void ElBorde_SeFundeConElLote(string zone)
        {
            var mask = new Texture2D(2, 2);
            Assert.IsTrue(mask.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(Zone(zone).sharedMaterial.GetTexture("_BaseMap")))));
            float A(float u, float v) => mask.GetPixelBilinear(u, v).a;
            Assert.Less(new[] { A(0.01f, 0.01f), A(0.99f, 0.01f), A(0.01f, 0.99f), A(0.99f, 0.99f) }.Max(), 0.05f, "Las esquinas se ven.");
            Assert.Greater(A(0.5f, 0.5f), 0.95f, "El centro no se ve entero.");
            // Dónde cruza la mitad, de afuera hacia adentro, en 32 puntos de cada lado.
            float[] cross = Enumerable.Range(0, 32).SelectMany(i =>
            {
                float t = 0.2f + 0.6f * i / 31f;
                return new[] { Cross(s => A(s, t)), Cross(s => A(1f - s, t)), Cross(s => A(t, s)), Cross(s => A(t, 1f - s)) };
            }).ToArray();
            Assert.Greater(cross.Max() - cross.Min(), 0.04f, "El borde va derecho: se ve el cuadro.");
            Object.DestroyImmediate(mask);
        }

        private static float Cross(System.Func<float, float> alpha)
        {
            for (float s = 0f; s < 0.5f; s += 0.002f) if (alpha(s) >= 0.5f) return s;
            return 0.5f;
        }

        /// <summary>
        /// La zona encharcada tiene agua quieta: un charco largo, plano, más oscuro que el barro y mucho más brillante, rodeado
        /// de barro mojado. Las otras dos zonas no tienen agua. Los charcos sueltos del diseñador quedan apagados (no se borran):
        /// el agua va horneada en la zona, sin piezas que se abomben.
        /// </summary>
        [Test]
        public void SoloLaZonaEncharcada_TieneAguaYBarroMojado()
        {
            Renderer[] puddles = _lot.Where(r => r.name.StartsWith("Zona_Encharcada_Charco")).ToArray();
            Assert.AreEqual(6, puddles.Length);
            Assert.IsTrue(puddles.All(r => !r.gameObject.activeSelf), "Los charcos sueltos siguen encendidos encima del agua.");
            foreach (Renderer r in puddles)
                StringAssert.DoesNotContain("/Generado/", AssetDatabase.GetAssetPath(r.GetComponent<MeshFilter>().sharedMesh), $"{r.name} no recuperó la malla del diseñador.");

            Ground mud = Survey("Zona_Encharcada"), loose = Survey("Zona_Suelta_Drenada"), stony = Survey("Zona_Pedregosa");
            Assert.That(mud.Water, Is.InRange(0.1f, 0.4f), "El agua de la zona encharcada no se ve, o la tapa entera.");
            Assert.Greater(mud.WaterLength, 0.6f, "El agua no forma un charco largo.");
            Assert.Less(mud.WaterTilt, 0.02f, "El agua no está plana.");
            Assert.Less(mud.WaterLight, 0.8f * mud.SoilLight, "El agua no es más oscura que el barro.");
            Assert.Greater(mud.WaterMirror, 4f * mud.SoilMirror, "El agua no refleja más que el barro: se ve como una mancha.");
            Assert.Greater(mud.SoilGloss, 0.3f, "El barro alrededor del agua no se ve mojado.");
            Assert.AreEqual(0f, loose.Water, "El suelo suelto tiene agua.");
            Assert.AreEqual(0f, stony.Water, "El suelo pedregoso tiene agua.");
            Assert.Less(Mathf.Max(loose.SoilGloss, stony.SoilGloss), 0.2f, "Los suelos secos brillan como mojados.");
        }

        private struct Ground
        {
            /// <summary>Parte de lo visible que es agua, y su largo, de 0 a 1 de la zona.</summary>
            public float Water, WaterLength;
            /// <summary>Inclinación de la normal del agua y brillo y claridad medios de agua y suelo.</summary>
            public float WaterTilt, WaterLight, SoilLight, SoilGloss;
            /// <summary>Cuánto refleja de frente el agua y el suelo, en promedio.</summary>
            public float WaterMirror, SoilMirror;
        }

        private Ground Survey(string zone)
        {
            Material m = Zone(zone).sharedMaterial;
            Texture2D color = Png(m.GetTexture("_BaseMap")), gloss = Png(m.GetTexture("_SpecGlossMap")), relief = Png(m.GetTexture("_BumpMap"));
            const int n = 96;
            int seen = 0, wet = 0, dry = 0;
            float minU = 1f, maxU = 0f, minV = 1f, maxV = 0f, tilt = 0f, waterLight = 0f, soilLight = 0f, soilGloss = 0f, waterMirror = 0f, soilMirror = 0f;
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, v = (j + 0.5f) / n;
                Color c = color.GetPixelBilinear(u, v);
                if (c.a < 0.95f) continue;
                seen++;
                Color k = gloss.GetPixelBilinear(u, v);
                float g = k.a, light = (c.r + c.g + c.b) / 3f, mirror = (k.r + k.g + k.b) / 3f;
                if (g >= 0.9f)
                {
                    wet++;
                    (minU, maxU, minV, maxV) = (Mathf.Min(minU, u), Mathf.Max(maxU, u), Mathf.Min(minV, v), Mathf.Max(maxV, v));
                    Color r = relief.GetPixelBilinear(u, v);
                    tilt = Mathf.Max(tilt, new Vector2(r.r * 2f - 1f, r.g * 2f - 1f).magnitude);
                    waterLight += light;
                    waterMirror += mirror;
                }
                else
                {
                    dry++;
                    soilLight += light;
                    soilGloss += g;
                    soilMirror += mirror;
                }
            }
            Object.DestroyImmediate(color);
            Object.DestroyImmediate(gloss);
            Object.DestroyImmediate(relief);
            return new Ground
            {
                Water = seen == 0 ? 0f : wet / (float)seen,
                WaterLength = wet == 0 ? 0f : Mathf.Max(maxU - minU, maxV - minV),
                WaterTilt = tilt,
                WaterLight = wet == 0 ? 0f : waterLight / wet,
                SoilLight = dry == 0 ? 0f : soilLight / dry,
                SoilGloss = dry == 0 ? 0f : soilGloss / dry,
                WaterMirror = wet == 0 ? 0f : waterMirror / wet,
                SoilMirror = dry == 0 ? 0f : soilMirror / dry
            };
        }

        /// <summary>La textura tal como se guardó, sin pasar por cómo se importa.</summary>
        private static Texture2D Png(Texture texture)
        {
            var copy = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            Assert.IsTrue(copy.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(texture))), texture.name);
            return copy;
        }
    }
}
