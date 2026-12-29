using NUnit.Framework;

namespace Sena.Modulo.Agro.Tests
{
    /// <summary>El pesaje de cantinas: báscula, registro y salida, sin escena.</summary>
    public sealed class CanLedgerTests
    {
        [Test]
        public void Registrar_SinCantinaEnLaBascula_NoRegistraNada()
        {
            var ledger = new CanLedger(3);

            Assert.AreEqual(-1, ledger.Register());
            Assert.IsFalse(ledger.AllRegistered);
        }

        [Test]
        public void Registrar_ConCantinaEnLaBascula_RegistraEsaCantina()
        {
            var ledger = new CanLedger(3);
            ledger.Weigh(1);

            Assert.AreEqual(1, ledger.Register());
            Assert.IsTrue(ledger.IsRegistered(1));
            Assert.IsFalse(ledger.IsRegistered(0));
        }

        [Test]
        public void Registrar_DosVecesLaMisma_SoloCuentaUna()
        {
            var ledger = new CanLedger(3);
            ledger.Weigh(0);
            ledger.Register();

            Assert.AreEqual(-1, ledger.Register());
        }

        [Test]
        public void Registrar_DespuesDeBajarla_NoRegistra()
        {
            var ledger = new CanLedger(3);
            ledger.Weigh(2);
            ledger.ClearScale(2);

            Assert.AreEqual(-1, ledger.Register());
            Assert.IsFalse(ledger.IsRegistered(2));
        }

        [Test]
        public void BajarOtraCantina_NoVaciaLaBascula()
        {
            var ledger = new CanLedger(3);
            ledger.Weigh(0);
            ledger.ClearScale(1);

            Assert.AreEqual(0, ledger.OnScale);
        }

        [Test]
        public void Salida_SinRegistrar_RechazaYCuentaUnaSolaVez()
        {
            var ledger = new CanLedger(3);

            Assert.AreEqual(DispatchAnswer.Refused, ledger.Dispatch(0));
            Assert.AreEqual(DispatchAnswer.RefusedAgain, ledger.Dispatch(0));
            Assert.AreEqual(DispatchAnswer.Refused, ledger.Dispatch(1));
        }

        [Test]
        public void Salida_Registrada_LaRecibe()
        {
            var ledger = new CanLedger(3);
            ledger.Dispatch(0);
            ledger.Weigh(0);
            ledger.Register();

            Assert.AreEqual(DispatchAnswer.Accepted, ledger.Dispatch(0));
        }

        [Test]
        public void TodasRegistradas_SoloConLasTres()
        {
            var ledger = new CanLedger(3);
            for (int can = 0; can < 3; can++)
            {
                Assert.IsFalse(ledger.AllRegistered);
                ledger.Weigh(can);
                ledger.Register();
            }
            Assert.IsTrue(ledger.AllRegistered);
        }

        [Test]
        public void SinCantinas_NoSePuedeCrear()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new CanLedger(0));
        }
    }
}
