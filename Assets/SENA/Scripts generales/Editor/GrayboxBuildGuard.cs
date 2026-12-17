using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sena.EditorTools
{
    /// <summary>
    /// Impide entregar una aplicación con arte provisional. Las compilaciones de desarrollo (Development Build)
    /// sí lo permiten, para poder probar en el visor.
    /// </summary>
    public sealed class GrayboxBuildGuard : IProcessSceneWithReport
    {
        /// <summary>Provisionales aceptados para una entrega concreta. Vacío: no se acepta ninguno.</summary>
        public static IReadOnlyCollection<string> Accepted { get; set; } = Array.Empty<string>();

        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            // Sin informe es el modo de juego del editor.
            if (report == null || (report.summary.options & BuildOptions.Development) != 0) return;
            string[] pending = NotAccepted(PlaceholdersIn(scene));
            if (pending.Length > 0)
                throw new BuildFailedException($"{scene.name} tiene {pending.Length} modelos provisionales: {string.Join(", ", pending)}. " +
                                               "Usa una compilación de desarrollo para probar o entrega el arte definitivo.");
        }

        public static string[] NotAccepted(IEnumerable<string> placeholders) => placeholders.Except(Accepted).ToArray();

        public static string[] PlaceholdersIn(Scene scene)
        {
            IEnumerable<Transform> all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true));
            return all.Where(t => t.name == ModelKit.PlaceholderMarker).Select(OwnerOf).Distinct().ToArray();
        }

        /// <summary>Nombre del objeto que usa el modelo: el padre de «Modelo».</summary>
        private static string OwnerOf(Transform marker)
        {
            Transform parent = marker.parent;
            return parent == null ? marker.name : parent.name == "Modelo" && parent.parent != null ? parent.parent.name : parent.name;
        }
    }
}
