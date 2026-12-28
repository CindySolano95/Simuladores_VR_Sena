using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sena.Runtime;
using Sena.Tests.Editor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Sena.Modulo.Sistemas.Tests
{
    /// <summary>
    /// Desde el puesto de cada estación, con la oclusión horneada encendida, se ve lo mismo que sin ella.
    /// Falla si el horneado esconde algo visible, como pasaba con la mesa de alistamiento en el visor:
    /// el contenido de las estaciones que comparten lugar y el cubo que envuelve el taller tapaban aunque no se vieran.
    /// Solo lee: devuelve el contenido de cada estación como estaba y no guarda la escena.
    /// </summary>
    public sealed class SistemasVisibilityTests
    {
        private const string ScenePath = "Assets/SENA/Modulo_Sistemas/Escenas/Modulo5_Sistemas.unity";
        private const int Width = 256, Height = 192;
        /// <summary>Medio por ciento de la imagen: más que eso ya es un objeto que falta.</summary>
        private const int MaxDifferentPixels = Width * Height / 200;

        private static readonly float[] Offsets = { -0.5f, 0f, 0.5f };
        private static readonly float[] Heights = { 1.2f, 1.6f };
        private static readonly float[] Turns = { -40f, 0f, 40f };

        private OpenedScene _opened;
        private Scene _previousActive;

        [OneTimeSetUp]
        public void Open()
        {
            _previousActive = SceneManager.GetActiveScene();
            _opened = new OpenedScene(ScenePath);
            // La oclusión horneada que se usa es la de la escena activa.
            SceneManager.SetActiveScene(_opened.Scene);
            // El primer render tras abrir la escena sale incompleto: se descarta.
            Render(Vector3.up, Vector3.up + Vector3.forward, false);
        }

        [OneTimeTearDown]
        public void Close()
        {
            if (_previousActive.IsValid() && _previousActive.isLoaded) SceneManager.SetActiveScene(_previousActive);
            _opened?.Dispose();
        }

        private static IEnumerable<string> Stations() => new[] { "T1 Alistamiento", "T2 Instalacion", "T3 Mantenimiento", "T4 Conexion", "T5 Cierre" };

        [TestCaseSource(nameof(Stations))]
        public void ConOclusion_SeVeLoMismoQueSinElla(string station)
        {
            TaskController[] tasks = SceneAudit.AllComponents<TaskController>(_opened.Scene).ToArray();
            TaskController task = tasks.Single(t => t.name == station);
            Dictionary<GameObject, bool> before = tasks.SelectMany(t => t.Content).Distinct().ToDictionary(g => g, g => g.activeSelf);
            try
            {
                // Como en el juego: solo el contenido de la estación en curso.
                foreach (TaskController other in tasks.Where(t => t != task)) SetContent(other, false);
                SetContent(task, true);

                Renderer table = task.GetComponentsInChildren<Renderer>(false)
                    .Single(r => r.transform.parent != null && r.transform.parent.name == "TableWork");
                var wrong = new List<string>();
                foreach (float dx in Offsets)
                foreach (float dz in Offsets)
                foreach (float height in Heights)
                foreach (float turn in Turns)
                {
                    Vector3 eye = task.PlayerSpot.position + new Vector3(dx, height, dz);
                    Vector3 look = eye + Quaternion.AngleAxis(turn, Vector3.up) * (table.bounds.center - eye);
                    int different = Different(Render(eye, look, true), Render(eye, look, false));
                    if (different > MaxDifferentPixels) wrong.Add($"({dx}, {height}, {dz}) giro {turn}°: {different} píxeles");
                }
                Assert.IsEmpty(wrong, $"En {station} la oclusión esconde partes visibles (la mesa, paredes o estantes):\n" + string.Join("\n", wrong));
            }
            finally
            {
                foreach (KeyValuePair<GameObject, bool> pair in before) pair.Key.SetActive(pair.Value);
            }
        }

        private static void SetContent(TaskController task, bool active)
        {
            foreach (GameObject item in task.Content) item.SetActive(active);
        }

        private static int Different(Color32[] a, Color32[] b)
        {
            int count = 0;
            for (int i = 0; i < a.Length; i++) if (!a[i].Equals(b[i])) count++;
            return count;
        }

        private static Color32[] Render(Vector3 eye, Vector3 look, bool occlusion)
        {
            var go = new GameObject("Camara de prueba");
            var target = new RenderTexture(Width, Height, 24);
            var pixels = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            RenderTexture previous = RenderTexture.active;
            Camera camera = go.AddComponent<Camera>();
            try
            {
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye, Vector3.up));
                camera.fieldOfView = 90f;
                camera.nearClipPlane = 0.05f;
                camera.useOcclusionCulling = occlusion;
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                return pixels.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                camera.targetTexture = null;
                Object.DestroyImmediate(pixels);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(go);
            }
        }
    }
}
