#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;
using static Sena.Modulo.Sistemas.PlayTests.R5Driver;

namespace Sena.Modulo.Sistemas.PlayTests
{
    internal enum Plan
    {
        /// <summary>Todo bien a la primera.</summary>
        Ideal,
        /// <summary>Errores conocidos que la persona corrige.</summary>
        Corrected,
        /// <summary>Solo pulsa "Comenzar" y deja que el tiempo se agote.</summary>
        Idle
    }

    /// <summary>Recorre las cinco tareas de M05 como lo haría una persona.</summary>
    internal sealed class M05Walkthrough
    {
        private readonly R5Driver _d;
        private readonly ModuleRunner _runner;
        private readonly Plan _plan;

        public M05Walkthrough(R5Driver driver, ModuleRunner runner, Plan plan)
        {
            _d = driver;
            _runner = runner;
            _plan = plan;
        }

        private bool Corrected => _plan == Plan.Corrected;

        private bool Resolved(string id) => _runner.Events.First(e => e.Id == id).Resolved;

        private int Failures(string id) => _runner.Events.First(e => e.Id == id).Failures;

        public IEnumerator RunTask(int index)
        {
            if (_plan == Plan.Idle) yield break;
            switch (index)
            {
                case 0: yield return Kit(); break;
                case 1: yield return Network(); break;
                case 2: yield return Maintenance(); break;
                case 3: yield return Capture(); break;
                case 4: yield return Closing(); break;
            }
            yield return _d.Release(_d.Right);
            yield return _d.Release(_d.Left);
        }

        // ---------- Tarea 1: alistamiento ----------

        public static List<KitEntry> RequiredEntries() =>
            Field<KitEntry[]>(Find<KitTask>(), "entries").Where(e => e.required).ToList();

        private IEnumerator Kit()
        {
            var task = Find<KitTask>();
            var protection = Field<WearableItem>(task, "protection");
            var kit = Field<DropZone>(task, "kit");
            var close = Field<SafeButton>(task, "closeButton");
            List<KitEntry> required = RequiredEntries();
            Assert.GreaterOrEqual(required.Count, 2, "El kit necesita al menos dos elementos requeridos.");

            int packed = 0;
            if (Corrected)
            {
                // Error de secuencia: guarda antes de ponerse la protección.
                yield return Pack(required[0].item, kit);
                packed = 1;
            }
            yield return Wear(protection);
            int last = Corrected ? required.Count - 1 : required.Count;
            for (int i = packed; i < last; i++) yield return Pack(required[i].item, kit);
            if (Corrected)
            {
                // Cierra con un pendiente: el primer cierre avisa; luego lo completa y cierra de nuevo.
                yield return Click(close);
                yield return Pack(required[last].item, kit);
            }
            yield return Click(close);
        }

        private IEnumerator Pack(ToolItem item, DropZone kit)
        {
            yield return _d.Place(_d.Right, item, kit);
            yield return Until(() => kit.Contains(item), $"{item.name} en el kit");
        }

        private IEnumerator Wear(WearableItem protection)
        {
            var item = protection.GetComponent<ToolItem>();
            yield return _d.Grab(_d.Right, item);
            Vector3 wrist = item.transform.position + Vector3.right * 0.05f;
            yield return _d.Reach(_d.Left, wrist);
            yield return Until(() => protection.IsWorn, "pulsera puesta");
        }

        // ---------- Tarea 2: configuración de red ----------

        private IEnumerator Network()
        {
            var task = Find<NetworkSetupTask>();
            var plug = Field<ToolItem>(task, "plug");
            var clip = Field<ToolItem>(task, "strapClip");
            var usb = Field<ToolItem>(task, "usb");
            var safeOutlet = Field<DropZone>(task, "safeOutlet");
            var unsafeOutlet = Field<DropZone[]>(task, "unsafeOutlets")[0];
            var ground = Field<DropZone>(task, "chassisGround");
            var port = Field<DropZone>(task, "usbPort");
            var toolbox = Field<DropZone>(task, "toolbox");

            if (Corrected)
            {
                yield return _d.Place(_d.Right, plug, unsafeOutlet);
                yield return Until(() => Failures("SIS.T2.E02") == 1, "falla de toma insegura");
                yield return Until(() => plug.Zone == null && !plug.IsHeld, "enchufe de vuelta");
            }
            yield return _d.Place(_d.Right, plug, safeOutlet);
            yield return Until(() => Resolved("SIS.T2.E02"), "equipo con energía");

            if (Corrected)
            {
                yield return _d.Place(_d.Right, usb, port);
                yield return Until(() => Failures("SIS.T2.E03") == 1, "aviso de descarga estática");
                yield return Until(() => usb.Zone == null && !usb.IsHeld, "memoria de vuelta");
            }
            yield return _d.Place(_d.Right, clip, ground);
            yield return Until(() => Resolved("SIS.T2.E03"), "pulsera al chasis");
            yield return _d.Place(_d.Right, usb, port);
            yield return Until(() => Resolved("SIS.T2.E05"), "memoria insertada");

            var boot = Field<BootOrderView>(task, "bootView");
            yield return Until(() => boot.isActiveAndEnabled, "orden de arranque");
            var up = Field<SafeButton[]>(boot, "upButtons");
            var save = Field<SafeButton>(boot, "saveButton");
            if (Corrected)
            {
                yield return Click(save);
                yield return Until(() => Failures("SIS.T2.E06") == 1, "aviso de arranque");
            }
            yield return Click(up[2]);
            yield return Click(up[1]);
            yield return Click(save);

            var address = Field<AddressView>(task, "addressView");
            yield return Until(() => address.isActiveAndEnabled, "teclado de dirección", 90f);
            if (Corrected)
            {
                yield return Type(address, "1.11");
                yield return Click(Field<SafeButton>(address, "confirmButton"));
                yield return Until(() => Failures("SIS.T2.E07") == 1, "aviso de dirección");
                yield return Click(Field<SafeButton>(address, "deleteButton"));
                yield return Type(address, "0");
            }
            else yield return Type(address, "1.10");
            yield return Click(Field<SafeButton>(address, "confirmButton"));

            var record = Field<ServiceRecordView>(task, "recordView");
            yield return Until(() => record.isActiveAndEnabled, "planilla", 90f);
            var device = Field<ChoiceGroup>(record, "device");
            var where = Field<ChoiceGroup>(record, "address");
            var recordButton = Field<SafeButton>(record, "recordButton");
            if (Corrected)
            {
                yield return Choose(device, correct: false);
                yield return Choose(where, correct: true);
                yield return Click(recordButton);
                yield return Until(() => Failures("SIS.T2.E08") == 1, "aviso de planilla");
            }
            yield return Choose(device, correct: true);
            yield return Choose(where, correct: true);
            yield return Click(recordButton);
            yield return Until(() => toolbox.IsOpen, "caja abierta");

            if (Corrected)
            {
                yield return Click(Field<SafeButton>(task, "finishButton"));
                yield return Until(() => Failures("SIS.T2.E09") == 1, "aviso de material pendiente");
            }
            ToolItem[] accepted = Field<ToolItem[]>(toolbox, "accepts");
            Assert.IsNotEmpty(accepted, "La caja de herramientas no define qué recibe.");
            foreach (ToolItem item in accepted)
            {
                if (Resolved("SIS.T2.E09")) break;
                yield return _d.Place(_d.Right, item, toolbox);
                yield return Until(() => toolbox.Contains(item), $"{item.name} guardado");
            }
        }

        private static IEnumerator Type(AddressView view, string text)
        {
            var keys = Field<SafeButton[]>(view, "keys");
            string symbols = Field<string>(view, "symbols");
            foreach (char symbol in text) yield return Click(keys[symbols.IndexOf(symbol)]);
        }

        private static IEnumerator Choose(ChoiceGroup group, bool correct)
        {
            var options = Field<ChoiceButton[]>(group, "options");
            int expected = Field<int>(group, "expected");
            int index = correct ? expected : (expected + 1) % options.Length;
            yield return Click(Field<SafeButton>(options[index], "button"));
        }

        // ---------- Tarea 3: mantenimiento preventivo ----------

        private IEnumerator Maintenance()
        {
            var task = Find<PreventiveMaintenanceTask>();
            var dust = Field<RubSurface>(task, "dust");
            var brush = Field<ToolItem[]>(dust, "tools")[0];
            var screws = Field<HoldTarget[]>(task, "screws");
            var driver = Field<ToolItem>(screws[0], "tool");
            var memory = Field<ToolItem>(task, "memory");
            var mark = Field<TouchTarget>(task, "memoryMark");
            var socket = Field<DropZone>(task, "memorySocket");
            var caseContent = Field<GameObject>(task, "caseContent");

            if (Corrected)
            {
                yield return Click(Field<SafeButton>(task, "metalButton"));
                yield return Until(() => Failures("SIS.T3.E01") == 1, "aviso de superficie");
            }
            yield return Click(Field<SafeButton>(task, "matButton"));
            yield return Until(() => caseContent.activeInHierarchy, "equipo sobre el tapete");

            if (Corrected)
            {
                // Intenta destornillar sin limpiar.
                yield return _d.Hold(_d.Right, driver, screws[0], 0f, () => Failures("SIS.T3.E02") == 1, 3f);
                Assert.AreEqual(1, Failures("SIS.T3.E02"), "No avisó de limpiar antes de abrir.");
                yield return StepAway(driver);
                yield return _d.Release(_d.Right);
            }
            yield return _d.Rub(_d.Right, brush, dust);
            yield return _d.Release(_d.Right);

            if (Corrected)
            {
                yield return _d.Hold(_d.Right, driver, screws[1], 0f, () => Failures("SIS.T3.E03") == 1, 3f);
                Assert.AreEqual(1, Failures("SIS.T3.E03"), "No avisó del orden de los tornillos.");
                yield return StepAway(driver);
                yield return _d.Hold(_d.Right, driver, screws[0], 50f, () => Failures("SIS.T3.E04") == 1, 4f);
                Assert.AreEqual(1, Failures("SIS.T3.E04"), "No avisó de la inclinación.");
            }
            foreach (HoldTarget screw in screws)
            {
                HoldTarget current = screw;
                yield return _d.Hold(_d.Right, driver, current, 0f, () => current.IsComplete, 8f);
                Assert.IsTrue(current.IsComplete, $"No salió {current.name}.");
                yield return StepAway(driver);
            }
            yield return _d.Release(_d.Right);
            yield return Until(() => Resolved("SIS.T3.E04"), "tornillos retirados");

            yield return Until(() => mark.isActiveAndEnabled, "marca de la memoria", 30f);
            if (Corrected)
            {
                yield return _d.Grab(_d.Right, memory);
                yield return Until(() => Failures("SIS.T3.E05") == 1, "aviso de memoria trabada");
                yield return Until(() => !memory.IsHeld, "memoria devuelta");
            }
            yield return _d.Touch(_d.Left, mark);
            yield return Until(() => Resolved("SIS.T3.E05"), "memoria liberada");
            yield return _d.Reach(_d.Left, _d.Left.transform.position + Vector3.up * 0.3f, 0.1f);
            yield return new WaitForSeconds(0.2f);
            yield return _d.Grab(_d.Right, memory);
            yield return Until(() => socket.IsOpen, "ranura abierta");
            yield return _d.Place(_d.Right, memory, socket);
            yield return Until(() => Resolved("SIS.T3.E06"), "memoria reinstalada");

            HardwareAnomaly active = task.ActiveAnomaly;
            if (Corrected)
            {
                HardwareAnomaly wrong = Field<HardwareAnomaly[]>(task, "anomalies").First(a => a != active);
                yield return Click(Field<SafeButton>(wrong, "pointButton"));
                yield return Until(() => Failures("SIS.T3.E07") == 1, "aviso de componente sano");
            }
            yield return Click(Field<SafeButton>(active, "pointButton"));
            yield return Repair(active);
            yield return Until(() => Resolved("SIS.T3.E07"), "falla resuelta");

            if (Corrected)
            {
                yield return Click(Field<SafeButton>(task, "finishButton"));
                yield return Until(() => Failures("SIS.T3.E08") == 1, "aviso de etiquetas");
            }
            yield return Click(Field<SafeButton>(task, "labelButton"));
            yield return Click(Field<SafeButton>(task, "finishButton"));
        }

        /// <summary>Levanta la herramienta y espera lo suficiente para que el siguiente contacto cuente como nuevo.</summary>
        private IEnumerator StepAway(ToolItem tool)
        {
            yield return _d.Lift(_d.Right, tool);
            yield return new WaitForSeconds(0.7f);
        }

        private IEnumerator Repair(HardwareAnomaly anomaly)
        {
            switch (anomaly)
            {
                case CapacitorAnomaly capacitor:
                    yield return Click(Field<SafeButton>(capacitor, "reportButton"));
                    break;
                case LooseDriveAnomaly drive:
                    yield return _d.Place(_d.Right, Field<ToolItem>(drive, "drive"), Field<DropZone>(drive, "socket"));
                    break;
                case ThermalPasteAnomaly paste:
                    var oldPaste = Field<RubSurface>(paste, "oldPaste");
                    var newPaste = Field<HoldTarget>(paste, "newPaste");
                    yield return _d.Rub(_d.Right, Field<ToolItem[]>(oldPaste, "tools")[0], oldPaste);
                    yield return _d.Release(_d.Right);
                    yield return Until(() => newPaste.isActiveAndEnabled, "pasta nueva disponible");
                    yield return _d.Hold(_d.Right, Field<ToolItem>(newPaste, "tool"), newPaste, 0f, () => newPaste.IsComplete, 8f);
                    break;
                default:
                    Assert.Fail($"Falla no prevista: {anomaly.GetType().Name}");
                    break;
            }
        }

        // ---------- Tarea 4: captura de señal ----------

        private IEnumerator Capture()
        {
            var task = Find<CaptureTask>();
            var start = Field<SafeButton>(task, "startButton");
            var pause = Field<SafeButton>(task, "pauseButton");
            var save = Field<SafeButton>(task, "saveButton");
            string anomaly = Field<string>(task, "anomalyEventId");
            string[] valid = Field<string[]>(task, "validEventIds");

            for (int attempt = 0; attempt < 6 && !Resolved(valid[valid.Length - 1]); attempt++)
            {
                yield return Click(start);
                if (Corrected)
                {
                    yield return Until(() => save.Interactable, "medición terminada");
                    if (task.FaultVisible)
                    {
                        // Guarda una medición inestable; el aviso la hace repetir.
                        yield return Click(save);
                        yield return Until(() => Failures(anomaly) == 1, "aviso de medición inestable");
                        continue;
                    }
                }
                else
                {
                    yield return Until(() => task.FaultVisible || save.Interactable, "medición terminada o falla visible");
                    if (task.FaultVisible)
                    {
                        yield return Click(pause);
                        continue;
                    }
                }
                yield return Click(save);
            }
            Assert.IsTrue(Resolved(valid[valid.Length - 1]), "La captura no terminó en seis intentos.");
        }

        // ---------- Tarea 5: cierre ----------

        private IEnumerator Closing()
        {
            var task = Find<ClosingTask>();
            var steps = Field<ClosingStep[]>(task, "steps");
            for (int i = 0; i < steps.Length; i++)
            {
                if (Corrected && i == 2)
                {
                    yield return Click(Field<SafeButton>(task, "finishButton"));
                    yield return Until(() => Failures(steps[2].eventId) == 1, "aviso de pendientes");
                }
                yield return Do(steps[i]);
                ClosingStep step = steps[i];
                yield return Until(() => step.IsDone, $"paso {step.eventId}");
            }
        }

        private IEnumerator Do(ClosingStep step)
        {
            if (step.zone != null)
            {
                ToolItem[] accepted = Field<ToolItem[]>(step.zone, "accepts");
                Assert.IsNotEmpty(accepted, $"La zona de {step.eventId} no define qué recibe.");
                yield return _d.Place(_d.Right, accepted[0], step.zone);
            }
            else
            {
                yield return _d.Rub(_d.Right, Field<ToolItem[]>(step.surface, "tools")[0], step.surface);
                yield return _d.Release(_d.Right);
            }
        }
    }
}
#endif
