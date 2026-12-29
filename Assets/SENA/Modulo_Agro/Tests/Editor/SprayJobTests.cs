using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sena.Core;

namespace Sena.Modulo.Agro.Tests
{
    /// <summary>La aplicación con bomba de espalda (tarea 4): verificación, dos aplicaciones de 10 s y eventos al azar, sin escena.</summary>
    public sealed class SprayJobTests
    {
        private SpraySettings _settings;
        private List<SprayEvent> _events;

        [SetUp]
        public void SetUp()
        {
            _settings = new SpraySettings();
            _events = new List<SprayEvent>();
        }

        private SprayJob Job(params PlannedInterference[] plan)
        {
            var job = new SprayJob(_settings, plan);
            job.Raised += _events.Add;
            return job;
        }

        private static PlannedInterference Event(string id, double onset = 3.0) => new PlannedInterference(id, onset, 5.0);
        private static PlannedInterference Calm() => new PlannedInterference(SpraySettings.Calm, 1.0, 1.0);

        private bool Saw(SprayEventKind kind) => _events.Any(e => e.Kind == kind);
        private int Count(SprayEventKind kind) => _events.Count(e => e.Kind == kind);

        private void Pump(SprayJob job)
        {
            for (int i = 0; i < _settings.strokes; i++) job.Stroke();
        }

        /// <summary>Tapa, fugas, presión y prueba fuera del surco; deja la boquilla sobre el surco sin apretar.</summary>
        private void Calibrate(SprayJob job)
        {
            job.CheckLid();
            job.CheckLeaks();
            Pump(job);
            job.SetZone(NozzleZone.Test);
            job.PressTrigger();
            job.Tick(_settings.testSeconds + 0.01);
            job.ReleaseTrigger();
            job.SetZone(NozzleZone.Furrow);
        }

        private void Apply(SprayJob job, double seconds)
        {
            job.PressTrigger();
            Tick(job, seconds);
            job.ReleaseTrigger();
        }

        private static void Tick(SprayJob job, double seconds)
        {
            for (double t = 0; t < seconds - 1e-9; t += 0.1) job.Tick(0.1);
        }

        [Test]
        public void Plan_En200Sorteos_SiempreTraeUnEventoPorAplicacionYAlMenosUnaInterferencia()
        {
            IReadOnlyList<string> previous = null;
            for (int seed = 1; seed <= 200; seed++)
            {
                IReadOnlyList<PlannedInterference> plan = SprayJob.Plan(_settings, seed, previous);

                Assert.AreEqual(_settings.applications, plan.Count, $"semilla {seed}");
                Assert.IsTrue(plan.Any(p => p.Id != SpraySettings.Calm), $"semilla {seed}: todo en calma");
                Assert.IsTrue(plan.All(p => p.OnsetSeconds < _settings.applicationSeconds), $"semilla {seed}");
                CollectionAssert.AreNotEqual(previous ?? new string[0], plan.Select(p => p.Id).ToArray(), $"semilla {seed} repitió la combinación");
                previous = plan.Select(p => p.Id).ToArray();
            }
        }

        [Test]
        public void Verificacion_SinTapa_NoCalibra()
        {
            SprayJob job = Job(Calm(), Event("viento"));
            job.CheckLeaks();
            Pump(job);
            job.SetZone(NozzleZone.Test);
            job.PressTrigger();
            job.Tick(_settings.testSeconds + 0.01);

            Assert.IsTrue(job.Tested);
            Assert.IsFalse(job.IsCalibrated);
            Assert.IsFalse(Saw(SprayEventKind.Calibrated));

            job.CheckLid();
            Assert.IsTrue(job.IsCalibrated);
            Assert.AreEqual(1, Count(SprayEventKind.Calibrated));
        }

        [Test]
        public void Verificacion_PruebaSinPresion_NoAvanza()
        {
            SprayJob job = Job(Calm(), Event("viento"));
            job.CheckLid();
            job.CheckLeaks();
            job.SetZone(NozzleZone.Test);
            job.PressTrigger();
            job.Tick(_settings.testSeconds * 3);

            Assert.IsFalse(job.IsSpraying);
            Assert.IsFalse(job.Tested);
            Assert.IsFalse(job.IsCalibrated);
        }

        [Test]
        public void Verificacion_Incompleta_AplicarSobreElSurcoAvisaYNoEmpieza()
        {
            SprayJob job = Job(Calm(), Event("viento"));
            job.CheckLid();
            Pump(job);
            job.SetZone(NozzleZone.Furrow);
            job.PressTrigger();
            Tick(job, _settings.applicationSeconds + 1);

            Assert.AreEqual(1, Count(SprayEventKind.TooEarly));
            Assert.IsFalse(Saw(SprayEventKind.Started));
            Assert.AreEqual(0, job.Applied);
        }

        [Test]
        public void Presion_LlegaALaDeTrabajoConLosBombeosIndicados()
        {
            SprayJob job = Job(Calm(), Event("viento"));
            for (int i = 0; i < _settings.strokes - 1; i++) job.Stroke();
            Assert.IsFalse(job.IsPressurized);

            job.Stroke();
            Assert.IsTrue(job.IsPressurized);
            Assert.AreEqual(1, Count(SprayEventKind.Pressurized));
            Assert.AreEqual(1.0, job.Pressure, 1e-9);
        }

        [Test]
        public void Calma_DosAplicacionesDeDiezSegundos_Termina()
        {
            SprayJob job = Job(Calm(), Calm());
            Calibrate(job);

            Apply(job, _settings.applicationSeconds + 0.2);
            Assert.AreEqual(1, job.Applied);
            Apply(job, _settings.applicationSeconds + 0.2);

            Assert.AreEqual(2, job.Applied);
            Assert.IsTrue(job.IsDone);
            Assert.AreEqual(1, Count(SprayEventKind.Finished));
            Assert.IsFalse(_events.Where(e => e.Kind == SprayEventKind.Applied).Any(e => e.Flawed));
        }

        [Test]
        public void Aplicacion_SinSoltarElGatillo_NoEmpiezaLaSiguiente()
        {
            SprayJob job = Job(Calm(), Calm());
            Calibrate(job);
            job.PressTrigger();
            Tick(job, _settings.applicationSeconds * 2 + 1);

            Assert.AreEqual(1, job.Applied);
            Assert.AreEqual(1, Count(SprayEventKind.Started));
        }

        [Test]
        public void Viento_SoltarAlAparecer_RegistraLaReaccionYLaRepeticionVale()
        {
            SprayJob job = Job(Event("viento", 3.0), Calm());
            Calibrate(job);
            job.PressTrigger();
            Tick(job, 4.0);
            Assert.AreEqual("viento", job.ActiveInterference);
            job.ReleaseTrigger();

            SprayEvent released = _events.Single(e => e.Kind == SprayEventKind.InterferenceReleased);
            Assert.AreEqual("viento", released.InterferenceId);
            Assert.AreEqual(1.0, released.ReactionSeconds, 0.11);

            Tick(job, 6.0);
            Assert.IsNull(job.ActiveInterference);
            Apply(job, _settings.applicationSeconds + 0.2);

            Assert.AreEqual(1, job.Applied);
            Assert.IsFalse(Saw(SprayEventKind.InterferenceIgnored));
            Assert.IsFalse(_events.Single(e => e.Kind == SprayEventKind.Applied).Flawed);
        }

        [Test]
        public void Viento_SeguirAplicando_LaAplicacionSeAvalaConError()
        {
            SprayJob job = Job(Event("paso", 3.0), Calm());
            Calibrate(job);
            Apply(job, _settings.applicationSeconds + 0.2);

            Assert.AreEqual(1, Count(SprayEventKind.InterferenceIgnored));
            Assert.AreEqual(1, job.Applied);
            Assert.IsTrue(_events.Single(e => e.Kind == SprayEventKind.Applied).Flawed);
        }

        [Test]
        public void Boquilla_Obstruida_DejaDeRociarYHayQueDespresurizarYLimpiar()
        {
            SprayJob job = Job(Event(SpraySettings.Blocked, 2.0), Calm());
            Calibrate(job);
            job.PressTrigger();
            Tick(job, 2.5);

            Assert.IsTrue(job.IsBlocked);
            Assert.IsFalse(job.IsSpraying);
            job.ReleaseTrigger();
            Assert.AreEqual(1, Count(SprayEventKind.InterferenceReleased));

            Tick(job, 6.0);
            job.PressTrigger();
            Tick(job, _settings.applicationSeconds + 1);
            job.ReleaseTrigger();
            Assert.AreEqual(0, job.Applied, "Con la boquilla tapada no se aplica.");

            Assert.IsFalse(job.Clean(), "Limpiar con presión no se permite.");
            Assert.AreEqual(1, Count(SprayEventKind.CleanRefused));

            job.Depressurize();
            Assert.IsTrue(job.Clean());
            Assert.IsFalse(job.IsBlocked);
            Assert.AreEqual(1, Count(SprayEventKind.Cleaned));

            Pump(job);
            Apply(job, _settings.applicationSeconds + 0.2);
            Assert.AreEqual(1, job.Applied);
            Assert.IsFalse(_events.Single(e => e.Kind == SprayEventKind.Applied).Flawed);
        }

        [Test]
        public void Boquilla_SeguirApretando_NoCuentaLaAplicacion()
        {
            SprayJob job = Job(Event(SpraySettings.Blocked, 2.0), Calm());
            Calibrate(job);
            Apply(job, _settings.applicationSeconds + 0.2);

            Assert.AreEqual(1, Count(SprayEventKind.InterferenceIgnored));
            Assert.AreEqual(0, job.Applied);
            Assert.IsTrue(job.IsBlocked);
        }

        [Test]
        public void Cara_BoquillaAMenosDe30cm_ErrorUnaVezPorAcercamiento()
        {
            SprayJob job = Job(Calm(), Calm());
            job.SetFaceDistance(0.5);
            job.SetFaceDistance(0.25);
            job.SetFaceDistance(0.2);
            Assert.AreEqual(1, Count(SprayEventKind.TooClose));

            job.SetFaceDistance(0.6);
            job.SetFaceDistance(0.29);
            Assert.AreEqual(2, Count(SprayEventKind.TooClose));
        }

        [Test]
        public void Surco_SalirUnInstante_NoInterrumpe()
        {
            SprayJob job = Job(Calm(), Calm());
            Calibrate(job);
            job.PressTrigger();
            Tick(job, 3.0);
            job.SetZone(NozzleZone.None);
            Tick(job, _settings.furrowGraceSeconds * 0.5);
            job.SetZone(NozzleZone.Furrow);
            Tick(job, _settings.applicationSeconds);

            Assert.IsFalse(Saw(SprayEventKind.Interrupted));
            Assert.AreEqual(1, job.Applied);
        }

        [Test]
        public void Surco_SalirMasQueLaGracia_InterrumpeLaAplicacion()
        {
            SprayJob job = Job(Calm(), Calm());
            Calibrate(job);
            job.PressTrigger();
            Tick(job, 3.0);
            job.SetZone(NozzleZone.None);
            Tick(job, _settings.furrowGraceSeconds + 0.3);

            Assert.AreEqual(1, Count(SprayEventKind.Interrupted));
            Assert.AreEqual(0, job.Applied);
        }

        [Test]
        public void Pausa_CongelaLaAplicacion()
        {
            SprayJob job = Job(Calm(), Calm());
            Calibrate(job);
            job.PressTrigger();
            Tick(job, 3.0);
            job.Pause();
            Tick(job, 30.0);
            Assert.AreEqual(0, job.Applied);
            Assert.IsFalse(job.IsSpraying);

            job.Resume();
            Tick(job, _settings.applicationSeconds - 3.0 + 0.2);
            Assert.AreEqual(1, job.Applied);
        }
    }
}
