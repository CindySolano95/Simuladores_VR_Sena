using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Sena.Core.Tests
{
    public sealed class AnomalyDeckTests
    {
        private static readonly string[] Three = { "M04.T4.HOLLIN", "M04.T4.SONDA", "M04.T4.CONDENSACION" };

        private static AnomalyCatalog Catalog(int perRun, bool required = false, params string[] variants) =>
            new AnomalyCatalog { variants = variants, perRun = perRun, required = required };

        private static AnomalyDeck Deck(int perRun, params string[] variants) => new AnomalyDeck(Catalog(perRun, false, variants));

        // --- Configuración ---

        [Test]
        public void CatalogoVacioSinAnomaliasPedidas_EsValido_YNoSeleccionaNada()
        {
            AnomalyDraw draw = Deck(0).Draw(5);
            Assert.IsEmpty(draw.Variants);
            Assert.IsFalse(draw.RepeatsPrevious);
        }

        [Test]
        public void CatalogoDesactivadoConVariantes_NoSeleccionaNada()
        {
            Assert.IsEmpty(Deck(0, Three).Draw(5).Variants);
        }

        [Test]
        public void CatalogoValido_NoTieneProblemas()
        {
            Assert.IsEmpty(Catalog(1, true, Three).Problems());
        }

        private static IEnumerable<TestCaseData> InvalidCatalogs()
        {
            yield return new TestCaseData(new AnomalyCatalog { variants = null, perRun = 0 }).SetName("SinListaDeVariantes");
            yield return new TestCaseData(Catalog(1)).SetName("CatalogoVacioConAnomaliasPedidas");
            yield return new TestCaseData(Catalog(-1, false, Three)).SetName("CantidadNegativa");
            yield return new TestCaseData(Catalog(4, false, Three)).SetName("MasAnomaliasQueVariantes");
            yield return new TestCaseData(Catalog(1, false, "A", null)).SetName("VarianteNula");
            yield return new TestCaseData(Catalog(1, false, "A", "  ")).SetName("VarianteEnBlanco");
            yield return new TestCaseData(Catalog(1, false, "A", "B", "A")).SetName("VarianteRepetida");
            yield return new TestCaseData(Catalog(0, true, Three)).SetName("TareaQueExigeAnomaliaSinNinguna");
        }

        [TestCaseSource(nameof(InvalidCatalogs))]
        public void CatalogoInvalido_SeReportaConMotivo_YNoSePuedeUsar(AnomalyCatalog catalog)
        {
            Assert.IsNotEmpty(catalog.Problems());
            var error = Assert.Throws<ArgumentException>(() => new AnomalyDeck(catalog));
            StringAssert.Contains(catalog.Problems()[0], error.Message);
        }

        [Test]
        public void SinCatalogo_Falla()
        {
            Assert.Throws<ArgumentNullException>(() => new AnomalyDeck(null));
        }

        [Test]
        public void ElMazoCopiaElCatalogo_CambiosPosterioresNoLoAfectan()
        {
            AnomalyCatalog catalog = Catalog(1, false, "A", "B", "C");
            var deck = new AnomalyDeck(catalog);
            string before = deck.Draw(8).Variants[0];
            catalog.variants[0] = "X";
            catalog.variants[1] = "X";
            catalog.variants[2] = "X";
            catalog.perRun = 0;
            Assert.AreEqual(before, deck.Draw(8).Variants[0]);
        }

        // --- Selección ---

        [Test]
        public void MismaSemillaYMismaAnterior_MismaSeleccion()
        {
            AnomalyDeck deck = Deck(2, Three);
            CollectionAssert.AreEqual(deck.Draw(77).Variants, deck.Draw(77).Variants);
            string[] previous = deck.Draw(77).Variants.ToArray();
            CollectionAssert.AreEqual(deck.Draw(77, previous).Variants, deck.Draw(77, previous).Variants);
        }

        [Test]
        public void SiempreLaMismaCantidad_SinRepetir_YSoloDelCatalogo()
        {
            AnomalyDeck deck = Deck(2, Three);
            for (int seed = 0; seed < 200; seed++)
            {
                IReadOnlyList<string> variants = deck.Draw(seed).Variants;
                Assert.AreEqual(2, variants.Count);
                Assert.AreEqual(2, variants.Distinct().Count(), $"Semilla {seed}");
                CollectionAssert.IsSubsetOf(variants, Three);
            }
        }

        [Test]
        public void VariaEntreEjecuciones_TodasLasVariantesAparecen()
        {
            AnomalyDeck deck = Deck(1, Three);
            var counts = Three.ToDictionary(id => id, _ => 0);
            for (int seed = 0; seed < 300; seed++) counts[deck.Draw(seed).Variants[0]]++;
            foreach (KeyValuePair<string, int> pair in counts)
                Assert.Greater(pair.Value, 60, $"{pair.Key} apareció {pair.Value} de 300 veces; se esperan unas 100 sin ponderar.");
        }

        [Test]
        public void VariasPorEjecucion_CadaCombinacionOrdenadaEsIgualDeProbable()
        {
            AnomalyDeck deck = Deck(2, Three);
            var counts = new Dictionary<string, int>();
            for (int seed = 0; seed < 600; seed++)
            {
                string key = string.Join(">", deck.Draw(seed).Variants);
                counts[key] = counts.TryGetValue(key, out int n) ? n + 1 : 1;
            }
            Assert.AreEqual(6, counts.Count, "Con 2 de 3 hay 6 combinaciones ordenadas posibles.");
            foreach (KeyValuePair<string, int> pair in counts)
                Assert.That(pair.Value, Is.InRange(70, 130), $"{pair.Key} salió {pair.Value} de 600 veces; se esperan unas 100 sin ponderar.");
        }

        [Test]
        public void NoRepiteLaEjecucionAnterior_CuandoHayAlternativas()
        {
            AnomalyDeck deck = Deck(1, Three);
            for (int seed = 0; seed < 200; seed++)
            {
                string previous = Three[seed % 3];
                AnomalyDraw draw = deck.Draw(seed, new[] { previous });
                Assert.AreNotEqual(previous, draw.Variants[0], $"Semilla {seed}");
                Assert.IsFalse(draw.RepeatsPrevious);
            }
        }

        [Test]
        public void NoRepiteLaCombinacionAnterior_AunqueUseTodasLasVariantes()
        {
            AnomalyDeck deck = Deck(3, Three);
            string[] previous = { Three[1], Three[0], Three[2] };
            for (int seed = 0; seed < 200; seed++)
                CollectionAssert.AreNotEqual(previous, deck.Draw(seed, previous).Variants, $"Semilla {seed}");
        }

        [Test]
        public void SinEjecucionAnterior_TodasLasCombinacionesSonPosibles()
        {
            AnomalyDeck deck = Deck(1, Three);
            var seen = new HashSet<string>();
            for (int seed = 0; seed < 50; seed++) seen.Add(deck.Draw(seed, Array.Empty<string>()).Variants[0]);
            Assert.AreEqual(3, seen.Count);
        }

        [Test]
        public void CatalogoUnitario_RepiteSinAlternativa_YLoIndica()
        {
            AnomalyDraw draw = Deck(1, "A").Draw(3, new[] { "A" });
            CollectionAssert.AreEqual(new[] { "A" }, draw.Variants);
            Assert.IsTrue(draw.RepeatsPrevious);
        }

        [Test]
        public void AnteriorConVariantesQueYaNoExisten_NoAfecta()
        {
            AnomalyDraw draw = Deck(1, Three).Draw(4, new[] { "M04.T4.RETIRADA" });
            CollectionAssert.IsSubsetOf(draw.Variants, Three);
            Assert.IsFalse(draw.RepeatsPrevious);
        }

        [Test]
        public void LaSeleccionNoSePuedeModificarDesdeAfuera()
        {
            AnomalyDraw draw = Deck(1, Three).Draw(4);
            Assert.Throws<NotSupportedException>(() => ((IList<string>)draw.Variants)[0] = "X");
        }

        [Test]
        public void RegistraLaSemillaUsada()
        {
            Assert.AreEqual(1234, Deck(1, Three).Draw(1234).Seed);
        }
    }
}
