using System.Linq;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using UnityEditor;
using UnityEngine;

namespace Sena.Tests.Editor
{
    /// <summary>Modo de asistencia: cada módulo decide si lo ofrece y nunca aparece donde no se pidió.</summary>
    public sealed class AssistanceTests
    {
        [TearDown]
        public void TearDown() => VisitSession.Reset();

        [TestCase(AssistanceMode.Disabled, false, false)]
        [TestCase(AssistanceMode.Disabled, true, false)]
        [TestCase(AssistanceMode.OnRequest, false, false)]
        [TestCase(AssistanceMode.OnRequest, true, true)]
        [TestCase(AssistanceMode.Always, false, true)]
        public void ElModuloDecideSiLoOfrece(AssistanceMode mode, bool requested, bool expected)
        {
            var module = ScriptableObject.CreateInstance<ModuleDefinition>();
            module.assistance = mode;
            Assert.AreEqual(expected, module.UsesAssistance(requested));
            Object.DestroyImmediate(module);
        }

        [Test]
        public void UnModuloNuevo_NaceConAsistenciaApagada()
        {
            var module = ScriptableObject.CreateInstance<ModuleDefinition>();
            Assert.AreEqual(AssistanceMode.Disabled, module.assistance);
            Object.DestroyImmediate(module);
        }

        // Llevar la asistencia a estos dos módulos necesita una autorización aparte.
        [TestCase("SIS")]
        [TestCase("MOT")]
        public void SistemasYMotores_LaTienenApagada(string code)
        {
            ModuleDefinition module = AssetDatabase.FindAssets("t:ModuleDefinition")
                .Select(g => AssetDatabase.LoadAssetAtPath<ModuleDefinition>(AssetDatabase.GUIDToAssetPath(g))).Single(m => m.code == code);
            Assert.AreEqual(AssistanceMode.Disabled, module.assistance);
        }

        // El ajuste es de una persona: la siguiente no puede heredarlo.
        [Test]
        public void LaSiguientePersona_EmpiezaSinAsistencia()
        {
            VisitSession.AssistanceRequested = true;
            VisitSession.Reset();
            Assert.IsFalse(VisitSession.AssistanceRequested);
        }

        [Test]
        public void ElDestino_SeCompletaUnaSolaVez_YConservaElAvance()
        {
            AssistTarget target = GameObject.CreatePrimitive(PrimitiveType.Cube).AddComponent<AssistTarget>();
            int completed = 0;
            float worked = 0f;
            target.Completed += _ => completed++;
            target.Worked += (_, portion) => worked += portion;

            Assert.IsFalse(target.Hold(target.Seconds * 0.6f));
            Assert.AreEqual(0.6f, target.Progress, 1e-3f);
            Assert.AreEqual(0, completed);
            Assert.IsTrue(target.Hold(target.Seconds * 0.6f), "Avisa el paso que completó el gesto, para que el rayo pida soltar.");
            Assert.IsFalse(target.Hold(target.Seconds));
            Assert.AreEqual(1, completed);
            Assert.AreEqual(1f, worked, 1e-3f, "El trabajo entregado suma exactamente un gesto.");

            target.Restart();
            Assert.AreEqual(0f, target.Progress);
            target.Hold(target.Seconds);
            Assert.AreEqual(2, completed);
            Object.DestroyImmediate(target.gameObject);
        }

        [Test]
        public void SinUnaTareaConAsistencia_ElDestinoNoResponde()
        {
            AssistTarget target = GameObject.CreatePrimitive(PrimitiveType.Cube).AddComponent<AssistTarget>();
            Assert.IsFalse(target.IsAvailable);
            Object.DestroyImmediate(target.gameObject);
        }
    }
}
