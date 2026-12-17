using NUnit.Framework;

namespace Sena.Modulo.Diesel.Tests
{
    /// <summary>Humo del escape: se pone negro con el hollín y, al despejarse, se aclara poco a poco.</summary>
    public sealed class SmokeLevelTests
    {
        private const float Rise = 0.5f;
        private const float Clear = 4f;

        [Test]
        public void AlEmpezar_ElHumoEsElNormal()
        {
            Assert.AreEqual(0f, new SmokeLevel(Rise, Clear).Value);
        }

        [Test]
        public void ConHollin_LlegaANegroEnElTiempoDeSubida()
        {
            var smoke = new SmokeLevel(Rise, Clear);
            smoke.Thicken();
            smoke.Tick(Rise / 2f);
            Assert.AreEqual(0.5f, smoke.Value, 1e-4f);
            smoke.Tick(Rise);
            Assert.AreEqual(1f, smoke.Value);
        }

        [Test]
        public void AlDespejarse_SeAclaraDeFormaGradual()
        {
            var smoke = new SmokeLevel(Rise, Clear);
            smoke.Thicken();
            smoke.Tick(Rise);
            smoke.Clear();
            smoke.Tick(Clear / 4f);
            Assert.AreEqual(0.75f, smoke.Value, 1e-4f);
            smoke.Tick(Clear);
            Assert.AreEqual(0f, smoke.Value);
        }

        [Test]
        public void SiSeDespejaAMitadDeSubida_BajaDesdeDondeIba()
        {
            var smoke = new SmokeLevel(Rise, Clear);
            smoke.Thicken();
            smoke.Tick(Rise / 2f);
            smoke.Clear();
            smoke.Tick(Clear / 4f);
            Assert.AreEqual(0.25f, smoke.Value, 1e-4f);
        }

        [Test]
        public void Reiniciarlo_LoDejaNormalAlInstante()
        {
            var smoke = new SmokeLevel(Rise, Clear);
            smoke.Thicken();
            smoke.Tick(Rise);
            smoke.Reset();
            Assert.AreEqual(0f, smoke.Value);
            smoke.Tick(Rise);
            Assert.AreEqual(0f, smoke.Value);
        }

        [Test]
        public void SinTiempoDeTransicion_CambiaDeInmediato()
        {
            var smoke = new SmokeLevel(0f, 0f);
            smoke.Thicken();
            smoke.Tick(0.01f);
            Assert.AreEqual(1f, smoke.Value);
            smoke.Clear();
            smoke.Tick(0.01f);
            Assert.AreEqual(0f, smoke.Value);
        }

        [Test]
        public void SoloEstaEnTransicionMientrasCambia()
        {
            var smoke = new SmokeLevel(Rise, Clear);
            Assert.IsTrue(smoke.IsSettled);
            smoke.Thicken();
            Assert.IsFalse(smoke.IsSettled);
            smoke.Tick(Rise);
            Assert.IsTrue(smoke.IsSettled);
            smoke.Clear();
            Assert.IsFalse(smoke.IsSettled);
            smoke.Tick(Clear);
            Assert.IsTrue(smoke.IsSettled);
        }
    }
}
