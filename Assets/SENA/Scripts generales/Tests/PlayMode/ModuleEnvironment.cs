#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Sena.Runtime;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Sena.Tests.PlayMode
{
    /// <summary>
    /// Carga la escena de un módulo y deja todo como estaba. Los archivos que escribe la prueba son los que no existían al empezar:
    /// salen de la carpeta de sesiones hacia una de evidencias, y se comprueba que ninguna sesión real cambió.
    /// </summary>
    public class ModuleEnvironment
    {
        private readonly string _scenePath;
        private readonly string _label;
        private readonly float _timeScale = Time.timeScale;
        private readonly float _fixedDeltaTime = Time.fixedDeltaTime;
        private readonly float _maximumDeltaTime = Time.maximumDeltaTime;
        private readonly HashSet<GameObject> _persistentBefore = new HashSet<GameObject>(PersistentObjects());
        private readonly Dictionary<string, (long, DateTime)> _sessionsBefore = Snapshot();
        private readonly string _evidence;
        private Scene _scene;

        /// <param name="label">Código corto del módulo, como «M04»: nombra la carpeta de evidencias y las escenas vacías.</param>
        public ModuleEnvironment(string scenePath, string label, int seed)
        {
            (_scenePath, _label) = (scenePath, label);
            _evidence = Path.Combine(Application.temporaryCachePath, label, Guid.NewGuid().ToString("N").Substring(0, 8));
            UnityEngine.Random.InitState(seed);
            VisitSession.Reset();
        }

        private static string SessionsFolder => Path.Combine(Application.persistentDataPath, "Sesiones");

        /// <summary>Archivos que escribió esta prueba.</summary>
        public string[] OwnFiles() => Snapshot().Keys.Where(f => !_sessionsBefore.ContainsKey(f)).Select(f => Path.Combine(SessionsFolder, f)).ToArray();

        /// <param name="prepare">Ajusta el módulo antes de que empiece, sin tocar la escena guardada.</param>
        public IEnumerator LoadScene(Action<ModuleRunner> prepare = null)
        {
            void Prepare(Scene scene, LoadSceneMode mode) => prepare?.Invoke(HandDriver.Find<ModuleRunner>());
            SceneManager.sceneLoaded += Prepare;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(_scenePath, new LoadSceneParameters(LoadSceneMode.Single));
            SceneManager.sceneLoaded -= Prepare;
            _scene = SceneManager.GetSceneByPath(_scenePath);
            Assert.IsTrue(_scene.isLoaded, $"La escena de {_label} no cargó.");
        }

        /// <summary>Descarga el módulo; al destruirse, la sesión cierra su archivo.</summary>
        public IEnumerator UnloadScene()
        {
            if (!_scene.IsValid() || !_scene.isLoaded) yield break;
            SceneManager.SetActiveScene(SceneManager.CreateScene(_label + "_Vacia_" + Guid.NewGuid().ToString("N")));
            yield return SceneManager.UnloadSceneAsync(_scene);
        }

        public IEnumerator Close()
        {
            yield return UnloadScene();
            Time.timeScale = _timeScale;
            foreach (GameObject created in PersistentObjects().Where(o => !_persistentBefore.Contains(o))) Object.DestroyImmediate(created);
            Time.fixedDeltaTime = _fixedDeltaTime;
            Time.maximumDeltaTime = _maximumDeltaTime;
            VisitSession.Reset();
            MoveOwnFilesToEvidence();
        }

        private void MoveOwnFilesToEvidence()
        {
            Directory.CreateDirectory(_evidence);
            foreach (string file in OwnFiles()) File.Move(file, Path.Combine(_evidence, Path.GetFileName(file)));
            CollectionAssert.AreEquivalent(_sessionsBefore, Snapshot(), "Cambió una sesión que ya existía.");
        }

        /// <summary>Objetos que sobreviven al cambio de escena, como el ajuste de paso físico de Auto Hand.</summary>
        private static IEnumerable<GameObject> PersistentObjects()
        {
            var probe = new GameObject("Sena_Sonda");
            Object.DontDestroyOnLoad(probe);
            GameObject[] roots = probe.scene.GetRootGameObjects();
            Object.DestroyImmediate(probe);
            return roots.Where(r => r != null);
        }

        private static Dictionary<string, (long, DateTime)> Snapshot() =>
            Directory.Exists(SessionsFolder)
                ? new DirectoryInfo(SessionsFolder).GetFiles().ToDictionary(f => f.Name, f => (f.Length, f.LastWriteTimeUtc))
                : new Dictionary<string, (long, DateTime)>();
    }
}
#endif
