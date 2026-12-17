using NUnit.Framework;

namespace Sena.Core.Tests
{
    /// <summary>Una copa encaja en el perno solo si baja sobre él desde arriba, como en el taller.</summary>
    public sealed class SocketSeatTests
    {
        private const float Depth = 0.03f;
        private const float Seat = 0.01f;

        private static SocketSeat Lowered()
        {
            var seat = new SocketSeat(Depth, Seat);
            seat.Track(0.045f, true);
            seat.Track(0.02f, true);
            seat.Track(0.005f, true);
            return seat;
        }

        [Test]
        public void AlBajarDesdeArriba_Encaja() => Assert.IsTrue(Lowered().IsSeated);

        [Test]
        public void SiLlegaDeLadoALaAlturaDelPerno_NoEncaja()
        {
            var seat = new SocketSeat(Depth, Seat);
            seat.Track(0.005f, true);
            seat.Track(0.004f, true);
            Assert.IsFalse(seat.IsSeated);
        }

        [Test]
        public void SiBajaMenosDeLoNecesario_NoEncaja()
        {
            var seat = new SocketSeat(Depth, Seat);
            seat.Track(0.025f, true);
            seat.Track(0.005f, true);
            Assert.IsFalse(seat.IsSeated);
        }

        [Test]
        public void AlSalirseDelEje_SeSuelta_YDebeVolverABajar()
        {
            SocketSeat seat = Lowered();
            seat.Track(0.005f, false);
            Assert.IsFalse(seat.IsSeated);
            seat.Track(0.005f, true);
            Assert.IsFalse(seat.IsSeated);
        }

        [Test]
        public void AlLevantarla_SeSuelta_YAlBajarDeNuevo_Encaja()
        {
            SocketSeat seat = Lowered();
            seat.Track(0.05f, true);
            Assert.IsFalse(seat.IsSeated);
            seat.Track(0.005f, true);
            Assert.IsTrue(seat.IsSeated);
        }

        [Test]
        public void EncajadaSigueEncajadaMientrasNoSeLevante()
        {
            SocketSeat seat = Lowered();
            seat.Track(0.012f, true);
            seat.Track(0.002f, true);
            Assert.IsTrue(seat.IsSeated);
        }
    }
}
