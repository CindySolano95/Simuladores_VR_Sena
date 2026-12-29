using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Sena.Runtime;
using Sena.Tests.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sena.Modulo.Agro.Tests
{
    /// <summary>
    /// La tarea de los terneros armada en la finca. Nada delata la respuesta: los tres terneros y los dos lados del
    /// acercamiento llevan la misma marca, y los dos sitios del peligro se señalan sin marca visible. Los sitios del ternero
    /// y del comedero esperan a que la persona llegue.
    /// </summary>
    public sealed class CalfSceneTests
    {
        private OpenedScene _opened;
        private CalfTask _task;

        [OneTimeSetUp]
        public void OpenScene()
        {
            _opened = new OpenedScene(AgroSceneTests.ScenePath);
            _task = SceneAudit.AllComponents<CalfTask>(_opened.Scene).Single();
        }

        [OneTimeTearDown]
        public void CloseScene() => _opened?.Dispose();

        private SerializedObject Serialized => new SerializedObject(_task);
        private T Field<T>(string name) where T : Object => (T)Serialized.FindProperty(name).objectReferenceValue;

        private T[] Items<T>(string array) where T : Object
        {
            SerializedProperty list = Serialized.FindProperty(array);
            return Enumerable.Range(0, list.arraySize).Select(i => (T)list.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        }

        /// <summary>Lo que ve la persona de un anillo: su tamaño en el mundo, su imagen y su color.</summary>
        private static string Look(SafeButton ring)
        {
            var rect = (RectTransform)ring.transform.parent;
            Image image = ring.GetComponent<Image>();
            Vector2 size = Vector2.Scale(rect.sizeDelta, rect.lossyScale);
            return $"{size.x:0.000}x{size.y:0.000} {image.sprite?.name} {image.color}";
        }

        [Test]
        public void LosTresTerneros_LlevanLaMismaMarca()
        {
            SafeButton[] rings = { Field<SafeButton>("weakRing"), Field<SafeButton>("activeRing"), Field<SafeButton>("thirdRing") };
            Assert.AreEqual(1, rings.Select(Look).Distinct().Count(), string.Join(" | ", rings.Select(Look)));
        }

        [Test]
        public void LosDosLadosDelAcercamiento_LlevanLaMismaMarca()
        {
            SafeButton[] rings = { Field<SafeButton>("sideRing"), Field<SafeButton>("behindRing") };
            Assert.AreEqual(1, rings.Select(Look).Distinct().Count(), string.Join(" | ", rings.Select(Look)));
        }

        /// <summary>D6: el anillo del costado queda al costado del animal y el otro detrás, medidos desde hacia dónde mira la cabeza.</summary>
        [Test]
        public void LosAnillosDelAcercamiento_QuedanAlCostadoYDetras()
        {
            var parameters = Field<AgroParameters>("parameters");
            Vector3 head = Serialized.FindProperty("calfHead").vector3Value;
            Transform calf = Field<Transform>("calfAxis");
            ApproachSide SideOf(string ring) =>
                CalfApproach.Classify(head, Field<SafeButton>(ring).transform.position - calf.position, parameters.calves.sideFrom, parameters.calves.sideTo);
            Assert.AreEqual(ApproachSide.Side, SideOf("sideRing"));
            Assert.AreEqual(ApproachSide.Behind, SideOf("behindRing"));
        }

        /// <summary>Los dos sitios del peligro se señalan igual y sin marca: la persona debe ver cuál tiene algo que lastime.</summary>
        [Test]
        public void LosSitiosDelPeligro_SeSenalanSinMarcaVisible()
        {
            SafeButton[] places = Items<SafeButton>("hazardPlaces");
            Assert.AreEqual(2, places.Length);
            foreach (SafeButton place in places)
            {
                Image image = place.GetComponent<Image>();
                Assert.IsTrue(image.raycastTarget, $"{place.name} no se puede señalar.");
                Assert.AreEqual(0f, image.color.a, 0.001f, $"{place.name} se ve.");
                Assert.AreEqual(0f, place.GetComponent<Button>().colors.highlightedColor.a * image.color.a, 0.001f, $"{place.name} se ilumina al apuntarle.");
            }
            string Parts(SafeButton b) => string.Join(",", b.GetComponents<Component>().Select(c => c.GetType().Name));
            Assert.AreEqual(Parts(places[0]), Parts(places[1]));
        }

        [Test]
        public void ElTerneroYElComedero_EsperanALaPersona()
        {
            GameObject[] hidden = Items<GameObject>("hiddenUntilReached");
            CollectionAssert.Contains(hidden, Field<GameObject>("calfSite"));
            CollectionAssert.Contains(hidden, Field<GameObject>("feederSite"));
        }

        /// <summary>El tablero común tiene siete filas: la tarea tiene un paso por cada punto de su instrucción.</summary>
        [Test]
        public void LaTarea_TieneUnPasoPorPuntoDeLaInstruccion()
        {
            TaskDefinition task = AssetDatabase.LoadAssetAtPath<TaskDefinition>("Assets/SENA/DATA/Agro/Tarea_3.asset");
            int items = Regex.Matches(task.instruction, @"^\d+\. ", RegexOptions.Multiline).Count;
            Assert.AreEqual(7, task.steps.Count);
            Assert.AreEqual(items, task.steps.Count);
            Assert.IsTrue(task.events.All(e => e.step >= 0 && e.step < task.steps.Count));
            CollectionAssert.AreEqual(Enumerable.Range(0, task.steps.Count).ToArray(), task.events.Select(e => e.step).Distinct().OrderBy(s => s).ToArray(),
                "Cada paso tiene al menos un evento.");
        }

        /// <summary>El tablero no anticipa lo que se juzga: ni el lado del acercamiento ni lo que se registra.</summary>
        [Test]
        public void ElTablero_NoDelataLasRespuestas()
        {
            TaskDefinition task = AssetDatabase.LoadAssetAtPath<TaskDefinition>("Assets/SENA/DATA/Agro/Tarea_3.asset");
            foreach (string step in task.steps)
            {
                StringAssert.DoesNotContain("costado", step);
                StringAssert.DoesNotContain("inapetencia", step);
            }
        }
    }
}
