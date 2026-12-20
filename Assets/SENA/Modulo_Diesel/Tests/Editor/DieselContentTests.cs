using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sena.Core;
using Sena.EditorTools;
using Sena.Modulo.Diesel.Editor;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Diesel.Tests
{
    /// <summary>Datos y arte de M04: lo que se edita por fuera del código sigue siendo coherente entre sí.</summary>
    public sealed class DieselContentTests
    {
        private static DieselParameters Parameters => AssetDatabase.LoadAssetAtPath<DieselParameters>("Assets/SENA/DATA/Diesel/Parametros_Diesel.asset");

        [Test]
        public void LaPresionCorrectaDeLaPlanilla_EsLaDelEscaner()
        {
            FormField pressure = Parameters.inspection.pressure;
            Assert.AreEqual($"{Parameters.inspection.pressurePsi:0} PSI", pressure.options[pressure.expected]);
        }

        [Test]
        public void CadaCampoDePlanilla_TieneOpcionesDistintasYRespuesta()
        {
            InspectionParameters inspection = Parameters.inspection;
            foreach (FormField field in Parameters.workOrder.Append(inspection.component).Append(inspection.pressure))
            {
                Assert.GreaterOrEqual(field.options.Length, 2, field.title);
                CollectionAssert.AllItemsAreUnique(field.options, field.title);
                Assert.Less(field.expected, field.options.Length, field.title);
            }
        }

        [Test]
        public void ElOrdenDeAflojado_IncluyeLosOchoPernosUnaVez() =>
            CollectionAssert.AreEquivalent(Enumerable.Range(0, 8), Parameters.cover.looseningOrder);

        /// <summary>Anexo técnico, §8: un evento por captura, el mismo número en todas las ejecuciones y solo los del guion.</summary>
        [Test]
        public void CadaCaptura_TieneSuInterferencia_YSalenTodasLasDelGuion()
        {
            EmissionsParameters emissions = Parameters.emissions;
            Assert.AreEqual(emissions.capture.requiredValid, emissions.interferences.perRun);
            CollectionAssert.AreEquivalent(new[] { "humo", "desconexion", "gota" }, emissions.interferences.variants);

            var deck = new AnomalyDeck(emissions.interferences);
            var seen = new HashSet<string>();
            AnomalyDraw previous = null;
            for (int seed = 0; seed < 300; seed++)
            {
                AnomalyDraw draw = deck.Draw(seed, previous?.Variants);
                CollectionAssert.AllItemsAreUnique(draw.Variants);
                Assert.IsFalse(draw.RepeatsPrevious, "Dos partidas seguidas no presentan lo mismo.");
                seen.Add(string.Join(">", draw.Variants));
                previous = draw;
            }
            Assert.AreEqual(6, seen.Count, "Salen todas las combinaciones de dos interferencias.");
        }

        [Test]
        public void LasUltimasInterferencias_SeRecuerdanEntrePartidas()
        {
            IReadOnlyList<string> before = LastInterferences.Load();
            try
            {
                LastInterferences.Save(new[] { "gota", "humo" });
                CollectionAssert.AreEqual(new[] { "gota", "humo" }, LastInterferences.Load());
            }
            finally
            {
                LastInterferences.Save(before);
            }
        }

        [Test]
        public void CadaModeloDelContrato_ExisteConSusAnclajes()
        {
            foreach (ModelSpec spec in DieselArt.Contract.Models)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelKit.PathOf(DieselArt.Folder, spec.file));
                Assert.IsNotNull(prefab, spec.file);
                Assert.IsNotEmpty(prefab.GetComponentsInChildren<MeshFilter>(true).Where(m => m.sharedMesh != null), $"{spec.file} no tiene mallas.");
                string[] names = prefab.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToArray();
                foreach (AnchorSpec anchor in spec.anchors) CollectionAssert.Contains(names, anchor.name, spec.file);
            }
        }
    }
}
