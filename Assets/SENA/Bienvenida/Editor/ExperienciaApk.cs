using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sena.EditorTools;
using Sena.Runtime;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Sena.Bienvenida.Editor
{
    /// <summary>
    /// Genera el APK con la bienvenida y los módulos habilitados en el recorrido, sin cambiar la lista de escenas del proyecto.
    /// Cada APK lleva la fecha y la hora en el nombre: nunca reemplaza a los anteriores.
    /// </summary>
    public static class ExperienciaApk
    {
        /// <summary>
        /// Excepción autorizada para la entrega del 17 de diciembre de 2026: piezas de Motores Diésel que faltan por modelar.
        /// Se quita cada nombre cuando llega su modelo; cualquier otro provisional sigue bloqueando el APK.
        /// </summary>
        private static readonly string[] AcceptedPlaceholders =
        {
            "Torquímetro", "Manual de servicio", "MOT_amoladora", "MOT_motor_diesel", "MOT_acople_manometro", "MOT_puerto_obd2",
            "MOT_junta_tapa", "Tapa de válvulas", "MOT_perno_tapa", "Aire comprimido", "MOT_bandeja_piezas", "MOT_tubo_escape",
            "Sonda de emisiones", "MOT_soporte_analizador", "MOT_monitor_emisiones", "MOT_tapa_valvulas", "MOT_escritorio_cajon",
            "MOT_base_carga_escaner"
        };

        /// <summary>APK de entrega: GrayboxBuildGuard rechaza los modelos provisionales que no estén aceptados.</summary>
        [MenuItem("SENA/Bienvenida/2. Generar APK completo")]
        public static void Build()
        {
            GrayboxBuildGuard.Accepted = AcceptedPlaceholders;
            try { Build("Simuladores_SENA", BuildOptions.None); }
            finally { GrayboxBuildGuard.Accepted = Array.Empty<string>(); }
        }

        /// <summary>APK de desarrollo para probar en el visor: admite modelos provisionales.</summary>
        [MenuItem("SENA/Bienvenida/3. Generar APK de prueba")]
        public static void BuildTest() => Build("Simuladores_SENA_Prueba", BuildOptions.Development);

        private static void Build(string name, BuildOptions buildOptions)
        {
            Directory.CreateDirectory("Builds");
            string output = $"Builds/{name}_{DateTime.Now:yyyy-MM-dd_HHmm}.apk";
            var scenes = new List<string> { BienvenidaSceneBuilder.ScenePath };
            scenes.AddRange(BienvenidaData.Route.portals.Where(p => p.IsAvailable).Select(FindScene));
            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = buildOptions
            };
            BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
            string message = $"APK {summary.result}: {summary.totalErrors} errores, {summary.totalTime.TotalMinutes:F1} min, {output}";
            if (summary.result == BuildResult.Succeeded) Debug.Log(message);
            else Debug.LogError(message);
        }

        private static string FindScene(PortalDefinition portal) =>
            AssetDatabase.FindAssets($"{portal.scene} t:Scene", new[] { "Assets/SENA" }).Select(AssetDatabase.GUIDToAssetPath)
                .First(path => Path.GetFileNameWithoutExtension(path) == portal.scene);
    }
}
