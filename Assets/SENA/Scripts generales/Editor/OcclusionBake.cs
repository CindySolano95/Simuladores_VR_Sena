using System.Collections.Generic;
using System.Linq;
using Sena.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sena.EditorTools
{
    /// <summary>
    /// Reglas para hornear la oclusión de una escena con estaciones que se encienden y apagan.
    /// Un oclusor horneado sigue tapando aunque se apague en el juego, y desde dentro de un volumen cerrado
    /// la visibilidad sale mal; por eso no pueden ser oclusores:
    /// el contenido de las tareas (se enciende solo durante cada una) ni lo que encierra el puesto de la persona.
    /// Solo cambia la marca de oclusor: la iluminación, los materiales y las texturas quedan igual.
    /// </summary>
    public static class OcclusionBake
    {
        /// <summary>Alturas de los ojos que se revisan sobre cada puesto: de rodillas y de pie.</summary>
        private static readonly float[] EyeHeights = { 0.9f, 1.6f };

        /// <summary>Oclusores que esconderían lo que la persona sí ve.</summary>
        public static IEnumerable<Renderer> UnsafeOccluders(Scene scene)
        {
            TaskController[] tasks = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<TaskController>(true)).ToArray();
            var toggled = new HashSet<Renderer>(tasks.SelectMany(t => t.Content).Where(g => g != null)
                .SelectMany(g => g.GetComponentsInChildren<Renderer>(true)));
            Vector3[] eyes = tasks.Where(t => t.PlayerSpot != null)
                .SelectMany(t => EyeHeights.Select(h => t.PlayerSpot.position + Vector3.up * h)).ToArray();
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Renderer>(true))
                .Where(IsOccluder)
                .Where(r => toggled.Contains(r) || eyes.Any(eye => r.bounds.Contains(eye)));
        }

        /// <summary>Quita la marca de oclusor a los inseguros. Devuelve cuántos cambió.</summary>
        public static int MakeSafe(Scene scene)
        {
            Renderer[] unsafeOccluders = UnsafeOccluders(scene).ToArray();
            foreach (Renderer renderer in unsafeOccluders)
            {
                GameObject go = renderer.gameObject;
                Undo.RecordObject(go, "Quitar oclusor inseguro");
                GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(go) & ~StaticEditorFlags.OccluderStatic);
            }
            if (unsafeOccluders.Length > 0) EditorSceneManager.MarkSceneDirty(scene);
            return unsafeOccluders.Length;
        }

        /// <summary>Corrige los oclusores de la escena activa, hornea la oclusión y guarda.</summary>
        [MenuItem("SENA/Oclusión/Corregir oclusores y hornear la escena activa")]
        public static void BakeActiveScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            int changed = MakeSafe(scene);
            StaticOcclusionCulling.Compute();
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Oclusión horneada en {scene.name}: {changed} oclusores inseguros corregidos.");
        }

        private static bool IsOccluder(Renderer renderer) =>
            (GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) & StaticEditorFlags.OccluderStatic) != 0;
    }
}
