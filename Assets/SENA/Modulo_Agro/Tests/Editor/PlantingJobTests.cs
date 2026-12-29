using NUnit.Framework;

namespace Sena.Modulo.Agro.Tests
{
    /// <summary>
    /// La siembra sin Unity: la zona apta bloquea, la cinta llega a 6 m antes de la estaca, el hoyo llega a 15 cm antes de la
    /// plántula, la bolsa sale antes de sembrar, la planilla se registra bien y las herramientas se guardan limpias. Un error
    /// definitivo deja seguir como si se hubiera hecho.
    /// </summary>
    public sealed class PlantingJobTests
    {
        private PlantingSettings _settings;
        private PlantingJob _job;

        [SetUp]
        public void SetUp()
        {
            _settings = new PlantingSettings();
            _job = new PlantingJob(_settings);
        }

        // ---------- Zona ----------

        [Test]
        public void ZonaPedregosa_NoAvanza()
        {
            Assert.AreEqual(PlantingMistake.Stony, _job.ChooseZone(SoilPlot.Stony));
            Assert.AreEqual(PlantingStage.Zone, _job.Stage);
        }

        [Test]
        public void ZonaEncharcada_NoAvanza()
        {
            Assert.AreEqual(PlantingMistake.Waterlogged, _job.ChooseZone(SoilPlot.Waterlogged));
            Assert.AreEqual(PlantingStage.Zone, _job.Stage);
        }

        [Test]
        public void ZonaSuelta_PasaALaCinta()
        {
            Assert.AreEqual(PlantingMistake.None, _job.ChooseZone(SoilPlot.Loose));
            Assert.AreEqual(PlantingStage.Tape, _job.Stage);
        }

        [Test]
        public void ZonaSuelta_DespuesDeUnaMala_TambienAvanza()
        {
            _job.ChooseZone(SoilPlot.Waterlogged);
            Assert.AreEqual(PlantingMistake.None, _job.ChooseZone(SoilPlot.Loose));
            Assert.AreEqual(PlantingStage.Tape, _job.Stage);
        }

        // ---------- Cinta y estaca ----------

        [Test]
        public void Cinta_NoSeExtiendeAntesDeElegirLaZona()
        {
            Assert.IsFalse(_job.Extend(10.0));
            Assert.AreEqual(0.0, _job.TapeMeters);
        }

        [Test]
        public void Cinta_SeExtiendeHastaLaDistanciaYSeAnclaUnaVez()
        {
            _job.ChooseZone(SoilPlot.Loose);
            Assert.IsFalse(_job.Extend(1.0));
            Assert.AreEqual(_settings.tapeSpeed, _job.TapeMeters, 1e-6);
            Assert.IsFalse(_job.IsTapeAnchored);

            Assert.IsTrue(_job.Extend(10.0));
            Assert.AreEqual(_settings.spacing, _job.TapeMeters, 1e-6);
            Assert.IsTrue(_job.IsTapeAnchored);
            Assert.IsFalse(_job.Extend(1.0), "Ya anclada no vuelve a avisar.");
        }

        [Test]
        public void EstacaConLaCintaCorta_SeRechaza()
        {
            _job.ChooseZone(SoilPlot.Loose);
            _job.Extend(1.0);
            Assert.AreEqual(PlantingMistake.ShortTape, _job.DriveStake());
            Assert.AreEqual(PlantingStage.Tape, _job.Stage);
        }

        [Test]
        public void EstacaConLaCintaAnclada_PasaAlBarreno()
        {
            _job.ChooseZone(SoilPlot.Loose);
            _job.Extend(10.0);
            Assert.AreEqual(PlantingMistake.None, _job.DriveStake());
            Assert.AreEqual(PlantingStage.Drill, _job.Stage);
        }

        // ---------- Hoyo y plántula ----------

        [Test]
        public void PlantulaAntesDeLos15cm_SeRechaza()
        {
            ToDrill();
            _job.Unbag();
            Assert.AreEqual(PlantingMistake.Shallow, _job.PlaceSeedling());
            Assert.AreEqual(PlantingStage.Drill, _job.Stage);
        }

        [Test]
        public void HoyoListo_PasaALaPlantula()
        {
            ToDrill();
            _job.Drilled();
            Assert.AreEqual(PlantingStage.Seedling, _job.Stage);
        }

        [Test]
        public void PlantulaConBolsa_SeRechaza()
        {
            ToSeedling();
            Assert.AreEqual(PlantingMistake.Bagged, _job.PlaceSeedling());
            Assert.AreEqual(PlantingStage.Seedling, _job.Stage);
            Assert.IsTrue(_job.IsBagged);
        }

        [Test]
        public void PlantulaSinBolsa_SeSiembraYPasaATapar()
        {
            ToSeedling();
            Assert.IsTrue(_job.Unbag());
            Assert.IsFalse(_job.Unbag(), "La bolsa ya no está.");
            Assert.AreEqual(PlantingMistake.None, _job.PlaceSeedling());
            Assert.AreEqual(PlantingStage.Cover, _job.Stage);
        }

        [Test]
        public void Tapar_PasaALaPlanilla()
        {
            ToCover();
            _job.Cover();
            Assert.AreEqual(PlantingStage.Record, _job.Stage);
        }

        // ---------- Planilla y guardado ----------

        [Test]
        public void PlanillaEquivocada_SeRechaza()
        {
            ToRecord();
            Assert.AreEqual(PlantingMistake.WrongRecord, _job.Record(false));
            Assert.AreEqual(PlantingStage.Record, _job.Stage);
        }

        [Test]
        public void PlanillaCorrecta_PasaAGuardar()
        {
            ToRecord();
            Assert.AreEqual(PlantingMistake.None, _job.Record(true));
            Assert.AreEqual(PlantingStage.Store, _job.Stage);
        }

        [Test]
        public void HerramientaSucia_SeRechaza()
        {
            ToStore();
            Assert.AreEqual(PlantingMistake.Dirty, _job.Store(false));
            Assert.AreEqual(0, _job.Stored);
        }

        [Test]
        public void LasDosHerramientasLimpias_TerminanLaSiembra()
        {
            ToStore();
            Assert.AreEqual(PlantingMistake.None, _job.Store(true));
            Assert.AreEqual(PlantingStage.Store, _job.Stage);
            Assert.AreEqual(PlantingMistake.None, _job.Store(true));
            Assert.AreEqual(PlantingStage.Done, _job.Stage);
        }

        // ---------- Error definitivo ----------

        [Test]
        public void ErrorDefinitivo_DejaSeguirComoSiSeHubieraHecho()
        {
            _job.ChooseZone(SoilPlot.Loose);
            _job.DriveStake();
            _job.Overrule();
            Assert.AreEqual(PlantingStage.Drill, _job.Stage);
            Assert.IsTrue(_job.IsTapeAnchored);

            _job.PlaceSeedling();
            _job.Overrule();
            Assert.AreEqual(PlantingStage.Cover, _job.Stage);

            _job.Cover();
            _job.Record(false);
            _job.Overrule();
            Assert.AreEqual(PlantingStage.Store, _job.Stage);

            _job.Store(false);
            _job.Overrule();
            Assert.AreEqual(1, _job.Stored);
        }

        [Test]
        public void ConBolsa_ErrorDefinitivo_LaQuitaYSiembra()
        {
            ToSeedling();
            _job.PlaceSeedling();
            _job.Overrule();
            Assert.IsFalse(_job.IsBagged);
            Assert.AreEqual(PlantingStage.Cover, _job.Stage);
        }

        [Test]
        public void ZonaNoApta_NoSePuedePasarPorAlto()
        {
            _job.ChooseZone(SoilPlot.Stony);
            _job.Overrule();
            Assert.AreEqual(PlantingStage.Zone, _job.Stage);
        }

        [Test]
        public void SinErrorPendiente_PasarPorAltoNoHaceNada()
        {
            _job.ChooseZone(SoilPlot.Loose);
            _job.Overrule();
            Assert.AreEqual(PlantingStage.Tape, _job.Stage);
            Assert.IsFalse(_job.IsTapeAnchored);
        }

        // ---------- Guantes ----------

        [Test]
        public void PrimeraHerramientaConGuantes_Cumple()
        {
            _job.WearGloves();
            Assert.AreEqual(GloveCheck.Worn, _job.TouchTool());
            Assert.AreEqual(GloveCheck.None, _job.TouchTool(), "Se juzga solo la primera herramienta.");
        }

        [Test]
        public void PrimeraHerramientaSinGuantes_FallaYPonerselosDespuesCorrige()
        {
            Assert.AreEqual(GloveCheck.Missing, _job.TouchTool());
            Assert.AreEqual(GloveCheck.None, _job.TouchTool());
            Assert.IsTrue(_job.WearGloves(), "Ponérselos después corrige.");
            Assert.IsFalse(_job.WearGloves());
        }

        [Test]
        public void GuantesAntesDeLaHerramienta_NoCuentanComoCorreccion()
        {
            Assert.IsFalse(_job.WearGloves());
            Assert.IsTrue(_job.GlovesWorn);
        }

        private void ToDrill()
        {
            _job.ChooseZone(SoilPlot.Loose);
            _job.Extend(10.0);
            _job.DriveStake();
        }

        private void ToSeedling()
        {
            ToDrill();
            _job.Drilled();
        }

        private void ToCover()
        {
            ToSeedling();
            _job.Unbag();
            _job.PlaceSeedling();
        }

        private void ToRecord()
        {
            ToCover();
            _job.Cover();
        }

        private void ToStore()
        {
            ToRecord();
            _job.Record(true);
        }
    }
}
