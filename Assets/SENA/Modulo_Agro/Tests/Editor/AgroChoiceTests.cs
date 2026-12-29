using System.Linq;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using Sena.Tests.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sena.Modulo.Agro.Tests
{
    /// <summary>
    /// Elegir la zona de siembra sin pistas: mientras se elige, nada del trabajo ni de pasos posteriores está a la vista,
    /// las tres zonas llevan el mismo anillo y la cinta mide lo mismo que dice.
    /// </summary>
    public sealed class AgroChoiceTests
    {
        private OpenedScene _opened;
        private SerializedObject _task;

        [OneTimeSetUp]
        public void OpenScene()
        {
            _opened = new OpenedScene(AgroSceneTests.ScenePath);
            _task = new SerializedObject(SceneAudit.AllComponents<PlantingTask>(_opened.Scene).Single());
        }

        [OneTimeTearDown]
        public void CloseScene() => _opened?.Dispose();

        private Object Ref(string field) => _task.FindProperty(field).objectReferenceValue;

        private GameObject[] Refs(string field)
        {
            SerializedProperty p = _task.FindProperty(field);
            return Enumerable.Range(0, p.arraySize).Select(i => (GameObject)p.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        }

        [Test]
        public void ElSueloSueltoYElEstante_EsperanALaPersona()
        {
            GameObject[] hidden = Refs("hiddenUntilReached");
            CollectionAssert.AreEquivalent(new[] { (GameObject)Ref("plotSite"), (GameObject)Ref("storeSite") }, hidden);
            CollectionAssert.IsSubsetOf(hidden, Refs("content"));
        }

        /// <summary>Lo que queda a la vista al elegir: los anillos y los guantes, nada que se suelte en un sitio ni se perfore.</summary>
        [Test]
        public void AlElegir_NoSeVeNingunaPiezaNiSiluetaDelTrabajo()
        {
            GameObject[] hidden = Refs("hiddenUntilReached");
            GameObject[] visible = Refs("content").Except(hidden).ToArray();
            string[] zones = visible.SelectMany(v => v.GetComponentsInChildren<DropZone>(true)).Select(z => z.name).ToArray();
            CollectionAssert.IsEmpty(zones, "Una zona de entrega a la vista muestra su silueta donde va el trabajo.");
            string[] tools = visible.SelectMany(v => v.GetComponentsInChildren<ToolItem>(true)).Select(t => t.DisplayName).ToArray();
            CollectionAssert.AreEquivalent(new[] { "Guantes de nitrilo" }, tools, "Solo los guantes, que van a cualquier zona, se ven al elegir.");
        }

        [Test]
        public void LasTresZonas_LlevanElMismoAnillo()
        {
            Transform[] rings = new[] { "stonyRing", "waterloggedRing", "looseRing" }.Select(f => ((Component)Ref(f)).GetComponentInParent<Canvas>(true).transform).ToArray();
            Assert.AreEqual(1, rings.Select(r => r.lossyScale.ToString("F4")).Distinct().Count(), "Los anillos tienen distinto tamaño.");
            Assert.AreEqual(1, rings.Select(r => string.Join(",", r.GetComponentsInChildren<Image>(true).Select(i => i.sprite ? i.sprite.name : "-") )).Distinct().Count(),
                "Los anillos se dibujan distinto.");
        }

        /// <summary>Cada anillo cae en medio de su zona: ninguno queda corrido hacia otra ni hacia el lote.</summary>
        [TestCase("stonyRing", "Zona_Pedregosa")]
        [TestCase("waterloggedRing", "Zona_Encharcada")]
        [TestCase("looseRing", "Zona_Suelta_Drenada")]
        public void ElAnillo_QuedaEnElCentroDeSuZona(string ring, string zone)
        {
            Vector3 at = ((Component)Ref(ring)).GetComponentInParent<Canvas>(true).transform.position;
            Vector3 center = SceneAudit.AllComponents<Renderer>(_opened.Scene).Single(r => r.name == zone).bounds.center;
            Assert.Less(Vector2.Distance(new Vector2(at.x, at.z), new Vector2(center.x, center.z)), 0.05f, $"El anillo está corrido del centro de {zone}.");
        }

        [Test]
        public void LaCinta_MideLaDistanciaDeSiembra()
        {
            var tape = new SerializedObject((Component)Ref("tape"));
            Vector3 anchor = ((Transform)tape.FindProperty("anchor").objectReferenceValue).position;
            Vector3 mark = ((Transform)tape.FindProperty("mark").objectReferenceValue).position;
            float spacing = ((AgroParameters)Ref("parameters")).planting.spacing;
            Assert.AreEqual(spacing, Vector3.Distance(anchor, mark), 0.005f, "La cinta tendida no mide lo que muestra la lectura.");
        }
    }
}
