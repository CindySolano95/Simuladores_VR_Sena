using NUnit.Framework;
using Sena.Interaction;
using UnityEngine;

namespace Sena.Tests.Editor
{
    /// <summary>
    /// Verter sin Unity: sale lo que se sostiene con la boca hacia abajo, y cae en el recipiente solo si la boca queda sobre
    /// su abertura y no muy por encima.
    /// </summary>
    public sealed class PourTests
    {
        [TestCase(0f, true)]
        [TestCase(50f, true)]
        [TestCase(70f, false)]
        [TestCase(180f, false)]
        public void Vierte_SoloConLaBocaHaciaAbajo(float fromDown, bool expected)
        {
            Vector3 mouthUp = Quaternion.AngleAxis(fromDown, Vector3.right) * Vector3.down;
            Assert.AreEqual(expected, PourGeometry.Tilted(mouthUp, 60f));
        }

        [TestCase(0f, 0.1f, 0f, true)]
        [TestCase(0.25f, 0.1f, 0.05f, true)]
        [TestCase(0.35f, 0.1f, 0f, false)]
        [TestCase(0f, 0.1f, 0.2f, false)]
        [TestCase(0f, 0.6f, 0f, false)]
        [TestCase(0f, -0.1f, 0f, false)]
        public void Cae_SoloSobreLaAbertura(float x, float y, float z, bool expected) =>
            Assert.AreEqual(expected, PourGeometry.Catches(new Vector3(x, y, z), new Vector2(0.3f, 0.12f), 0.5f));
    }
}
