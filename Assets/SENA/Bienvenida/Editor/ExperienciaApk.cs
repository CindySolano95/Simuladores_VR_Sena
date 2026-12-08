using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sena.Runtime;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Sena.Bienvenida.Editor
{
    /// <summary>Genera el APK con la bienvenida y los módulos habilitados en el recorrido, sin cambiar la lista de escenas del proyecto.</summary>
    public static class ExperienciaApk
    {
        private const string Output = "Builds/Simuladores_SENA.apk";

        [MenuItem("SENA/Bienvenida/2. Generar APK completo")]
        public static void Build()
        {
            Directory.CreateDirectory("Builds");
            var scenes = new List<string> { BienvenidaSceneBuilder.ScenePath };
            scenes.AddRange(BienvenidaData.Route.portals.Where(p => p.IsAvailable).Select(FindScene));
            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = Output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android
            };
            BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
            string message = $"APK {summary.result}: {summary.totalErrors} errores, {summary.totalTime.TotalMinutes:F1} min, {Output}";
            if (summary.result == BuildResult.Succeeded) Debug.Log(message);
            else Debug.LogError(message);
        }

        private static string FindScene(PortalDefinition portal) =>
            AssetDatabase.FindAssets($"{portal.scene} t:Scene", new[] { "Assets/SENA" }).Select(AssetDatabase.GUIDToAssetPath)
                .First(path => Path.GetFileNameWithoutExtension(path) == portal.scene);
    }
}
