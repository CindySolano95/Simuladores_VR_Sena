using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sena.Runtime;

namespace Sena.Tests.Editor
{
    /// <summary>
    /// Integridad de las escenas propias del proyecto (todas las carpetas «Escenas» bajo Assets/SENA, sin PROYECTO).
    /// Incluye a propósito Prueba_AutoHand: es la escena de prueba del rig y la única en Build Settings.
    /// Un módulo nuevo queda cubierto al guardar su escena en su carpeta Escenas.
    /// Las escenas se abren de forma aditiva y se cierran sin guardar; nunca se reconstruyen.
    /// </summary>
    public sealed class SceneIntegrityTests
    {
        private static IEnumerable<string> ProjectScenes() => SceneAudit.ProjectScenes();

        // Falla si el filtro de carpetas deja de encontrar escenas: las pruebas de abajo pasarían sin revisar nada.
        [Test]
        public void HayEscenasParaRevisar() => CollectionAssert.IsNotEmpty(ProjectScenes().ToList());

        // Falla si un script se borró, se movió sin su .meta o cambió de GUID.
        [TestCaseSource(nameof(ProjectScenes))]
        public void SinScriptsPerdidos(string path)
        {
            using var opened = new OpenedScene(path);
            List<string> missing = SceneAudit.MissingScripts(opened.Scene);
            Assert.IsEmpty(missing, string.Join("\n", missing));
        }

        // Falla si un componente del proyecto (Sena.*) apunta a un asset u objeto que ya no existe.
        [TestCaseSource(nameof(ProjectScenes))]
        public void SinReferenciasRotasEnComponentesSena(string path)
        {
            using var opened = new OpenedScene(path);
            List<string> missing = SceneAudit.MissingReferences(opened.Scene,
                c => c.GetType().Namespace != null && c.GetType().Namespace.StartsWith("Sena"));
            Assert.IsEmpty(missing, string.Join("\n", missing));
        }

        // Falla si un id escrito en la escena o en el código de una tarea no existe en sus datos, está vacío
        // o es de otra tarea (defecto D5). Las escenas sin ModuleRunner no tienen tareas que revisar.
        [TestCaseSource(nameof(ProjectScenes))]
        public void IdsDeTareas_ExistenEnSusDatos(string path)
        {
            using var opened = new OpenedScene(path);
            List<string> problems = SceneAudit.AllComponents<ModuleRunner>(opened.Scene)
                .SelectMany(runner => SceneAudit.AuditEventIds(runner).Problems)
                .ToList();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
