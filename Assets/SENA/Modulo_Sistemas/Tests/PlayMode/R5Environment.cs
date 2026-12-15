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

namespace Sena.Modulo.Sistemas.PlayTests
{
    /// <summary>
    /// Deja el entorno como estaba antes de la prueba y aísla lo que la sesión escribe.
    /// Los archivos de la prueba llevan un código de visitante único; nada más se toca.
    /// </summary>
    internal sealed class R5Environment
    {
        public const string ScenePath = "Assets/SENA/Modulo_Sistemas/Escenas/Modulo5_Sistemas.unity";

        private readonly float _timeScale = Time.timeScale;
        private readonly float _fixedDeltaTime = Time.fixedDeltaTime;
        private readonly float _maximumDeltaTime = Time.maximumDeltaTime;
        private readonly UnityEngine.Random.State _random = UnityEngine.Random.state;
        private readonly string _code = VisitSessionAccess.StoredCode;
        private readonly string[] _completed = VisitSessionAccess.CompletedModules;
        private readonly bool _inductionDone = VisitSession.InductionDone;
        private readonly float? _heightOffset = VisitSession.HeightOffset;
        private readonly HashSet<GameObject> _persistentBefore;
        private readonly Dictionary<string, (long, DateTime)> _sessionsBefore;
        private Scene _scene;

        public R5Environment(int seed)
        {
            Marker = "R5-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            _persistentBefore = new HashSet<GameObject>(PersistentObjects());
            _sessionsBefore = Snapshot();
            try
            {
                UnityEngine.Random.InitState(seed);
                VisitSession.Reset();
                VisitSessionAccess.SetCode(Marker);
            }
            catch (InvalidOperationException)
            {
                // El acceso a VisitSession dejó de funcionar (ADR-008): se deja todo como estaba y se informa ese error.
                try { Restore(); }
                catch (InvalidOperationException) { }
                throw;
            }
        }

        /// <summary>Código de visitante de esta prueba; aparece en el nombre de sus archivos.</summary>
        public string Marker { get; }

        public static string SessionsFolder => Path.Combine(Application.persistentDataPath, "Sesiones");

        /// <summary>Carpeta fuera del proyecto donde quedan los archivos de la prueba para revisarlos.</summary>
        public string EvidenceFolder => Path.Combine(Application.temporaryCachePath, "R5", Marker);

        public IEnumerator LoadScene()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            _scene = SceneManager.GetSceneByPath(ScenePath);
            Assert.IsTrue(_scene.isLoaded, "La escena de M05 no cargó.");
        }

        /// <summary>Descarga el módulo; al destruirse, la sesión cierra su archivo.</summary>
        public IEnumerator UnloadScene()
        {
            if (!_scene.IsValid() || !_scene.isLoaded) yield break;
            Scene empty = SceneManager.CreateScene("R5_Vacia_" + Marker);
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(_scene);
        }

        /// <summary>
        /// Cierre común de las pruebas: descarga la escena, restaura el entorno y saca de Sesiones los archivos de la
        /// prueba. Siempre comprueba que ninguna otra sesión cambió, aunque la prueba no haya escrito archivos.
        /// </summary>
        public IEnumerator Close()
        {
            yield return UnloadScene();
            Restore();
            MoveOwnFilesToEvidence();
        }

        /// <summary>Solo los archivos con el código de esta prueba.</summary>
        public string[] OwnFiles() =>
            Directory.Exists(SessionsFolder)
                ? Directory.GetFiles(SessionsFolder).Where(f => Path.GetFileName(f).Contains("_" + Marker + "_")).ToArray()
                : Array.Empty<string>();

        /// <summary>Mueve los archivos propios a la carpeta de evidencias y comprueba que ningún otro cambió.</summary>
        public string[] MoveOwnFilesToEvidence()
        {
            Directory.CreateDirectory(EvidenceFolder);
            var moved = new List<string>();
            foreach (string file in OwnFiles())
            {
                string target = Path.Combine(EvidenceFolder, Path.GetFileName(file));
                File.Move(file, target);
                moved.Add(target);
            }
            Dictionary<string, (long, DateTime)> after = Snapshot();
            CollectionAssert.AreEquivalent(_sessionsBefore.Keys, after.Keys, "Cambió la lista de sesiones existentes.");
            foreach (KeyValuePair<string, (long, DateTime)> item in _sessionsBefore)
                Assert.AreEqual(item.Value, after[item.Key], $"Cambió una sesión existente: {item.Key}");
            return moved.ToArray();
        }

        public void Restore()
        {
            Time.timeScale = _timeScale;
            foreach (GameObject created in PersistentObjects().Where(o => !_persistentBefore.Contains(o)))
                Object.DestroyImmediate(created);
            Time.fixedDeltaTime = _fixedDeltaTime;
            Time.maximumDeltaTime = _maximumDeltaTime;
            UnityEngine.Random.state = _random;
            VisitSession.Reset();
            foreach (string module in _completed) VisitSession.Complete(module);
            VisitSession.InductionDone = _inductionDone;
            VisitSession.HeightOffset = _heightOffset;
            // Al final: si el acceso por reflexión dejó de funcionar (ADR-008), todo lo demás ya quedó restaurado.
            VisitSessionAccess.SetCode(_code);
        }

        /// <summary>Objetos que sobreviven al cambio de escena, como el ajuste de paso físico de Auto Hand.</summary>
        private static IEnumerable<GameObject> PersistentObjects()
        {
            var probe = new GameObject("R5_Sonda");
            Object.DontDestroyOnLoad(probe);
            GameObject[] roots = probe.scene.GetRootGameObjects();
            Object.DestroyImmediate(probe);
            return roots.Where(r => r != null && r != probe);
        }

        private static Dictionary<string, (long, DateTime)> Snapshot() =>
            Directory.Exists(SessionsFolder)
                ? Directory.GetFiles(SessionsFolder).ToDictionary(f => Path.GetFileName(f), f =>
                {
                    var info = new FileInfo(f);
                    return (info.Length, info.LastWriteTimeUtc);
                })
                : new Dictionary<string, (long, DateTime)>();
    }
}
#endif
