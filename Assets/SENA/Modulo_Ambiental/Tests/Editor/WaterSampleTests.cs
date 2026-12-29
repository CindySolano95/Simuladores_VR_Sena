using Sena.Interaction;
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Sena.Modulo.Ambiental.Tests
{
    /// <summary>Lógica de la muestra de agua, sin escena: lo que llegó en la maleta, el frasco y la sonda.</summary>
    public sealed class WaterSampleTests
    {
        private static readonly Vector3 Upstream = Vector3.left;

        // ---------- Maleta ----------

        [Test]
        public void SinRegistroDeLaMaleta_TodoEstaListo()
        {
            var kit = new KitInventory();
            foreach (KitElement element in System.Enum.GetValues(typeof(KitElement)))
                Assert.AreEqual(KitCondition.Ready, kit.ConditionOf(element));
        }

        [Test]
        public void CadaElementoQueNoSeGuardo_Falta()
        {
            foreach (KitElement left in System.Enum.GetValues(typeof(KitElement)))
            {
                var kit = new KitInventory();
                kit.Record(System.Enum.GetValues(typeof(KitElement)).Cast<KitElement>().Where(e => e != left).Select(e => (e, true)));
                foreach (KitElement element in System.Enum.GetValues(typeof(KitElement)))
                    Assert.AreEqual(element == left ? KitCondition.Missing : KitCondition.Ready, kit.ConditionOf(element), $"{left} → {element}");
            }
        }

        [Test]
        public void ElMultiparametroDescargado_NoSirve()
        {
            var kit = new KitInventory();
            kit.Record(new[] { (KitElement.Multiparameter, false) });
            Assert.AreEqual(KitCondition.Drained, kit.ConditionOf(KitElement.Multiparameter));

            kit.Record(new[] { (KitElement.Multiparameter, false), (KitElement.Multiparameter, true) });
            Assert.AreEqual(KitCondition.Ready, kit.ConditionOf(KitElement.Multiparameter), "Si lleva los dos, usa el cargado.");
        }

        [Test]
        public void LoQueFalta_SoloDeLoQueSePide()
        {
            var kit = new KitInventory();
            kit.Record(new[] { (KitElement.Bottle, true) });
            CollectionAssert.AreEqual(new[] { KitElement.Gloves }, kit.Lacking(KitElement.Gloves, KitElement.Bottle).Select(l => l.element));
        }

        // ---------- Aviso de reposición ----------

        [TestCase(KitElement.Gloves, "Te faltan los guantes de nitrilo: tómalos de la mesa de reposición.")]
        [TestCase(KitElement.Bottle, "Te falta el frasco ámbar: tómalo de la mesa de reposición.")]
        [TestCase(KitElement.Multiparameter, "Te falta el multiparámetro: tómalo de la mesa de reposición.")]
        [TestCase(KitElement.Forms, "Te faltan las planillas: tómalas de la mesa de reposición.")]
        [TestCase(KitElement.Pen, "Te falta el esfero: tómalo de la mesa de reposición.")]
        [TestCase(KitElement.Cooler, "Te falta la nevera de icopor: tómala de la mesa de reposición.")]
        public void UnElementoQueFalta_SeNombraSolo(KitElement element, string expected)
        {
            Assert.AreEqual(expected, SupplyNotice.For(new[] { (element, KitCondition.Missing) }));
        }

        [Test]
        public void DosQueFaltanEnElMismoPaso_SalenEnUnSoloAviso()
        {
            Assert.AreEqual("Te faltan las planillas y el esfero: tómalos de la mesa de reposición.",
                SupplyNotice.For(new[] { (KitElement.Forms, KitCondition.Missing), (KitElement.Pen, KitCondition.Missing) }));
        }

        [Test]
        public void LaBateriaDescargada_TieneSuPropioAviso()
        {
            Assert.AreEqual("Batería descargada: toma el multiparámetro de la mesa de reposición.",
                SupplyNotice.For(new[] { (KitElement.Multiparameter, KitCondition.Drained) }));
        }

        [Test]
        public void SinFaltantes_NoHayAviso()
        {
            Assert.IsNull(SupplyNotice.For(new (KitElement, KitCondition)[0]));
        }

        // ---------- Frasco ----------

        [Test]
        public void ElFrascoTapado_NoSeLlena()
        {
            var bottle = new BottleSampling(1f);
            bottle.Tick(0.5f, true, Vector3.down, Upstream);
            bottle.Tick(2f, true, Upstream, Upstream);
            Assert.AreEqual(BottlePhase.Closed, bottle.Phase);
        }

        [Test]
        public void BocaAbajoYContraLaCorriente_SeLlenaSinError()
        {
            var bottle = Opened(out Counter wrong);
            bottle.Tick(0.1f, true, Vector3.down, Upstream);
            bottle.Tick(0.6f, true, Upstream, Upstream);
            Assert.AreEqual(BottlePhase.Open, bottle.Phase, "Aún no se llena del todo.");
            bottle.Tick(0.6f, true, Upstream, Upstream);
            Assert.AreEqual(BottlePhase.Filled, bottle.Phase);
            Assert.AreEqual(0, wrong.Value);
        }

        [Test]
        public void EntrarBocaArriba_EsUnError_UnaVezPorEntrada()
        {
            var bottle = Opened(out Counter wrong);
            bottle.Tick(0.1f, true, Vector3.up, Upstream);
            bottle.Tick(0.1f, true, Vector3.up, Upstream);
            Assert.AreEqual(1, wrong.Value);
            bottle.Tick(0.1f, false, Vector3.up, Upstream);
            bottle.Tick(0.1f, true, Vector3.up, Upstream);
            Assert.AreEqual(2, wrong.Value);
        }

        [Test]
        public void ABocaHaciaLaCorriente_NoSeLlena()
        {
            var bottle = Opened(out _);
            bottle.Tick(0.1f, true, Vector3.down, Upstream);
            bottle.Tick(5f, true, -Upstream, Upstream);
            Assert.AreEqual(BottlePhase.Open, bottle.Phase);
        }

        [Test]
        public void SacarloAntesDeLlenarse_EmpiezaDeNuevo()
        {
            var bottle = Opened(out _);
            bottle.Tick(0.1f, true, Vector3.down, Upstream);
            bottle.Tick(0.8f, true, Upstream, Upstream);
            bottle.Tick(0.1f, false, Upstream, Upstream);
            bottle.Tick(0.1f, true, Vector3.down, Upstream);
            bottle.Tick(0.8f, true, Upstream, Upstream);
            Assert.AreEqual(BottlePhase.Open, bottle.Phase);
        }

        [Test]
        public void TaparloBajoElAgua_LoSella()
        {
            BottleSampling bottle = Full();
            Assert.AreEqual(CapResult.Sealed, bottle.Cap(true));
            Assert.AreEqual(BottlePhase.Sealed, bottle.Phase);
        }

        [Test]
        public void TaparloFueraDelAgua_DejaBurbujas_YHayQueLlenarloOtraVez()
        {
            BottleSampling bottle = Full();
            Assert.AreEqual(CapResult.Bubbles, bottle.Cap(false));
            Assert.AreEqual(BottlePhase.Open, bottle.Phase);
            Assert.AreEqual(0f, bottle.Progress);
        }

        [Test]
        public void TaparloVacio_NoHaceNada()
        {
            var bottle = Opened(out _);
            Assert.AreEqual(CapResult.Ignored, bottle.Cap(true));
            Assert.AreEqual(BottlePhase.Open, bottle.Phase);
        }

        private sealed class Counter { public int Value; }

        private static BottleSampling Opened(out Counter wrong)
        {
            var bottle = new BottleSampling(1f);
            var counter = new Counter();
            bottle.WrongEntry += () => counter.Value++;
            Assert.IsTrue(bottle.Uncap());
            wrong = counter;
            return bottle;
        }

        private static BottleSampling Full()
        {
            BottleSampling bottle = Opened(out _);
            bottle.Tick(0.1f, true, Vector3.down, Upstream);
            bottle.Tick(2f, true, Upstream, Upstream);
            Assert.AreEqual(BottlePhase.Filled, bottle.Phase);
            return bottle;
        }

        // ---------- Sonda ----------

        [Test]
        public void LaSondaQuieta_SeFijaAlTiempo()
        {
            var probe = new ProbeReading(3f);
            probe.Tick(0.1f, ProbeContact.Outside);
            Assert.AreEqual(ProbePhase.Out, probe.Phase);
            probe.Tick(2f, ProbeContact.Clear);
            Assert.AreEqual(ProbePhase.Stabilizing, probe.Phase);
            probe.Tick(1.1f, ProbeContact.Clear);
            Assert.AreEqual(ProbePhase.Fixed, probe.Phase);
        }

        [Test]
        public void TocarFondoOParedes_ReiniciaYSeAvisaUnaVezPorToque()
        {
            var probe = new ProbeReading(3f);
            int touches = 0;
            probe.Touched += () => touches++;
            probe.Tick(2.5f, ProbeContact.Clear);
            probe.Tick(0.1f, ProbeContact.Touching);
            probe.Tick(0.1f, ProbeContact.Touching);
            Assert.AreEqual(1, touches);
            Assert.AreEqual(0f, probe.Progress);
            probe.Tick(1f, ProbeContact.Clear);
            probe.Tick(0.1f, ProbeContact.Touching);
            Assert.AreEqual(2, touches);
        }

        [Test]
        public void SacarlaAntesDeFijar_EmpiezaDeNuevo_YFijadaSeQueda()
        {
            var probe = new ProbeReading(3f);
            probe.Tick(2.5f, ProbeContact.Clear);
            probe.Tick(0.1f, ProbeContact.Outside);
            Assert.AreEqual(ProbePhase.Out, probe.Phase);
            probe.Tick(3.1f, ProbeContact.Clear);
            probe.Tick(0.1f, ProbeContact.Outside);
            probe.Tick(0.1f, ProbeContact.Touching);
            Assert.AreEqual(ProbePhase.Fixed, probe.Phase);
        }

        [TestCase(0f, 0.05f, ProbeContact.Clear)]
        [TestCase(0f, 0.005f, ProbeContact.Touching)]
        [TestCase(0.026f, 0.05f, ProbeContact.Touching)]
        [TestCase(0.034f, 0.05f, ProbeContact.Touching)]
        [TestCase(0.06f, 0.05f, ProbeContact.Outside)]
        [TestCase(0f, 0.13f, ProbeContact.Outside)]
        [TestCase(0f, -0.05f, ProbeContact.Outside)]
        public void DondeEstaLaPuntaDeLaSonda(float radial, float height, ProbeContact expected)
        {
            Assert.AreEqual(expected, ProbePlacement.Classify(new Vector3(radial, height, 0f), 0.03f, 0.12f, 0.008f));
        }

        // ---------- Guía de la medición ----------

        [TestCase(false, false, ProbePhase.Out, ProbeGuide.PlaceBottle)]
        [TestCase(false, true, ProbePhase.Out, ProbeGuide.PlaceBottle)]
        [TestCase(true, false, ProbePhase.Out, ProbeGuide.TakeProbe)]
        [TestCase(true, true, ProbePhase.Out, ProbeGuide.InsertProbe)]
        [TestCase(true, true, ProbePhase.Stabilizing, ProbeGuide.HoldStill)]
        // Con la asistencia la sonda lee sin estar en la mano.
        [TestCase(true, false, ProbePhase.Stabilizing, ProbeGuide.HoldStill)]
        [TestCase(true, true, ProbePhase.Fixed, ProbeGuide.Done)]
        [TestCase(false, false, ProbePhase.Fixed, ProbeGuide.Done)]
        public void LaGuia_PideElPasoQueFalta(bool bottleOnStand, bool probeInHand, ProbePhase phase, ProbeGuide expected)
        {
            Assert.AreEqual(expected, ProbeGuidance.Next(bottleOnStand, probeInHand, phase));
        }

        [Test]
        public void LaPantalla_DiceQueHacerEnCadaPaso()
        {
            var node = new GameObject("Pantalla", typeof(RectTransform));
            try
            {
                TextMeshProUGUI status = new GameObject("Estado", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                TextMeshProUGUI value = new GameObject("Valor", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                var spinner = new GameObject("Giro");
                foreach (Component part in new Component[] { status, value }) part.transform.SetParent(node.transform, false);
                spinner.transform.SetParent(node.transform, false);
                ProbeScreen screen = node.AddComponent<ProbeScreen>();
                var serialized = new SerializedObject(screen);
                serialized.FindProperty("status").objectReferenceValue = status;
                serialized.FindProperty("value").objectReferenceValue = value;
                serialized.FindProperty("spinner").objectReferenceValue = spinner;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                var said = new Dictionary<ProbeGuide, string>();
                foreach (ProbeGuide guide in Enum.GetValues(typeof(ProbeGuide)))
                {
                    screen.Show(guide, 18.4f);
                    Assert.IsNotEmpty(status.text, guide.ToString());
                    CollectionAssert.DoesNotContain(said.Values, status.text, "Cada paso tiene su propio texto.");
                    said[guide] = status.text;
                    Assert.AreEqual(guide == ProbeGuide.Done ? ProbeScreen.Format(18.4f) : "-- °C", value.text, guide.ToString());
                    Assert.AreEqual(guide == ProbeGuide.HoldStill, spinner.activeSelf, "El giro solo mientras se estabiliza.");
                }
                StringAssert.Contains("soporte", said[ProbeGuide.PlaceBottle]);
                StringAssert.Contains("sonda", said[ProbeGuide.TakeProbe]);
                StringAssert.Contains("frasco", said[ProbeGuide.InsertProbe]);
                StringAssert.Contains("no la muevas", said[ProbeGuide.HoldStill]);
                Assert.AreEqual("Fijo", said[ProbeGuide.Done], "La instrucción pide esperar a que diga «Fijo».");
            }
            finally
            {
                Object.DestroyImmediate(node);
            }
        }

        // ---------- Mesa de reposición ----------

        [TestCase(0.2f, 0f, 1f, 0.1f)]
        [TestCase(0.2f, 0.05f, 1f, 0.05f)]
        [TestCase(0.1f, 0f, 2f, 0.1f)]
        public void LoRepuesto_QuedaApoyadoSobreLaMesa(float height, float center, float scale, float expected)
        {
            var item = new GameObject("Repuesto");
            try
            {
                item.transform.localScale = Vector3.one * scale;
                BoxCollider box = item.AddComponent<BoxCollider>();
                box.size = new Vector3(0.1f, height, 0.1f);
                box.center = Vector3.up * center;
                Assert.AreEqual(expected, SupplyTable.RestHeight(item.transform), 1e-4f);
            }
            finally
            {
                Object.DestroyImmediate(item);
            }
        }

        [Test]
        public void LoRepuestoSinCaja_QuedaEnElPunto()
        {
            var item = new GameObject("Repuesto");
            try { Assert.AreEqual(0f, SupplyTable.RestHeight(item.transform)); }
            finally { Object.DestroyImmediate(item); }
        }
    }
}
