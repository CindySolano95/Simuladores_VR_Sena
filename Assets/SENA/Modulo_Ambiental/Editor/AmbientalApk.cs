using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Sena.Modulo.Ambiental.Editor
{
    /// <summary>Genera un APK de prueba solo con la escena del módulo, sin cambiar la lista de escenas del proyecto.</summary>
    public static class AmbientalApk
    {
        private const string Output = "Builds/Modulo1_Ambiental_Prueba.apk";

        [MenuItem("SENA/Ambiental/2. Generar APK de prueba")]
        public static void Build()
        {
            Directory.CreateDirectory("Builds");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { AmbientalSceneBuilder.ScenePath },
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
