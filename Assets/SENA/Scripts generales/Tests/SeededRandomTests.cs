using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Sena.Core.Tests
{
    public sealed class SeededRandomTests
    {
        private static int[] Draw(SeededRandom random, int count, int max) =>
            Enumerable.Range(0, count).Select(_ => random.Next(max)).ToArray();

        [Test]
        public void MismaSemilla_MismaSecuencia()
        {
            CollectionAssert.AreEqual(Draw(new SeededRandom(42), 50, 1000), Draw(new SeededRandom(42), 50, 1000));
        }

        [Test]
        public void SemillasDistintas_SecuenciasDistintas()
        {
            CollectionAssert.AreNotEqual(Draw(new SeededRandom(1), 20, 1000), Draw(new SeededRandom(2), 20, 1000));
        }

        [Test]
        public void ConservaLaSemillaParaRegistrarla()
        {
            Assert.AreEqual(-7, new SeededRandom(-7).Seed);
        }

        /// <summary>
        /// Una semilla guardada debe reproducir la misma sesión aunque cambie la versión de Unity o de .NET.
        /// Por eso el generador es propio (SplitMix64) y se fija con los valores de referencia del algoritmo.
        /// </summary>
        [Test]
        public void Secuencia_CoincideConElAlgoritmoDeReferencia()
        {
            var random = new SeededRandom(1234567);
            ulong[] expected =
            {
                6457827717110365317UL, 3203168211198807973UL, 9817491932198370423UL,
                4593380528125082431UL, 16408922859458223821UL
            };
            foreach (ulong value in expected) Assert.AreEqual(value, random.NextUInt64());
        }

        [Test]
        public void Next_QuedaEnElRango_YRecorreTodosLosValores()
        {
            var random = new SeededRandom(3);
            var seen = new HashSet<int>();
            for (int i = 0; i < 2000; i++)
            {
                int value = random.Next(3, 8);
                Assert.That(value, Is.InRange(3, 7));
                seen.Add(value);
            }
            Assert.AreEqual(5, seen.Count);
        }

        [Test]
        public void Next_ConUnSoloValorPosible_LoDevuelve()
        {
            Assert.AreEqual(0, new SeededRandom(9).Next(1));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Next_ConMaximoNoPositivo_Falla(int max)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SeededRandom(1).Next(max));
        }

        [Test]
        public void Next_ConRangoVacio_Falla()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SeededRandom(1).Next(5, 5));
        }

        [Test]
        public void Next_ConRangoMayorQueIntMax_NoDesborda()
        {
            var random = new SeededRandom(13);
            bool negative = false, positive = false;
            for (int i = 0; i < 200; i++)
            {
                int value = random.Next(int.MinValue, int.MaxValue);
                Assert.Less(value, int.MaxValue);
                negative |= value < 0;
                positive |= value > 0;
            }
            Assert.IsTrue(negative && positive, "Debe cubrir todo el rango, no solo una mitad.");
        }

        [Test]
        public void NextDouble_QuedaEntreCeroYUno()
        {
            var random = new SeededRandom(11);
            for (int i = 0; i < 2000; i++) Assert.That(random.NextDouble(), Is.GreaterThanOrEqualTo(0.0).And.LessThan(1.0));
        }

        [Test]
        public void Derive_EsEstable_YSeparaLosFlujos()
        {
            int t2 = SeededRandom.Derive(500, "M04.T2");
            Assert.AreEqual(t2, SeededRandom.Derive(500, "M04.T2"));
            Assert.AreNotEqual(t2, SeededRandom.Derive(500, "M04.T4"));
            Assert.AreNotEqual(t2, SeededRandom.Derive(501, "M04.T2"));
        }

        /// <summary>
        /// Fija la derivación: si cambia, las semillas registradas ya no reproducen las sesiones.
        /// No usa string.GetHashCode, que en .NET varía entre ejecuciones.
        /// </summary>
        [Test]
        public void Derive_ValorFijadoParaReproducirSesionesGuardadas()
        {
            Assert.AreEqual(DeriveGolden, SeededRandom.Derive(500, "M04.T4"));
        }

        private const int DeriveGolden = 1748454988;

        [Test]
        public void Derive_ConFlujoVacio_Falla()
        {
            Assert.Throws<ArgumentException>(() => SeededRandom.Derive(1, " "));
        }

        [Test]
        public void NewSeed_CambiaEntreEjecuciones()
        {
            var seeds = new HashSet<int>();
            for (int i = 0; i < 20; i++) seeds.Add(SeededRandom.NewSeed());
            Assert.Greater(seeds.Count, 1);
        }
    }
}
