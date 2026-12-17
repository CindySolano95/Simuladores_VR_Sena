using System;
using NUnit.Framework;
using Sena.EditorTools;

namespace Sena.Tests.Editor
{
    public sealed class GrayboxBuildGuardTests
    {
        [TearDown]
        public void TearDown() => GrayboxBuildGuard.Accepted = Array.Empty<string>();

        [Test]
        public void SinExcepcion_RechazaTodoProvisional()
        {
            Assert.AreEqual(new[] { "A", "B" }, GrayboxBuildGuard.NotAccepted(new[] { "A", "B" }));
        }

        [Test]
        public void ConExcepcion_SigueRechazandoLosNoAceptados()
        {
            GrayboxBuildGuard.Accepted = new[] { "A" };
            Assert.AreEqual(new[] { "B" }, GrayboxBuildGuard.NotAccepted(new[] { "A", "B" }));
        }
    }
}
