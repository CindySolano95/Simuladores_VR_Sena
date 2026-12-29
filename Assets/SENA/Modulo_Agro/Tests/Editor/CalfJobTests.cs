using NUnit.Framework;
using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Agro.Tests
{
    /// <summary>
    /// Los terneros sin Unity (tarea 3): se elige al débil, se llega por el costado, se atiende el peligro del corral, la
    /// temperatura se toma con guantes y sin mover el termómetro, se registra, se vacía el comedero antes de servir 2 kg con
    /// la tara y el termómetro se guarda limpio. Un error definitivo deja seguir como si se hubiera hecho; los guantes y el
    /// comedero sin vaciar no se pasan por alto.
    /// </summary>
    public sealed class CalfJobTests
    {
        private CalfSettings _settings;
        private CalfJob _job;

        [SetUp]
        public void SetUp()
        {
            _settings = new CalfSettings();
            _job = new CalfJob(_settings);
        }

        /// <summary>Lleva la tarea hasta la etapa pedida, haciendo bien lo anterior.</summary>
        private void ReachStage(CalfStage stage)
        {
            if (stage == CalfStage.Choose) return;
            _job.Choose(CalfPick.Weak);
            if (stage == CalfStage.Approach) return;
            _job.Approach(ApproachSide.Side);
            if (stage == CalfStage.Hazard) return;
            _job.Inspect(true);
            if (stage == CalfStage.Temperature) return;
            _job.WearGloves();
            _job.TouchThermometer();
            _job.Measured();
            if (stage == CalfStage.Record) return;
            _job.Record(true);
            if (stage == CalfStage.Feed) return;
            _job.Empty();
            _job.Scale.Place(true);
            _job.Scale.Tare();
            _job.PourIntoBucket(_settings.ration);
            _job.Serve();
            Assert.AreEqual(stage, _job.Stage, "La preparación no llegó a la etapa pedida.");
        }

        // ---------- Elegir al ternero ----------

        [TestCase(CalfPick.Active)]
        [TestCase(CalfPick.Third)]
        public void UnTerneroSano_NoAvanza(CalfPick pick)
        {
            Assert.AreEqual(CalfMistake.WrongCalf, _job.Choose(pick));
            Assert.AreEqual(CalfStage.Choose, _job.Stage);
        }

        [Test]
        public void ElTerneroDebil_PasaAlAcercamiento()
        {
            Assert.AreEqual(CalfMistake.None, _job.Choose(CalfPick.Weak));
            Assert.AreEqual(CalfStage.Approach, _job.Stage);
        }

        [Test]
        public void ElegirMalDosVeces_DejaSeguirConElDebil()
        {
            _job.Choose(CalfPick.Active);
            _job.Overrule();
            Assert.AreEqual(CalfStage.Approach, _job.Stage);
        }

        // ---------- Acercamiento ----------

        [TestCase(ApproachSide.Behind, CalfMistake.FromBehind)]
        [TestCase(ApproachSide.Front, CalfMistake.FromFront)]
        public void PorDetrasOdeFrente_NoAvanza(ApproachSide side, CalfMistake expected)
        {
            ReachStage(CalfStage.Approach);
            Assert.AreEqual(expected, _job.Approach(side));
            Assert.AreEqual(CalfStage.Approach, _job.Stage);
        }

        [Test]
        public void PorElCostado_PasaARevisarElCorral()
        {
            ReachStage(CalfStage.Approach);
            Assert.AreEqual(CalfMistake.None, _job.Approach(ApproachSide.Side));
            Assert.AreEqual(CalfStage.Hazard, _job.Stage);
        }

        [Test]
        public void AcercarseAntesDeElegir_NoCuenta()
        {
            Assert.AreEqual(CalfMistake.None, _job.Approach(ApproachSide.Behind));
            Assert.AreEqual(CalfStage.Choose, _job.Stage);
        }

        [Test]
        public void PorDetrasDosVeces_DejaSeguir()
        {
            ReachStage(CalfStage.Approach);
            _job.Approach(ApproachSide.Behind);
            _job.Overrule();
            Assert.AreEqual(CalfStage.Hazard, _job.Stage);
        }

        /// <summary>D6: se mide con la posición del visor respecto al eje del animal, desde donde mira su cabeza.</summary>
        [TestCase(1f, 0f, ApproachSide.Front)]
        [TestCase(0.7f, 0.7f, ApproachSide.Side)]
        [TestCase(0f, 1f, ApproachSide.Side)]
        [TestCase(-0.3f, -1f, ApproachSide.Side)]
        [TestCase(-1f, 0.2f, ApproachSide.Behind)]
        [TestCase(-1f, -0.5f, ApproachSide.Behind)]
        public void ElLado_SeMideDesdeLaCabeza(float ahead, float aside, ApproachSide expected)
        {
            Vector3 head = new Vector3(-0.94f, 0f, -0.34f);
            Vector3 right = Vector3.Cross(Vector3.up, head);
            Vector3 toVisor = head * ahead + right * aside + Vector3.up * 1.2f;
            Assert.AreEqual(expected, CalfApproach.Classify(head, toVisor, _settings.sideFrom, _settings.sideTo));
        }

        // ---------- Peligro del corral ----------

        [Test]
        public void SenalarPisoLimpio_NoAvanza()
        {
            ReachStage(CalfStage.Hazard);
            Assert.AreEqual(CalfMistake.ClearFloor, _job.Inspect(false));
            Assert.AreEqual(CalfStage.Hazard, _job.Stage);
        }

        [Test]
        public void SenalarElPeligro_PasaALaTemperatura()
        {
            ReachStage(CalfStage.Hazard);
            Assert.AreEqual(CalfMistake.None, _job.Inspect(true));
            Assert.AreEqual(CalfStage.Temperature, _job.Stage);
        }

        [Test]
        public void SenalarMalDosVeces_DejaSeguir()
        {
            ReachStage(CalfStage.Hazard);
            _job.Inspect(false);
            _job.Overrule();
            Assert.AreEqual(CalfStage.Temperature, _job.Stage);
        }

        // ---------- Guantes y temperatura ----------

        [Test]
        public void SinGuantes_ElTermometroNoSeToma_YNoSePasaPorAlto()
        {
            ReachStage(CalfStage.Temperature);
            Assert.AreEqual(CalfMistake.NoGloves, _job.TouchThermometer());
            _job.Overrule();
            Assert.AreEqual(CalfMistake.NoGloves, _job.TouchThermometer(), "Los guantes bloquean: un error definitivo no los da por puestos.");
            _job.Measured();
            Assert.AreEqual(CalfStage.Temperature, _job.Stage, "Sin guantes no hay lectura.");
        }

        [Test]
        public void PonerseLosGuantesDespues_CorrigeYDejaMedir()
        {
            ReachStage(CalfStage.Temperature);
            _job.TouchThermometer();
            Assert.IsTrue(_job.WearGloves(), "Corrige haber tomado el termómetro sin guantes.");
            Assert.AreEqual(CalfMistake.None, _job.TouchThermometer());
            _job.Measured();
            Assert.AreEqual(CalfStage.Record, _job.Stage);
            Assert.IsTrue(_job.IsThermometerDirty, "El termómetro usado queda sucio.");
        }

        [Test]
        public void GuantesAntesDeTocar_NoEsUnaCorreccion()
        {
            Assert.IsFalse(_job.WearGloves());
            Assert.IsTrue(_job.GlovesWorn);
            Assert.IsFalse(_job.WearGloves(), "Ponérselos dos veces no cuenta.");
        }

        /// <summary>Lejos de la silueta no mide; movido, la lectura empieza de nuevo; quieto en la silueta, avanza.</summary>
        [TestCase(0.2f, 0f, ProbeContact.Outside)]
        [TestCase(0.02f, 0.5f, ProbeContact.Touching)]
        [TestCase(0.02f, 0.03f, ProbeContact.Clear)]
        public void ElTermometro_SeJuzgaPorDistanciaYQuietud(float distance, float speed, ProbeContact expected) =>
            Assert.AreEqual(expected, ThermometerContact.Classify(distance, _settings.tipRadius, speed, _settings.steadySpeed));

        // ---------- Planilla ----------

        [Test]
        public void PlanillaMal_NoAvanza_YDosVecesDejaSeguir()
        {
            ReachStage(CalfStage.Record);
            Assert.AreEqual(CalfMistake.WrongRecord, _job.Record(false));
            Assert.AreEqual(CalfStage.Record, _job.Stage);
            _job.Overrule();
            Assert.AreEqual(CalfStage.Feed, _job.Stage);
        }

        // ---------- Comedero y báscula ----------

        [Test]
        public void ServirSinVaciarElComedero_SeRechaza_YNoSePasaPorAlto()
        {
            ReachStage(CalfStage.Feed);
            _job.Scale.Place(true);
            _job.Scale.Tare();
            _job.PourIntoBucket(_settings.ration);
            Assert.AreEqual(CalfMistake.NotEmptied, _job.Serve());
            _job.Overrule();
            Assert.AreEqual(CalfStage.Feed, _job.Stage, "Servir encima bloquea: hay que vaciar primero.");
            Assert.AreEqual(_settings.ration, _job.Scale.Contents, 1e-6, "Lo servido sigue en el balde.");
            _job.Empty();
            Assert.AreEqual(CalfMistake.None, _job.Serve());
            Assert.AreEqual(CalfStage.Store, _job.Stage);
        }

        [Test]
        public void SinTara_LaBasculaPesaTambienElBalde()
        {
            _job.Scale.Place(true);
            Assert.AreEqual(_settings.bucketKilograms, _job.Scale.Reading, 1e-6);
            Assert.IsTrue(_job.Scale.Tare());
            Assert.AreEqual(0.0, _job.Scale.Reading, 1e-6);
            _job.PourIntoBucket(0.5);
            Assert.AreEqual(0.5, _job.Scale.Reading, 1e-6);
        }

        [Test]
        public void LaTara_PideElBaldeSobreLaBascula()
        {
            Assert.IsFalse(_job.Scale.Tare());
            Assert.IsFalse(_job.Scale.Tared);
        }

        [Test]
        public void FueraDeLaBascula_NoSeSirveEnElBalde()
        {
            _job.PourIntoBucket(1.0);
            Assert.AreEqual(0.0, _job.Scale.Contents, 1e-6);
        }

        [Test]
        public void ServirSinTara_SeRechaza()
        {
            ReachStage(CalfStage.Feed);
            _job.Empty();
            _job.Scale.Place(true);
            // Sin tara la pantalla llega a 2 kg con el balde incluido.
            _job.PourIntoBucket(_settings.ration - _settings.bucketKilograms);
            Assert.AreEqual(_settings.ration, _job.Scale.Reading, 1e-6);
            Assert.AreEqual(CalfMistake.NoTare, _job.Serve());
            Assert.AreEqual(CalfStage.Feed, _job.Stage);
        }

        [Test]
        public void ServirMenosDeLaRacion_SeRechaza()
        {
            ReachStage(CalfStage.Feed);
            _job.Empty();
            _job.Scale.Place(true);
            _job.Scale.Tare();
            _job.PourIntoBucket(_settings.ration - 3 * _settings.tolerance);
            Assert.AreEqual(CalfMistake.Short, _job.Serve());
        }

        [TestCase(-0.09)]
        [TestCase(0.0)]
        [TestCase(0.09)]
        public void ServirDosKilosConTolerancia_Avanza(double offset)
        {
            ReachStage(CalfStage.Feed);
            _job.Empty();
            _job.Scale.Place(true);
            _job.Scale.Tare();
            _job.PourIntoBucket(_settings.ration + offset);
            Assert.AreEqual(CalfMistake.None, _job.Serve());
            Assert.AreEqual(CalfStage.Store, _job.Stage);
            Assert.AreEqual(0.0, _job.Scale.Contents, 1e-6, "Lo servido pasa al comedero.");
        }

        [Test]
        public void PasarseDeLaRacion_EsDesperdicio_UnaSolaVezPorVertido()
        {
            ReachStage(CalfStage.Feed);
            _job.Scale.Place(true);
            _job.Scale.Tare();
            Assert.AreEqual(CalfMistake.None, _job.PourIntoBucket(_settings.ration));
            Assert.AreEqual(CalfMistake.Waste, _job.PourIntoBucket(0.2));
            Assert.AreEqual(CalfMistake.None, _job.PourIntoBucket(0.2), "El aviso sale al pasarse, no en cada instante.");
        }

        [Test]
        public void DesperdicioDefinitivo_DejaLaRacionJusta()
        {
            ReachStage(CalfStage.Feed);
            _job.Empty();
            _job.Scale.Place(true);
            _job.Scale.Tare();
            _job.PourIntoBucket(_settings.ration + 0.5);
            _job.Overrule();
            Assert.AreEqual(_settings.ration, _job.Scale.Contents, 1e-6);
            Assert.AreEqual(CalfMistake.None, _job.Serve());
        }

        [Test]
        public void VaciarElBalde_DevuelveLoServido()
        {
            _job.Scale.Place(true);
            _job.PourIntoBucket(1.0);
            _job.Scale.Empty();
            Assert.AreEqual(0.0, _job.Scale.Contents, 1e-6);
        }

        // ---------- Termómetro al kit ----------

        [Test]
        public void GuardarElTermometroSucio_SeRechaza_YDosVecesDejaTerminar()
        {
            ReachStage(CalfStage.Store);
            Assert.AreEqual(CalfMistake.Dirty, _job.Store());
            Assert.AreEqual(CalfStage.Store, _job.Stage);
            _job.Overrule();
            Assert.AreEqual(CalfStage.Done, _job.Stage);
        }

        [Test]
        public void GuardarElTermometroLimpio_Termina()
        {
            ReachStage(CalfStage.Store);
            _job.CleanThermometer();
            Assert.IsFalse(_job.IsThermometerDirty);
            Assert.AreEqual(CalfMistake.None, _job.Store());
            Assert.AreEqual(CalfStage.Done, _job.Stage);
        }

        [Test]
        public void LosValoresPorDefecto_SonLosDelPlan()
        {
            Assert.AreEqual(2.0, _settings.ration, 1e-6);
            Assert.AreEqual(0.1, _settings.tolerance, 1e-6);
            Assert.AreEqual(5f, _settings.measureSeconds);
            Assert.AreEqual(38.5f, _settings.temperature);
            CollectionAssert.IsEmpty(_settings.hazards.Problems());
            Assert.AreEqual(1, _settings.hazards.perRun);
            Assert.IsTrue(_settings.hazards.required, "En cada ejecución aparece un peligro.");
        }
    }
}
