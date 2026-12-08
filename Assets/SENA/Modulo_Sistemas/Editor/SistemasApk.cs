using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Sena.Modulo.Sistemas.Editor
{
    /// <summary>Genera el APK solo con la escena del módulo, sin cambiar la lista de escenas del proyecto.</summary>
    public static class SistemasApk
    {
        private const string Output = "Builds/Modulo5_Sistemas.apk";

        [MenuItem("SENA/Sistemas/3. Generar APK")]
        public static void Build()
        {
            Directory.CreateDirectory("Builds");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { SistemasSceneBuilder.ScenePath },
                locationPathName = Output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android
            };
            BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
            string message = $"APK {summary.result}: {summary.totalErrors} errores, {summary.totalTime.TotalMinutes:F1} min, {Output}";
            if (summary.result == BuildResult.Succeeded) Debug.Log(message);
            else Debug.LogError(message);
        }
    }
}
