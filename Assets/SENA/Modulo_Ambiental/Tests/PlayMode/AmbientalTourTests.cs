#if UNITY_EDITOR
using System.Collections;
using Autohand;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using Sena.Tests.PlayMode;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Management;
using static Sena.Tests.PlayMode.HandDriver;

namespace Sena.Modulo.Ambiental.PlayTests
{
    /// <summary>
    /// De pie y sentado, cada tarea lleva a la persona a su parada, a la altura cómoda de los ojos, con el panel delante.
    /// Las tareas se dejan correr hasta que se acaba el tiempo: lo que se mira es el lugar, no la nota.
    /// </summary>
    [Category("M01")]
    public sealed class AmbientalTourTests
    {
        private const float ComfortableEyes = 1.4f;

        private AmbientalEnvironment _environment;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            AmbientalEnvironment environment = _environment;
            _environment = null;
            if (environment != null) yield return environment.Close();
        }

        [UnityTest]
        public IEnumerator DePie_CadaTareaLlevaASuParada() => WalkAround(1.65f, 1.65f);

        [UnityTest]
        public IEnumerator Sentado_CadaTareaLlevaASuParadaALaAlturaComoda() => WalkAround(1.15f, ComfortableEyes);

        private IEnumerator WalkAround(float realEyes, float expectedEyes)
        {
            XRGeneralSettings xr = XRGeneralSettings.Instance;
            if (xr != null && xr.Manager != null && xr.Manager.activeLoader != null) Assert.Ignore("Hay un visor activo: esta prueba se corre sin visor.");

            _environment = new AmbientalEnvironment(1);
            yield return _environment.LoadScene();
            var runner = Find<ModuleRunner>();
            var rig = Find<AutoHandRig>();
            var player = Find<AutoHandPlayer>();
            TaskController[] tasks = Field<TaskController[]>(runner, "tasks");
            StandUp(rig, player, realEyes);

            yield return Until(() => runner.State == ModuleState.Mission, "misión");
            yield return null;
            AssertPlaced(rig, Find<MissionPanel>(), tasks[0], expectedEyes, "misión");
            Time.timeScale = 8f;
            yield return ClickPanel<MissionPanel>();

            for (int i = 0; i < tasks.Length; i++)
            {
                int index = i;
                yield return Until(() => runner.State == ModuleState.Instruction && runner.TaskIndex == index, $"instrucción {index + 1}");
                yield return null;
                AssertPlaced(rig, Find<DialogPanel>(), tasks[index], expectedEyes, tasks[index].name);
                yield return ClickPanel<DialogPanel>();
                yield return Until(() => !tasks[index].IsRunning && runner.State != ModuleState.TaskActive, $"fin de {tasks[index].name}", 120f);
            }
            yield return Until(() => runner.State == ModuleState.Completed, "resultado");
        }

        private static void AssertPlaced(AutoHandRig rig, FloatingPanel panel, TaskController task, float expectedEyes, string where)
        {
            Vector3 offset = Vector3.ProjectOnPlane(rig.Head.position - task.PlayerSpot.position, Vector3.up);
            Assert.Less(offset.magnitude, 0.03f, $"{where}: la persona no quedó en su lugar.");
            Assert.AreEqual(expectedEyes, rig.Head.position.y - task.PlayerSpot.position.y, 0.02f, $"{where}: altura de los ojos.");
            Assert.Less(Vector3.ProjectOnPlane(panel.transform.position - task.PanelSpot.position, Vector3.up).magnitude, 0.01f, $"{where}: el panel no está en su lugar.");
        }

        /// <summary>Lo que hace el visor: ubica la cabeza sobre el piso del cuarto.</summary>
        private static void StandUp(AutoHandRig rig, AutoHandPlayer player, float eyes)
        {
            Transform room = player.trackingContainer;
            rig.Head.SetPositionAndRotation(room.TransformPoint(Vector3.up * eyes), room.rotation);
        }
    }
}
#endif
