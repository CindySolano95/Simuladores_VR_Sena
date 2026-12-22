#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Autohand;
using NUnit.Framework;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using Sena.Tests.PlayMode;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using static Sena.Tests.PlayMode.HandDriver;
using Object = UnityEngine.Object;

namespace Sena.Modulo.Diesel.PlayTests
{
    /// <summary>
    /// Piezas comunes dentro de un módulo real: pausa del reloj, voz y modo de asistencia.
    /// Lo que Motores no usa se conecta solo durante la prueba; ni la escena ni sus datos cambian.
    /// </summary>
    [Category("M04")]
    public sealed class SharedFlowTests
    {
        private DieselEnvironment _environment;
        private ModuleRunner _runner;
        private PauseMenu _menu;
        private TaskHud _hud;
        private TaskClock _clock;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _environment = new DieselEnvironment(1);
            yield break;
        }

        [UnityTearDown]
        public IEnumerator TearDown() => _environment.Close();

        [UnityTest, Timeout(180000)]
        public IEnumerator LaReposicionDetieneElReloj_PeroNuncaParaSiempre()
        {
            // El facilitador pide asistencia, pero Motores la tiene apagada: no debe quedar ningún rastro.
            yield return Open(_ => VisitSession.AssistanceRequested = true);
            yield return StartFirstTask();
            Assert.IsFalse(_runner.AssistanceOn, "Motores no ofrece asistencia.");
            AssistTarget unused = Target(Object.FindAnyObjectByType<HandCanvasPointer>());
            Assert.IsFalse(unused.IsAvailable, "Sin asistencia, el gesto con el rayo no debe existir.");
            Assert.IsFalse(Pointer(Object.FindAnyObjectByType<HandCanvasPointer>()).enabled, "Sin asistencia, el rayo no debe trabajar.");
            using var control = new VirtualTrigger(true);

            Time.timeScale = 8f;
            _runner.WaitForSupply();
            yield return new WaitForSeconds(2f);
            _runner.SupplyTaken();
            float taken = _clock.Elapsed;
            yield return new WaitForSeconds(2f);
            Assert.Greater(_clock.Elapsed, taken + 1f, "Al tomar el elemento, el reloj no volvió a correr.");

            _runner.WaitForSupply();
            float stopped = _clock.Elapsed;
            yield return new WaitForSeconds(5f);
            Assert.AreEqual(stopped, _clock.Elapsed, 1e-3f, "El reloj siguió corriendo durante la reposición.");

            yield return control.PressMenu();
            Assert.IsTrue(_menu.IsVisible, "El menú debe abrirse durante una reposición.");
            float left = _clock.SupplyLeft;
            yield return new WaitForSeconds(20f);
            Assert.AreEqual(left, _clock.SupplyLeft, 1e-3f, "El menú gastó el tiempo de la reposición.");
            yield return control.PressMenu();
            Assert.IsFalse(_menu.IsVisible);
            Assert.AreEqual(ClockStop.Supply, _clock.Stops, "Al cerrar el menú se sigue esperando el elemento.");

            // Lo que hace el visor al quitárselo y volver a ponérselo.
            _runner.SendMessage("SetSuspended", true);
            left = _clock.SupplyLeft;
            yield return new WaitForSeconds(20f);
            Assert.AreEqual(left, _clock.SupplyLeft, 1e-3f, "Quitarse el visor gastó el tiempo de la reposición.");
            Assert.AreEqual(stopped, _clock.Elapsed, 1e-3f, "El reloj corrió sin el visor puesto.");
            _runner.SendMessage("SetSuspended", false);
            Assert.AreEqual(ClockStop.Supply, _clock.Stops);

            // Nadie toma el elemento: el reloj vuelve solo y la estación termina.
            yield return Until(() => _clock.Stops == ClockStop.None, "que el reloj vuelva solo");
            Assert.AreEqual(RunnerTexts.ClockRunsAgain, _hud.LastNotice);
            yield return Until(() => _hud.LastNotice == RunnerTexts.TimeUp, "fin de la estación");
            yield return control.PressMenu();
            Assert.IsFalse(_menu.IsVisible, "Una estación cerrada no se puede pausar.");
            yield return Until(() => _runner.State == ModuleState.Instruction && _runner.TaskIndex == 1, "segunda estación");

            yield return _environment.UnloadScene();
            string[] lines = File.ReadAllLines(_environment.OwnFiles().Single(f => f.EndsWith(".jsonl")));
            CollectionAssert.AreEqual(new[] { "inicio · reposición", "fin · reposición", "inicio · reposición", "inicio", "fin", "fin · reposición sin tomar" },
                lines.Where(l => l.Contains("\"type\":\"pausa\"")).Select(l => JsonUtility.FromJson<Detail>(l).detail));
            Assert.IsFalse(lines.Any(l => l.Contains("asistencia")), "Quedó una marca de asistencia sin haberla usado.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SiLaEstacionTerminaConElMenuAbierto_LaSiguienteEmpiezaLibre()
        {
            yield return Open(null);
            yield return StartFirstTask();
            using var control = new VirtualTrigger(true);
            yield return control.PressMenu();
            Assert.IsTrue(_menu.IsVisible);
            // El aviso de la tarea al flujo, igual que cuando termina sola.
            Field<TaskController[]>(_runner, "tasks")[0].SendMessage("Finish");
            yield return Until(() => _runner.State == ModuleState.Instruction && _runner.TaskIndex == 1, "segunda estación");
            Assert.IsFalse(_menu.IsVisible, "El menú quedó sobre la siguiente estación.");
            yield return ClickPanel<DialogPanel>();
            yield return Until(() => _runner.State == ModuleState.TaskActive && _clock.Elapsed > 0.5f, "que corra el reloj de la segunda estación", 10f);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator LaVozAcompanaLoQueSeLee_YSeCallaAlSeguir()
        {
            const string longNotice = "Aviso con voz larga.";
            AudioClip instruction = Clip(20f), notice = Clip(9f);
            AudioSource source = null;
            Narrator narrator = null;
            yield return Open(runner =>
            {
                var library = ScriptableObject.CreateInstance<VoiceLibrary>();
                library.lines.Add(new VoiceLine { text = Field<TaskController[]>(runner, "tasks")[0].Definition.instruction, clip = instruction });
                library.lines.Add(new VoiceLine { text = longNotice, clip = notice });
                narrator = new GameObject("Narrador").AddComponent<Narrator>();
                source = narrator.GetComponent<AudioSource>();
                Assign(narrator, "source", source);
                Assign(narrator, "library", library);
                Assign(runner, "narrator", narrator);
            });
            yield return ClickPanel<MissionPanel>();
            yield return Until(() => _runner.State == ModuleState.Instruction && PanelButton<DialogPanel>() != null, "instrucción");
            Assert.AreSame(instruction, source.clip, "La instrucción no se dijo en voz alta.");
            yield return ClickPanel<DialogPanel>();
            yield return Until(() => _runner.State == ModuleState.TaskActive, "tarea activa");
            Assert.IsNull(source.clip, "La instrucción siguió sonando al comenzar.");

            Time.timeScale = 4f;
            _runner.Notify(longNotice);
            Assert.AreSame(notice, source.clip);
            yield return new WaitForSeconds(7.5f);
            Assert.IsTrue(_hud.IsNoticeVisible, "El texto se fue antes que la voz.");
            yield return new WaitForSeconds(3f);
            Assert.IsFalse(_hud.IsNoticeVisible, "El aviso no se quitó.");

            // Sin el visor puesto, una frase nueva espera a que la persona vuelva.
            _runner.SendMessage("SetSuspended", true);
            _runner.Notify(longNotice);
            Assert.IsFalse(source.isPlaying, "La voz habló sin nadie que la oiga.");
            _runner.SendMessage("SetSuspended", false);
            Assert.IsTrue(source.isPlaying, "La voz no continuó al volver.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ConAsistencia_ElRayoYElGatilloCompletanElGesto()
        {
            yield return Open(TurnAssistanceOn);
            yield return StartFirstTask();
            Assert.IsTrue(_runner.AssistanceOn);
            using var control = new VirtualTrigger();
            using var menu = new VirtualTrigger(true);
            HandCanvasPointer panels = Object.FindObjectsByType<HandCanvasPointer>(FindObjectsInactive.Exclude)
                .Single(p => p.GetComponentInParent<Hand>() is Hand hand && !hand.left);

            AssistTarget target = Target(panels);
            int completed = 0;
            target.Completed += _ => completed++;

            AssistPointer pointer = Pointer(panels);
            Assert.IsTrue(pointer.enabled);

            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0f, target.Progress, "Avanzó sin pulsar el gatillo.");
            control.Set(true);
            yield return Until(() => target.Progress > 0.2f, "que el gesto avance", 10f);

            yield return menu.PressMenu();
            Assert.IsFalse(pointer.enabled, "En pausa el rayo no trabaja.");
            float paused = target.Progress;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(paused, target.Progress, 1e-4f);
            yield return menu.PressMenu();
            Assert.IsTrue(pointer.enabled);
            Assert.IsTrue(Field<LineRenderer>(pointer, "beam").enabled);
            control.Set(0.95f);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(paused, target.Progress, 1e-4f, "El gatillo que venía pulsado desde la pausa no debe contar.");
            control.Set(false);
            yield return null;
            yield return null;
            control.Set(true);
            yield return Until(() => target.IsComplete, "que el gesto termine", 10f);
            Assert.AreEqual(1, completed);
            control.Set(false);
        }

        // ---------- Preparación ----------

        /// <summary>Gesto asistido de la primera estación, entre la mano y cualquier panel.</summary>
        private AssistTarget Target(HandCanvasPointer hand)
        {
            AssistTarget target = GameObject.CreatePrimitive(PrimitiveType.Cube).AddComponent<AssistTarget>();
            target.GetComponent<Collider>().isTrigger = true;
            target.transform.localScale = Vector3.one * 0.1f;
            target.transform.SetParent(hand.transform);
            target.transform.position = hand.transform.position + hand.transform.forward * 0.3f;
            Assign(target, "task", Field<TaskController[]>(_runner, "tasks")[0]);
            return target;
        }

        private AssistPointer Pointer(HandCanvasPointer hand)
        {
            var host = new GameObject("Rayo de asistencia");
            host.SetActive(false);
            var pointer = host.AddComponent<AssistPointer>();
            var fields = new SerializedObject(pointer);
            fields.FindProperty("panels").objectReferenceValue = hand;
            fields.FindProperty("beam").objectReferenceValue = host.AddComponent<LineRenderer>();
            fields.FindProperty("tasks").arraySize = 1;
            fields.FindProperty("tasks").GetArrayElementAtIndex(0).objectReferenceValue = Field<TaskController[]>(_runner, "tasks")[0];
            fields.ApplyModifiedPropertiesWithoutUndo();
            host.SetActive(true);
            Assert.AreEqual(pointer.enabled, host.GetComponent<LineRenderer>().enabled, "La línea se ve solo cuando el rayo trabaja.");
            return pointer;
        }

        /// <summary>Enciende la asistencia en una copia de los datos del módulo.</summary>
        internal static void TurnAssistanceOn(ModuleRunner runner)
        {
            ModuleDefinition copy = Object.Instantiate(Field<ModuleDefinition>(runner, "module"));
            copy.assistance = AssistanceMode.Always;
            Assign(runner, "module", copy);
        }

        private IEnumerator Open(Action<ModuleRunner> prepare)
        {
            yield return _environment.LoadScene(prepare);
            _runner = Find<ModuleRunner>();
            _menu = Find<PauseMenu>();
            _hud = Find<TaskHud>();
            _clock = Field<TaskClock>(_runner, "_clock");
            yield return Until(() => _runner.State == ModuleState.Mission, "misión");
        }

        private IEnumerator StartFirstTask()
        {
            yield return ClickPanel<MissionPanel>();
            yield return Until(() => _runner.State == ModuleState.Instruction, "instrucción");
            yield return ClickPanel<DialogPanel>();
            yield return Until(() => _runner.State == ModuleState.TaskActive, "tarea activa");
        }

        private static AudioClip Clip(float seconds) => AudioClip.Create("Voz", Mathf.RoundToInt(seconds * 8000), 1, 8000, false);

        private static void Assign(Object owner, string field, Object value)
        {
            var fields = new SerializedObject(owner);
            fields.FindProperty(field).objectReferenceValue = value;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        [Serializable]
        private sealed class Detail
        {
            public string detail;
        }
    }
}
#endif
