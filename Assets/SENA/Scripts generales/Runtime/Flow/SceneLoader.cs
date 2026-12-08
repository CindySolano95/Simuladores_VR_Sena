using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sena.Runtime
{
    /// <summary>Carga escenas por nombre. En el Editor funciona aunque no estén en la lista de compilación.</summary>
    public static class SceneLoader
    {
#if UNITY_EDITOR
        public static bool Exists(string scene) => FindPath(scene) != null;

        public static AsyncOperation Load(string scene) =>
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(FindPath(scene), new LoadSceneParameters(LoadSceneMode.Single));

        private static string FindPath(string scene)
        {
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets($"{scene} t:Scene", new[] { "Assets/SENA" }))
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == scene) return path;
            }
            return null;
        }
#else
        public static bool Exists(string scene) => Application.CanStreamedLevelBeLoaded(scene);
        public static AsyncOperation Load(string scene) => SceneManager.LoadSceneAsync(scene);
#endif
    }
}
