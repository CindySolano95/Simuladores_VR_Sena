using NUnit.Framework;
using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Ambiental.Tests
{
    /// <summary>Lógica del barreno, sin escena: cuánto baja al girarlo y cuándo cuenta como inclinado.</summary>
    public sealed class SoilSampleTests
    {
        private const float Depth = 0.2f, FullTurn = 360f, MaxTilt = 10f;

        private static AugerBoring NewAuger() => new AugerBoring(Depth, FullTurn, MaxTilt);

        [Test]
        public void GirarloDerechoUnaVuelta_LlegaALos20Cm()
        {
            AugerBoring auger = NewAuger();
            int reached = 0;
            auger.Reached += () => reached++;
            for (int i = 0; i < 8; i++) auger.Turn(45f, 0f);
            Assert.AreEqual(Depth, auger.Depth, 1e-4f);
            Assert.IsTrue(auger.IsReached);
            Assert.AreEqual(1, reached);
        }

        [Test]
        public void MediaVuelta_LlegaALaMitad()
        {
            AugerBoring auger = NewAuger();
            auger.Turn(180f, 0f);
            Assert.AreEqual(Depth / 2f, auger.Depth, 1e-4f);
            Assert.IsFalse(auger.IsReached);
        }

        [Test]
        public void GirarloAlReves_NoLoHundeYHayQueRecuperarLoDesenroscado()
        {
            AugerBoring auger = NewAuger();
            auger.Turn(90f, 0f);
            Assert.IsFalse(auger.Turn(-60f, 0f), "Al revés no avanza.");
            Assert.IsFalse(auger.Turn(50f, 0f), "Primero recupera lo que desenroscó.");
            Assert.AreEqual(Depth / 4f, auger.Depth, 1e-4f);
            Assert.IsTrue(auger.Turn(20f, 0f));
            Assert.AreEqual(Depth * 100f / 360f, auger.Depth, 1e-4f);
        }

        [Test]
        public void Inclinado_NoAvanzaYAvisaUnaVezPorInclinacion()
        {
            AugerBoring auger = NewAuger();
            int tilted = 0;
            auger.Tilted += () => tilted++;
            Assert.IsFalse(auger.Turn(90f, MaxTilt + 1f));
            auger.Turn(90f, MaxTilt + 5f);
            Assert.AreEqual(0f, auger.Depth);
            Assert.AreEqual(1, tilted, "Mientras siga inclinado no repite el aviso.");

            auger.Turn(90f, 0f);
            Assert.AreEqual(Depth / 4f, auger.Depth, 1e-4f, "Derecho otra vez, avanza.");
            auger.Turn(90f, MaxTilt + 1f);
            Assert.AreEqual(2, tilted, "Una inclinación nueva avisa otra vez.");
        }

        [Test]
        public void CercaDelLimite_SoloSeVuelveARevisarAlEnderezarloDeVerdad()
        {
            AugerBoring auger = NewAuger();
            int tilted = 0;
            auger.Tilted += () => tilted++;
            auger.Turn(90f, MaxTilt + 1f);
            // La mano tiembla alrededor del límite: no es una inclinación nueva ni cuenta como derecho.
            Assert.IsFalse(auger.Turn(90f, MaxTilt - 1f), "Casi en el límite todavía no avanza.");
            auger.Turn(90f, MaxTilt + 1f);
            Assert.AreEqual(1, tilted, "Temblar alrededor del límite es una sola inclinación.");
            Assert.AreEqual(0f, auger.Depth);
            Assert.IsTrue(auger.Turn(90f, MaxTilt - 4f), "Bien derecho, sigue.");
        }

        [TestCase(0f)]
        [TestCase(90f)]
        [TestCase(180f)]
        [TestCase(-90f)]
        public void RodearLaVarillaConLaMano_NoLaLadea(float turned)
        {
            Vector3 shaft = new Vector3(1f, 1.5f, 2f), start = shaft + new Vector3(0.2f, 0f, 0f);
            Vector3 palm = shaft + Quaternion.AngleAxis(turned, Vector3.up) * (start - shaft);
            Assert.AreEqual(0f, AugerHandle.LeanOf(start, shaft, palm).magnitude, 1e-4f);
        }

        [Test]
        public void TirarDelMangoHaciaAfuera_LoLadea()
        {
            Vector3 shaft = Vector3.zero, start = new Vector3(0.2f, 1.5f, 0f);
            Vector3 lean = AugerHandle.LeanOf(start, shaft, new Vector3(0.5f, 1.8f, 0f));
            Assert.AreEqual(0.3f, lean.magnitude, 1e-4f, "Lo que se alejó de la varilla; lo vertical no cuenta.");
            Assert.Greater(lean.x, 0f, "Se ladea hacia donde se tira.");
        }

        [Test]
        public void TomadoDelCentro_CorrerLaManoLoLadea()
        {
            Vector3 shaft = Vector3.zero, start = new Vector3(0.01f, 1.5f, 0f);
            Assert.AreEqual(0.3f, AugerHandle.LeanOf(start, shaft, new Vector3(0.01f, 1.5f, 0.3f)).magnitude, 0.01f);
        }

        [TestCase(30f)]
        [TestCase(-45f)]
        public void RodearLaVarilla_CuentaComoGiro(float degrees)
        {
            Vector3 shaft = new Vector3(0f, 1f, 0f), before = new Vector3(0.2f, 1.4f, 0f);
            Vector3 after = shaft + Quaternion.AngleAxis(degrees, Vector3.up) * (before - shaft) + Vector3.up * 0.05f;
            Assert.AreEqual(degrees, AugerHandle.OrbitOf(shaft, before, after), 0.01f);
        }

        [Test]
        public void JuntoALaVarilla_RodearlaNoCuenta()
        {
            Vector3 shaft = Vector3.zero;
            Assert.AreEqual(0f, AugerHandle.OrbitOf(shaft, new Vector3(0.01f, 1f, 0f), new Vector3(0f, 1f, 0.01f)));
        }

        [TestCase(0f, 30f, 30f)]
        [TestCase(30f, 0f, 30f)]
        [TestCase(25f, 30f, 30f)]
        [TestCase(-20f, -5f, -20f)]
        public void GirarLaMunecaYRodear_NoSeSuman(float twist, float orbit, float expected)
        {
            // Al rodear la varilla la muñeca también gira: contarlos juntos sería el doble de giro.
            Assert.AreEqual(expected, AugerHandle.TurnOf(twist, orbit), 1e-4f);
        }

        [Test]
        public void YaEnLos20Cm_NoSigueBajandoNiAvisaOtraVez()
        {
            AugerBoring auger = NewAuger();
            int reached = 0, tilted = 0;
            auger.Reached += () => reached++;
            auger.Tilted += () => tilted++;
            auger.Turn(400f, 0f);
            Assert.IsFalse(auger.Turn(90f, 0f));
            auger.Turn(90f, MaxTilt + 1f);
            Assert.AreEqual(Depth, auger.Depth, 1e-4f);
            Assert.AreEqual(1, reached);
            Assert.AreEqual(0, tilted);
        }

        [Test]
        public void ConLaAsistencia_LlegaSinInclinarse()
        {
            AugerBoring auger = NewAuger();
            int reached = 0, tilted = 0;
            auger.Reached += () => reached++;
            auger.Tilted += () => tilted++;
            auger.Turn(60f, 0f);
            auger.Finish();
            auger.Finish();
            Assert.AreEqual(Depth, auger.Depth, 1e-4f);
            Assert.AreEqual(1, reached);
            Assert.AreEqual(0, tilted);
        }

        [TestCase(0.05f, 0f)]
        [TestCase(0.06f, 0f)]
        [TestCase(0.236f, 10f)]
        public void LaInclinacion_SaleDeCuantoSeCorreLaManoMasAllaDelMargen(float lean, float expected)
        {
            // Margen de 6 cm y palanca de 1 m: correr la mano 17,6 cm más allá del margen inclina el barreno 10°.
            Assert.AreEqual(expected, AugerBoring.TiltOf(lean, 0.06f, 1f), 0.05f);
        }
    }
}
