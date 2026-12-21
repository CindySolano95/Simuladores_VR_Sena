#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autohand;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Sena.Modulo.Ambiental.PlayTests
{
    /// <summary>Se entra a la escena y se recorren todas las paradas, de pie y sentado, sin escribir resultados.</summary>
    [Category("M01")]
    public sealed class AmbientalTourTests
    {
        private const string ScenePath = "Assets/SENA/Modulo_Ambiental/Escenas/Modulo1_Ambiental.unity";
        private const float ComfortableEyes = 1.4f;
        private const float Timeout = 15f;

        private string[] _sessionsBefore;
        private Scene _scene;
        private StationTour _tour;
        private DialogPanel _panel;
        private AutoHandRig _rig;
        private AutoHandPlayer _player;

        private static string[] Sessions()
        {
            string folder = Path.Combine(Application.persistentDataPath, "Sesiones");
            return Directory.Exists(folder)
                ? new DirectoryInfo(folder).GetFiles().Select(f => $"{f.Name} {f.Length} {f.LastWriteTimeUtc.Ticks}").ToArray()
                : Array.Empty<string>();
        }

        [UnitySetUp]
        public IEnumerator OpenScene()
        {
            _sessionsBefore = Sessions();
            VisitSession.Reset();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            _scene = SceneManager.GetSceneByPath(ScenePath);
            _tour = Object.FindAnyObjectByType<StationTour>();
            _panel = Object.FindAnyObjectByType<DialogPanel>();
            _rig = Object.FindAnyObjectByType<AutoHandRig>();
            _player = Object.FindAnyObjectByType<AutoHandPlayer>();
        }

        [UnityTearDown]
        public IEnumerator CloseScene()
        {
            SceneManager.SetActiveScene(SceneManager.CreateScene("M01_Vacia_" + Guid.NewGuid().ToString("N")));
            yield return SceneManager.UnloadSceneAsync(_scene);
            VisitSession.Reset();
            CollectionAssert.AreEquivalent(_sessionsBefore, Sessions(), "El recorrido no evalúa: no debe crear ni cambiar resultados.");
        }

        [UnityTest]
        public IEnumerator DePie_RecorreTodasLasParadasYVuelveAEmpezar() => WalkAround(1.65f, 1.65f);

        [UnityTest]
        public IEnumerator Sentado_RecorreTodasLasParadasYVuelveAEmpezar() => WalkAround(1.15f, ComfortableEyes);

        private IEnumerator WalkAround(float realEyes, float expectedEyes)
        {
            StandUp(realEyes);
            var visited = new List<int>();
            int stops = Object.FindObjectsByType<StationStop>().Length;
            for (int i = 0; i <= stops; i++)
            {
                yield return Until(() => _panel.IsVisible, $"el panel de la parada {i + 1}");
                StationStop stop = _tour.Current;
                visited.Add(stop.Station);
                Vector3 offset = Vector3.ProjectOnPlane(_rig.Head.position - stop.PlayerSpot.position, Vector3.up);
                Assert.Less(offset.magnitude, 0.03f, $"{stop.name}: la persona no quedó en su lugar.");
                Assert.AreEqual(expectedEyes, _rig.Head.position.y - stop.PlayerSpot.position.y, 0.02f, $"{stop.name}: altura de los ojos.");
                Assert.Less(Vector3.ProjectOnPlane(_panel.transform.position - stop.PanelSpot.position, Vector3.up).magnitude, 0.01f, $"{stop.name}: el panel no está en su lugar.");
                _panel.Accept();
                yield return Until(() => !_panel.IsVisible, $"que se cierre el panel de {stop.name}");
            }
            CollectionAssert.AreEqual(new[] { 1, 2, 2, 3, 3, 3, 4, 5, 1 }, visited);
        }

        /// <summary>Lo que hace el visor: ubica la cabeza sobre el piso del cuarto.</summary>
        private void StandUp(float eyes)
        {
            Transform room = _player.trackingContainer;
            _rig.Head.SetPositionAndRotation(room.TransformPoint(Vector3.up * eyes), room.rotation);
        }

        private static IEnumerator Until(Func<bool> condition, string what)
        {
            float end = Time.realtimeSinceStartup + Timeout;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"Tiempo agotado esperando: {what}");
                yield return null;
            }
        }
    }
}
#endif
