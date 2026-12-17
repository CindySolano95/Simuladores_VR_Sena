using System.Collections.Generic;
using System.Linq;
using System.Text;
using Autohand;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sena.Modulo.Diesel.Tests
{
    /// <summary>
    /// Desde los ojos de la persona, en cada estación, nada del garaje ni de la tarea tapa los paneles, el tablero ni los avisos.
    /// Se mira con la altura de alguien sentado ya ajustada y con la de alguien alto de pie.
    /// </summary>
    public sealed class DieselViewTests
    {
        private const string ScenePath = "Assets/SENA/Modulo_Diesel/Escenas/Modulo4_Diesel_Garaje.unity";
        private const int Columns = 9;
        private const int Rows = 5;
        private static readonly float[] EyeHeights = { 1.4f, 1.65f };

        private Scene _scene;
        private TaskController[] _tasks;

        [OneTimeSetUp]
        public void OpenGarage()
        {
            _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            // Para mirar como la persona, toda malla visible detiene la mirada. Nada de esto se guarda.
            foreach (MeshRenderer renderer in Roots().SelectMany(r => r.GetComponentsInChildren<MeshRenderer>(true)))
                if (renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null && !renderer.TryGetComponent(out Collider _))
                    renderer.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            _tasks = Roots().SelectMany(r => r.GetComponentsInChildren<TaskController>(true)).ToArray();
        }

        [OneTimeTearDown]
        public void CloseGarage() => EditorSceneManager.CloseScene(_scene, true);

        private IEnumerable<GameObject> Roots() => _scene.GetRootGameObjects();

        /// <summary>Las estaciones son de pie: sentado, la mesa y el motor quedarían a la altura de la cara y taparían el panel.</summary>
        [Test]
        public void LaPersonaSentada_SeSubeHastaLaAlturaComoda()
        {
            AutoHandRig rig = Roots().SelectMany(r => r.GetComponentsInChildren<AutoHandRig>(true)).Single();
            var fields = new UnityEditor.SerializedObject(rig);
            float comfortable = fields.FindProperty("comfortableEyes").floatValue;
            Assert.GreaterOrEqual(comfortable, EyeHeights.Min(), "Los paneles se revisan desde la altura cómoda.");
            Assert.GreaterOrEqual(fields.FindProperty("lowestCredibleEyes").floatValue, comfortable, "Por debajo de la altura cómoda la persona debe subir.");

            Rigidbody body = ((AutoHandPlayer)fields.FindProperty("player").objectReferenceValue).GetComponent<Rigidbody>();
            Assert.IsTrue(body.isKinematic && !body.useGravity, "Sin desplazamiento, el cuerpo no cae ni lo empujan.");
        }

        [Test]
        public void ElPanelDeInstrucciones_SeVeCompletoEnCadaEstacion() =>
            AssertClear(task => Roots().SelectMany(r => r.GetComponentsInChildren<FloatingPanel>(true))
                .Select(panel => (panel.name, (System.Action<float>)(eyes => panel.MoveTo(task.PanelSpot, eyes)), Canvases(panel.transform))));

        [Test]
        public void ElTableroYLosAvisos_SeVenCompletosEnCadaEstacion() =>
            AssertClear(task => Roots().SelectMany(r => r.GetComponentsInChildren<TaskHud>(true))
                .Select(hud => (hud.name, (System.Action<float>)(_ => hud.MoveTo(task.HudSpot, task.NoticeSpot)), Canvases(hud.transform))));

        private static RectTransform[] Canvases(Transform board) =>
            board.GetComponentsInChildren<Canvas>(true).Where(c => c.isRootCanvas || c.transform.parent == board).Select(c => (RectTransform)c.transform).ToArray();

        private void AssertClear(System.Func<TaskController, IEnumerable<(string name, System.Action<float> place, RectTransform[] canvases)>> boards)
        {
            var report = new StringBuilder();
            foreach (TaskController task in _tasks)
            {
                foreach (TaskController other in _tasks) other.SetContentActive(false);
                task.SetContentActive(true);
                foreach (float eyes in EyeHeights)
                {
                    Vector3 eye = task.PlayerSpot.position + Vector3.up * eyes;
                    foreach ((string name, System.Action<float> place, RectTransform[] canvases) in boards(task))
                    {
                        place(eyes);
                        Physics.SyncTransforms();
                        string blockers = Blockers(eye, canvases);
                        if (blockers.Length > 0) report.AppendLine($"{task.name} · {name} · ojos a {eyes:0.00} m: {blockers}");
                    }
                }
            }
            Assert.IsEmpty(report.ToString(), "Algo se interpone entre los ojos y el panel:\n" + report);
        }

        /// <summary>Lanza rayos a una cuadrícula de cada lienzo y nombra lo que se cruza antes de llegar.</summary>
        private static string Blockers(Vector3 eye, RectTransform[] canvases)
        {
            var hits = new Dictionary<string, int>();
            int total = 0;
            var corners = new Vector3[4];
            foreach (RectTransform canvas in canvases)
            {
                canvas.GetWorldCorners(corners);
                for (int column = 0; column < Columns; column++)
                for (int row = 0; row < Rows; row++)
                {
                    float u = Mathf.Lerp(0.03f, 0.97f, column / (Columns - 1f));
                    float v = Mathf.Lerp(0.03f, 0.97f, row / (Rows - 1f));
                    Vector3 point = Vector3.Lerp(Vector3.Lerp(corners[0], corners[3], u), Vector3.Lerp(corners[1], corners[2], u), v);
                    Vector3 toPoint = point - eye;
                    total++;
                    foreach (RaycastHit hit in Physics.RaycastAll(eye, toPoint.normalized, toPoint.magnitude - 0.005f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider.transform.IsChildOf(canvas) || hit.collider.GetComponentInParent<AutoHandPlayer>() != null) continue;
                        string name = hit.collider.name;
                        hits[name] = hits.TryGetValue(name, out int count) ? count + 1 : 1;
                    }
                }
            }
            return string.Join(", ", hits.OrderByDescending(h => h.Value).Select(h => $"{h.Key} ({h.Value}/{total})"));
        }
    }
}
