using System.Linq;
using NUnit.Framework;
using UnityRandom = UnityEngine.Random;

namespace Sena.Core.Tests
{
    /// <summary>El azar de las anomalías es independiente del estado global de Unity, en ambos sentidos.</summary>
    public sealed class AnomalyDeckUnityTests
    {
        private UnityRandom.State _saved;

        [SetUp]
        public void SetUp() => _saved = UnityRandom.state;

        [TearDown]
        public void TearDown() => UnityRandom.state = _saved;

        [Test]
        public void ElegirAnomalias_NoConsumeNiDependeDeUnityRandom()
        {
            var deck = new AnomalyDeck(new AnomalyCatalog { variants = new[] { "A", "B", "C" }, perRun = 2 });

            UnityRandom.InitState(1);
            UnityRandom.State before = UnityRandom.state;
            string[] first = deck.Draw(99).Variants.ToArray();
            Assert.AreEqual(before, UnityRandom.state, "Elegir anomalías alteró el estado de UnityEngine.Random.");

            UnityRandom.InitState(2);
            string[] second = deck.Draw(99).Variants.ToArray();
            CollectionAssert.AreEqual(first, second, "La selección cambió con el estado global de Unity.");
        }
    }
}
