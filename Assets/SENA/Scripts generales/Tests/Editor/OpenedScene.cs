using System;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Sena.Tests.Editor
{
    /// <summary>
    /// Escena abierta para una prueba. Si ya estaba abierta en el Editor se usa tal cual y no se cierra,
    /// para no descartar cambios sin guardar; si la abrió la prueba, se cierra sin guardar.
    /// </summary>
    public sealed class OpenedScene : IDisposable
    {
        private readonly bool _owned;

        public Scene Scene { get; }

        public OpenedScene(string path)
        {
            Scene existing = SceneManager.GetSceneByPath(path);
            _owned = !(existing.IsValid() && existing.isLoaded);
            Scene = _owned ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : existing;
        }

        public void Dispose()
        {
            if (_owned && Scene.IsValid() && Scene.isLoaded) EditorSceneManager.CloseScene(Scene, true);
        }
    }
}
