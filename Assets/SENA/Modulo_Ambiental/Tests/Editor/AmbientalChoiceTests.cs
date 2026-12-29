using System.Linq;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using Sena.Tests.Editor;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Ambiental.Tests
{
    /// <summary>
    /// Elegir orilla y terreno sin pistas: mientras se elige no está a la vista ninguna herramienta, ninguna silueta ni
    /// nada del trabajo que espera en el sitio correcto. Se juzga mirando la orilla y el suelo.
    /// </summary>
    public sealed class AmbientalChoiceTests
    {
        private const string ScenePath = "Assets/SENA/Modulo_Ambiental/Escenas/Modulo1_Ambiental.unity";

        private OpenedScene _opened;

        [OneTimeSetUp]
        public void OpenScene() => _opened = new OpenedScene(ScenePath);

        [OneTimeTearDown]
        public void CloseScene() => _opened?.Dispose();

        private SerializedObject Task<T>() where T : TaskController => new SerializedObject(SceneAudit.AllComponents<T>(_opened.Scene).Single());

        private static GameObject[] Refs(SerializedObject task, string field)
        {
            SerializedProperty p = task.FindProperty(field);
            return Enumerable.Range(0, p.arraySize).Select(i => (GameObject)p.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        }

        private static GameObject Ref(SerializedObject task, string field) => (GameObject)task.FindProperty(field).objectReferenceValue;

        /// <summary>Lo que queda a la vista mientras se elige no trae nada que se tome ni nada que se suelte en un sitio.</summary>
        private static void NothingOfTheWorkInSight(SerializedObject task)
        {
            GameObject[] visible = Refs(task, "content").Except(Refs(task, "hiddenUntilReached")).ToArray();
            CollectionAssert.IsEmpty(visible.SelectMany(v => v.GetComponentsInChildren<DropZone>(true)).Select(z => z.name), "Una silueta a la vista señala el sitio.");
            CollectionAssert.IsEmpty(visible.SelectMany(v => v.GetComponentsInChildren<ToolItem>(true)).Select(t => t.DisplayName), "Una herramienta a la vista señala el sitio.");
        }

        [Test]
        public void SueloBlandoYRocoso_EsperanALaPersona()
        {
            SerializedObject task = Task<SoilSampleTask>();
            GameObject[] hidden = Refs(task, "hiddenUntilReached");
            CollectionAssert.AreEquivalent(new[] { Ref(task, "softSite"), Ref(task, "rockySite"), Ref(task, "augerSite") }, hidden);
            CollectionAssert.DoesNotContain(hidden, null);
            CollectionAssert.IsSubsetOf(hidden, Refs(task, "content"));
        }

        [Test]
        public void AlElegirTerreno_NoSeVeNadaDelTrabajo() => NothingOfTheWorkInSight(Task<SoilSampleTask>());

        /// <summary>El barreno se comparte entre los dos sitios: no puede colgar de uno solo, o no estaría en el otro.</summary>
        [Test]
        public void ElBarreno_NoCuelgaDeNingunSitio()
        {
            SerializedObject task = Task<SoilSampleTask>();
            Transform auger = ((Component)task.FindProperty("auger").objectReferenceValue).transform;
            Assert.IsTrue(auger.IsChildOf(Ref(task, "augerSite").transform));
            Assert.IsFalse(auger.IsChildOf(Ref(task, "softSite").transform));
            Assert.IsFalse(auger.IsChildOf(Ref(task, "rockySite").transform));
        }

        [Test]
        public void JuntoAlAgua_EsperaALaPersona()
        {
            SerializedObject task = Task<WaterSampleTask>();
            GameObject site = Ref(task, "waterSite");
            Assert.IsNotNull(site);
            CollectionAssert.AreEquivalent(new[] { site }, Refs(task, "hiddenUntilReached"));
            CollectionAssert.Contains(Refs(task, "content"), site);
        }

        [Test]
        public void AlElegirOrilla_NoSeVeNadaDelTrabajo() => NothingOfTheWorkInSight(Task<WaterSampleTask>());
    }
}
