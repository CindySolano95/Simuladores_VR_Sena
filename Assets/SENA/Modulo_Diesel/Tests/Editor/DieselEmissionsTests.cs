using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Sena.Core;
using Sena.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sena.Modulo.Diesel.Tests
{
    /// <summary>La prueba de emisiones acredita lo que la persona alcanzó a responder, y su humo nace ya como humo normal.</summary>
    public sealed class DieselEmissionsTests
    {
        private const string ScenePath = "Assets/SENA/Modulo_Diesel/Escenas/Modulo4_Diesel_Garaje.unity";
        private const string Response = "MOT.T4.E01";
        private const double Step = 0.1;

        private Scene _scene;
        private EmissionsTestTask _task;
        private ExhaustSmoke _smoke;
        private IReadOnlyList<string> _lastInterferences;

        [SetUp]
        public void OpenGarage()
        {
            _lastInterferences = LastInterferences.Load(EmissionsParameters.LastInterferencesKey);
            _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            _task = InScene<EmissionsTestTask>();
            _smoke = InScene<ExhaustSmoke>();
        }

        [TearDown]
        public void CloseGarage()
        {
            EditorSceneManager.CloseScene(_scene, true);
            LastInterferences.Save(EmissionsParameters.LastInterferencesKey, _lastInterferences);
        }

        [Test]
        public void SiSeAcabaElTiempo_SeAcreditaLaInterferenciaQueSiSeAtendio()
        {
            var context = new Recorder();
            TimedCaptureSession session = Begin(context);
            HoldUntilInterference(session);
            session.Release();

            _task.End(timeUp: true);

            CollectionAssert.Contains(context.Completed, Response);
        }

        [Test]
        public void SiSeAcabaElTiempo_NoSeAcreditaLaInterferenciaSinAtender()
        {
            var context = new Recorder();
            HoldUntilInterference(Begin(context));

            _task.End(timeUp: true);

            CollectionAssert.DoesNotContain(context.Completed, Response);
        }

        [Test]
        public void SiSeAcabaElTiempoSinInterferencias_NoHayRespuestaQueAcreditar()
        {
            var context = new Recorder();
            Begin(context);

            _task.End(timeUp: true);

            CollectionAssert.DoesNotContain(context.Completed, Response);
        }

        /// <summary>Al entrar a la estación el humo ya está en el aire: si naciera con los valores del efecto original, taparía la vista.</summary>
        [Test]
        public void ElHumoGuardadoEnLaEscena_EsElNormal()
        {
            var particles = _smoke.GetComponent<ParticleSystem>();
            var fields = new SerializedObject(_smoke);
            Assert.AreEqual(fields.FindProperty("normalSize").floatValue, particles.main.startSize.constantMax, 1e-4f, "Tamaño");
            Assert.AreEqual(fields.FindProperty("normalRate").floatValue, particles.emission.rateOverTime.constantMax, 1e-4f, "Cantidad");
            Assert.AreEqual(ParticleSystemGradientMode.Color, particles.main.startColor.mode, "Color");
            Assert.AreEqual(fields.FindProperty("normalColor").colorValue, particles.main.startColor.color, "Color");
        }

        private TimedCaptureSession Begin(ITaskContext context)
        {
            // En el editor nadie despierta al humo.
            typeof(ExhaustSmoke).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(_smoke, null);
            _task.Begin(context);
            return (TimedCaptureSession)typeof(EmissionsTestTask).GetField("_session", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(_task);
        }

        private static void HoldUntilInterference(TimedCaptureSession session)
        {
            session.SetArmed(true);
            Assert.IsTrue(session.Press(), "La captura no empezó.");
            for (double held = 0.0; held < 10.0 && session.State == CaptureState.Capturing; held += Step) session.Tick(Step);
            Assert.AreEqual(CaptureState.Interfered, session.State, "No apareció la interferencia.");
        }

        private T InScene<T>() where T : Component =>
            _scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();

        private sealed class Recorder : ITaskContext
        {
            public readonly List<string> Completed = new List<string>();
            public FailOutcome Fail(string eventId, string warning) => FailOutcome.Warned;
            public void Complete(string eventId) => Completed.Add(eventId);
            public bool IsResolved(string eventId) => Completed.Contains(eventId);
            public bool HasEvent(string eventId) => true;
            public void AddEvent(string eventId, EvaluationVariable variable, ErrorType errorType) { }
            public void Notify(string message) { }
            public void Note(string eventId, string detail, float seconds) { }
            public void CheckStep(int step) { }
            public void MoveTo(TaskSpots spots, System.Action arrived) => arrived?.Invoke();
            public void ReportProgress() { }
            public bool AssistanceOn => false;
            public void WaitForSupply() { }
            public void SupplyTaken() { }
        }
    }
}
