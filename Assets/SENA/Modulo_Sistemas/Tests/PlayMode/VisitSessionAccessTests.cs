#if UNITY_EDITOR
using System;
using NUnit.Framework;
using Sena.Runtime;

namespace Sena.Modulo.Sistemas.PlayTests
{
    /// <summary>Protege la dependencia de R5 con los campos privados de <see cref="VisitSession"/> (ADR-008).</summary>
    public sealed class VisitSessionAccessTests
    {
        [Test]
        public void CamposPrivados_SiguenDisponibles_YLaSesionLosUsa()
        {
            var environment = new R5Environment(0);
            try
            {
                Assert.AreEqual(environment.Marker, VisitSession.Code, "La sesión no usa el código fijado por la prueba.");
                VisitSession.Complete("R5-ACCESO-MOD");
                CollectionAssert.Contains(VisitSessionAccess.CompletedModules, "R5-ACCESO-MOD",
                    "La sesión ya no guarda los módulos completados en el campo que leen las pruebas.");
            }
            finally
            {
                environment.Restore();
            }
        }

        [Test]
        public void CampoQueNoExisteOCambioDeTipo_FallaNombrandoloYLaDecision()
        {
            var missing = Assert.Throws<InvalidOperationException>(() => VisitSessionAccess.Field("_codigo", typeof(string)));
            StringAssert.Contains("«_codigo»", missing.Message);
            StringAssert.Contains("ADR-008", missing.Message);
            Assert.Throws<InvalidOperationException>(() => VisitSessionAccess.Field("_code", typeof(int)));
        }
    }
}
#endif
