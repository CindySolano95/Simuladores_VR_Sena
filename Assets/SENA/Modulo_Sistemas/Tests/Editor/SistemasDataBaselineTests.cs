using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sena.Runtime;
using UnityEditor;

namespace Sena.Modulo.Sistemas.Tests
{
    /// <summary>
    /// Línea base de los datos de M05 registrada en H0 (14 dic 2026). Fija metas y la relación
    /// evento → variable, tipo de error, bloqueo y acción. Un cambio intencional exige aprobación
    /// y la actualización de esta tabla.
    /// </summary>
    public sealed class SistemasDataBaselineTests
    {
        private static readonly int[] Goals = { 60, 120, 100, 40, 60 };

        /// <summary>id → variable · tipo de error · bloqueo · clave de acción.</summary>
        private static readonly Dictionary<string, string> Events = new Dictionary<string, string>
        {
            { "SIS.T1.E01", "Preparation·Safety·False·" },
            { "SIS.T1.E02", "Preparation·EquipmentUse·False·" },
            { "SIS.T1.E03", "Preparation·EquipmentUse·False·" },
            { "SIS.T1.E04", "Preparation·EquipmentUse·False·" },
            { "SIS.T1.E05", "Preparation·EquipmentUse·False·" },
            { "SIS.T1.E06", "Preparation·EquipmentUse·False·" },
            { "SIS.T1.E07", "Protocol·Sequence·False·" },
            { "SIS.T2.E01", "Interpretation·Safety·True·toma" },
            { "SIS.T2.E02", "Protocol·Safety·True·toma" },
            { "SIS.T2.E03", "Protocol·Safety·False·pulsera" },
            { "SIS.T2.E04", "Anomalies·Safety·False·pulsera" },
            { "SIS.T2.E05", "Protocol·Sequence·False·" },
            { "SIS.T2.E06", "Protocol·Sequence·False·" },
            { "SIS.T2.E07", "Protocol·EquipmentUse·False·" },
            { "SIS.T2.E08", "Recording·Recording·False·" },
            { "SIS.T2.E09", "Closure·OrderAndCleaning·False·" },
            { "SIS.T3.E01", "Interpretation·Safety·True·" },
            { "SIS.T3.E02", "Protocol·OrderAndCleaning·False·" },
            { "SIS.T3.E03", "Protocol·Sequence·False·" },
            { "SIS.T3.E04", "Protocol·EquipmentUse·False·" },
            { "SIS.T3.E05", "Protocol·EquipmentUse·False·" },
            { "SIS.T3.E06", "Protocol·EquipmentUse·False·" },
            { "SIS.T3.E07", "Anomalies·AnomalyOrDecision·False·" },
            { "SIS.T3.E08", "Recording·Recording·False·" },
            { "SIS.T4.E01", "Anomalies·AnomalyOrDecision·False·" },
            { "SIS.T4.E02", "Interpretation·AnomalyOrDecision·False·" },
            { "SIS.T4.E03", "Interpretation·AnomalyOrDecision·False·" },
            { "SIS.T5.E01", "Closure·OrderAndCleaning·False·" },
            { "SIS.T5.E02", "Closure·OrderAndCleaning·False·" },
            { "SIS.T5.E03", "Closure·OrderAndCleaning·False·" },
            { "SIS.T5.E04", "Closure·OrderAndCleaning·False·" },
            { "SIS.T5.E05", "Closure·OrderAndCleaning·False·" },
            { "SIS.T5.E06", "Closure·OrderAndCleaning·False·" },
            { "SIS.T5.E07", "Closure·OrderAndCleaning·False·" }
        };

        private static TaskDefinition Task(int number) =>
            AssetDatabase.LoadAssetAtPath<TaskDefinition>($"Assets/SENA/DATA/Sistemas/Tarea_{number}.asset");

        // Falla si cambia una meta: altera el evento de tiempo (Presión) y el límite de cada tarea.
        [Test]
        public void Metas_SinCambios()
        {
            for (int i = 0; i < Goals.Length; i++)
                Assert.AreEqual(Goals[i], Task(i + 1).goalSeconds, $"Tarea {i + 1}");
        }

        // Falla si se agrega, quita o reclasifica un evento evaluable de M05.
        [Test]
        public void Eventos_SinCambios()
        {
            Dictionary<string, string> actual = Enumerable.Range(1, 5)
                .SelectMany(number => Task(number).events)
                .ToDictionary(e => e.id, e => $"{e.variable}·{e.errorType}·{e.blocking}·{e.actionKey}");

            CollectionAssert.AreEquivalent(Events.Keys, actual.Keys);
            foreach (KeyValuePair<string, string> pair in Events)
                Assert.AreEqual(pair.Value, actual[pair.Key], pair.Key);
        }
    }
}
