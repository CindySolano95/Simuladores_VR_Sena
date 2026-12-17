#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using static Sena.Modulo.Diesel.PlayTests.DieselDriver;

namespace Sena.Modulo.Diesel.PlayTests
{
    /// <summary>Tarea 5: cierre del servicio.</summary>
    internal sealed partial class DieselWalkthrough
    {
        private IEnumerator Closing()
        {
            var task = Find<ServiceClosingTask>();
            StorageEntry[] entries = Field<StorageEntry[]>(task, "entries");
            StorageEntry bolts = entries[0], micrometer = entries[1], scanner = entries[2], manual = entries[3];
            CleaningEntry[] cleanings = Field<CleaningEntry[]>(task, "cleanings");
            var cloth = Field<ToolItem[]>(cleanings[0].dirt, "tools")[0];
            var forgotten = Field<ToolItem>(task, "forgotten");
            ChoiceGroup[] order = Field<ChoiceGroup[]>(Field<RecordForm>(task, "workOrder"), "fields");
            var finish = Field<SafeButton>(task, "finishButton");
            Assert.IsFalse(finish.Interactable, "«Finalizar» debe empezar inactivo.");

            yield return Store(bolts.item, bolts.place);
            if (Corrected)
            {
                // Intenta guardar el micrómetro sucio: vuelve a la mesa.
                yield return _d.Place(_d.Right, micrometer.item, micrometer.place);
                yield return Failed(cleanings[0].eventId);
                yield return Until(() => !micrometer.place.Contains(micrometer.item), "micrómetro de vuelta");
            }
            foreach (CleaningEntry cleaning in cleanings) yield return _d.Rub(_d.Right, cloth, cleaning.dirt);
            yield return _d.Release(_d.Right);
            yield return Store(micrometer.item, micrometer.place);
            yield return Store(scanner.item, scanner.place);
            if (!Corrected) yield return Store(manual.item, manual.place);

            foreach (ChoiceGroup field in order) yield return Choose(field, !Corrected);
            Assert.IsFalse(finish.Interactable, "«Finalizar» debe seguir inactivo con una herramienta en el motor.");
            if (Corrected)
            {
                ExecuteEvents.Execute(finish.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
                yield return Failed("MOT.T5.E07");
            }
            yield return Store(forgotten, Field<DropZone>(task, "forgottenPlace"));
            yield return Click(finish);
            if (!Corrected) yield break;

            // Finalizó con el manual afuera y la orden equivocada: se avisa todo y se corrige.
            yield return Failed(manual.eventId);
            yield return Failed("MOT.T5.E08");
            yield return Store(manual.item, manual.place);
            foreach (ChoiceGroup field in order) yield return Choose(field, true);
            yield return Click(finish);
        }
    }
}
#endif
