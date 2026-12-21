using NUnit.Framework;

namespace Sena.Core.Tests
{
    /// <summary>Con el modo de asistencia, sostener el gatillo trabaja solo sobre lo que se señaló al pulsar.</summary>
    public sealed class PressOwnerTests
    {
        private PressOwner<string> _press;

        [SetUp]
        public void SetUp() => _press = new PressOwner<string>();

        [Test]
        public void SinPulsar_NoTrabaja() => Assert.IsNull(_press.Track("frasco", false));

        [Test]
        public void Sosteniendo_TrabajaSobreLoSenalado()
        {
            Assert.AreEqual("frasco", _press.Track("frasco", true));
            Assert.AreEqual("frasco", _press.Track("frasco", true));
        }

        // Si el pulso tiembla y el rayo se sale un instante, al volver sigue sin tener que soltar.
        [Test]
        public void SiElRayoSeSaleYVuelve_Continua()
        {
            _press.Track("frasco", true);
            Assert.IsNull(_press.Track(null, true));
            Assert.AreEqual("frasco", _press.Track("frasco", true));
        }

        // Barrer la mesa con el gatillo sostenido no puede elegir objetos por accidente.
        [Test]
        public void PasarPorOtroObjetoSinSoltar_NoLoElige()
        {
            _press.Track("frasco", true);
            Assert.IsNull(_press.Track("sonda", true));
            _press.Track("sonda", false);
            Assert.AreEqual("sonda", _press.Track("sonda", true));
        }

        // El gatillo con el que se pulsó «Comenzar» o «Reanudar» no puede elegir lo que hay detrás del panel.
        [Test]
        public void LoPulsadoDesdeAntes_NoCuentaHastaSoltar()
        {
            _press.Forget();
            Assert.IsNull(_press.Track("frasco", true));
            _press.Track("frasco", false);
            Assert.AreEqual("frasco", _press.Track("frasco", true));
            _press.Forget();
            Assert.IsNull(_press.Track("frasco", true));
        }

        [Test]
        public void PulsarAlVacio_NoElige_LoQueSeSenaleDespues()
        {
            _press.Track(null, true);
            Assert.IsNull(_press.Track("frasco", true));
        }
    }
}
