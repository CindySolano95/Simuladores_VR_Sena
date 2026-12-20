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
        // Media apertura del visor hacia un lado más un giro leve de la cabeza.
        private const float EasyGlance = 45f + 15f;
        // Giro cómodo del cuello.
        private const float HeadTurn = 80f;
        private const float BoltRelief = 0.012f;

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

        /// <summary>Mirando el trabajo al frente, la lista de pasos se lee con un giro leve de la cabeza y ningún aviso la tapa.</summary>
        [Test]
        public void ElTablero_SeLeeCasiSinGirarLaCabeza()
        {
            TaskHud hud = Roots().SelectMany(r => r.GetComponentsInChildren<TaskHud>(true)).Single();
            RectTransform[] canvases = Canvases(hud.transform);
            RectTransform board = canvases.Single(c => c.name == "Lienzo"), notice = canvases.Single(c => c.name == "Aviso");
            var report = new StringBuilder();
            foreach (TaskController task in _tasks)
            {
                hud.MoveTo(task.HudSpot, task.NoticeSpot);
                foreach (float eyes in EyeHeights)
                {
                    Rect boardView = ViewFrom(task.PlayerSpot, eyes, board), noticeView = ViewFrom(task.PlayerSpot, eyes, notice);
                    string where = $"{task.name} · ojos a {eyes:0.00} m · tablero {boardView} · aviso {noticeView}";
                    if (Mathf.Max(-boardView.xMin, boardView.xMax) > EasyGlance) report.AppendLine("Muy a un lado: " + where);
                    if (boardView.Overlaps(noticeView)) report.AppendLine("El aviso tapa el tablero: " + where);
                }
            }
            Assert.IsEmpty(report.ToString(), report.ToString());
        }

        /// <summary>El orden de los pernos se aprende leyendo los números: ninguno tapa a otro ni queda detrás de una pieza.</summary>
        [Test]
        public void LosNumerosDeLosPernos_SeLeenTodosDesdeLaEstacion()
        {
            ValveCoverTask task = _tasks.OfType<ValveCoverTask>().Single();
            foreach (TaskController other in _tasks) other.SetContentActive(other == task);
            Physics.SyncTransforms();
            RectTransform[] numbers = task.GetComponentsInChildren<HoldTarget>(true)
                .SelectMany(b => b.GetComponentsInChildren<Canvas>(true)).Select(c => (RectTransform)c.transform).ToArray();
            Assert.AreEqual(8, numbers.Length);
            var report = new StringBuilder();
            foreach (float eyes in EyeHeights)
            {
                Rect[] views = numbers.Select(n => ViewFrom(task.PlayerSpot, eyes, n)).ToArray();
                for (int i = 0; i < numbers.Length; i++)
                {
                    string blockers = Blockers(task.PlayerSpot.position + Vector3.up * eyes, new[] { numbers[i] });
                    if (blockers.Length > 0) report.AppendLine($"Perno {i} · ojos a {eyes:0.00} m, detrás de: {blockers}");
                    for (int j = i + 1; j < numbers.Length; j++)
                        if (views[i].Overlaps(views[j])) report.AppendLine($"Pernos {i} y {j} · ojos a {eyes:0.00} m, encimados: {views[i]} y {views[j]}");
                }
            }
            Assert.IsEmpty(report.ToString(), report.ToString());
        }

        /// <summary>Un perno que no sale de la tapa parece pintado: la cabeza debe verse por encima de ella.</summary>
        [Test]
        public void LosPernos_SobresalenDeLaTapa()
        {
            ValveCoverTask task = Show<ValveCoverTask>();
            MeshCollider[] cover = Renderers(new UnityEditor.SerializedObject(task).FindProperty("cover").objectReferenceValue as Component)
                .Select(r => r.GetComponent<MeshCollider>()).Where(c => c != null && !c.name.StartsWith("Mancha")).ToArray();
            var report = new StringBuilder();
            foreach (HoldTarget bolt in BoltsOf(task))
            {
                float top = Renderers(bolt).SelectMany(WorldVertices).Max(v => Vector3.Dot(v - bolt.transform.position, bolt.Axis));
                float surface = Enumerable.Range(0, 8).Select(i => Quaternion.AngleAxis(45f * i, bolt.Axis) * bolt.transform.right * 0.018f)
                    .Max(side => HeightAt(cover, bolt.transform.position + side, bolt.Axis));
                if (top - surface < BoltRelief) report.AppendLine($"Perno en {bolt.transform.localPosition}: sobresale {(top - surface) * 1000f:0.0} mm");
            }
            Assert.IsEmpty(report.ToString(), report.ToString());
        }

        /// <summary>La pieza que se gira se ve desde la estación, cabe en la mano y tiene su rótulo al lado.</summary>
        [Test]
        public void LaPerillaDelManometro_SeVeYSuRotuloEstaAlLado()
        {
            TechnicalInspectionTask task = Show<TechnicalInspectionTask>();
            var fields = new UnityEditor.SerializedObject(task);
            var gauge = (ToolItem)fields.FindProperty("gauge").objectReferenceValue;
            var ring = (TwistRing)fields.FindProperty("thread").objectReferenceValue;
            Transform slot = task.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Espacio acople");
            (Vector3 position, Quaternion rotation) = (gauge.transform.position, gauge.transform.rotation);
            gauge.transform.SetPositionAndRotation(slot.position, slot.rotation);
            Physics.SyncTransforms();
            try
            {
                var knob = (Transform)new UnityEditor.SerializedObject(ring).FindProperty("visual").objectReferenceValue;
                Vector3[] points = Renderers(knob).SelectMany(WorldVertices).ToArray();
                Vector3 axis = ring.transform.up;
                float diameter = 2f * points.Max(v => Vector3.ProjectOnPlane(v - ring.transform.position, axis).magnitude);
                Assert.GreaterOrEqual(diameter, 0.06f, "La perilla es muy pequeña para girarla con la mano.");
                foreach (float eyes in EyeHeights)
                {
                    Vector3 eye = task.PlayerSpot.position + Vector3.up * eyes;
                    float seen = points.Count(p => Sees(eye, p, knob)) / (float)points.Length;
                    // Como mucho la mitad de los vértices mira a la persona.
                    Assert.Greater(seen, 0.35f, $"La perilla queda tapada con los ojos a {eyes:0.00} m.");
                }
                RectTransform sign = ring.GetComponentsInChildren<Canvas>(true).Select(c => (RectTransform)c.transform).Single();
                var corners = new Vector3[4];
                sign.GetWorldCorners(corners);
                float gap = new[] { (corners[0] + corners[1]) / 2f, (corners[1] + corners[2]) / 2f, (corners[2] + corners[3]) / 2f, (corners[3] + corners[0]) / 2f }
                    .Min(edge => Vector3.Distance(edge, ring.transform.position));
                Assert.Less(gap, 0.1f, "El rótulo debe quedar junto a la perilla.");
                Assert.IsEmpty(Blockers(task.PlayerSpot.position + Vector3.up * EyeHeights[0], new[] { sign }), "Algo tapa el rótulo de la perilla.");
            }
            finally
            {
                gauge.transform.SetPositionAndRotation(position, rotation);
                Physics.SyncTransforms();
            }
        }

        /// <summary>Para saber qué hay que tomar, cada objeto de la mesa dice su nombre sin que haya que agarrarlo.</summary>
        [Test]
        public void LosNombresDeLaMesa_SeLeenTodosDesdeLaEstacion()
        {
            WorkshopPreparationTask task = Show<WorkshopPreparationTask>();
            // El reloj y el anillo están en las manos hasta que se los quitan.
            NamePlate[] plates = task.GetComponentsInChildren<NamePlate>();
            ToolItem[] items = task.GetComponentsInChildren<ToolItem>();
            Assert.AreEqual(9, items.Length);
            CollectionAssert.AreEquivalent(items, plates.Select(p => p.GetComponentInParent<ToolItem>()));
            var report = new StringBuilder();
            foreach (float eyes in EyeHeights)
            {
                Vector3 eye = task.PlayerSpot.position + Vector3.up * eyes;
                RectTransform[] names = plates.Select(p => (RectTransform)p.transform).ToArray();
                foreach (RectTransform name in names) Face(name, eye);
                Physics.SyncTransforms();
                Rect[] views = names.Select(n => ViewFrom(task.PlayerSpot, eyes, n)).ToArray();
                for (int i = 0; i < names.Length; i++)
                {
                    string blockers = Blockers(eye, new[] { names[i] });
                    if (blockers.Length > 0) report.AppendLine($"{names[i].name} · ojos a {eyes:0.00} m, detrás de: {blockers}");
                    for (int j = i + 1; j < names.Length; j++)
                        if (views[i].Overlaps(views[j])) report.AppendLine($"{names[i].name} y {names[j].name} · ojos a {eyes:0.00} m, encimados: {views[i]} y {views[j]}");
                }
            }
            Assert.IsEmpty(report.ToString(), report.ToString());
        }

        /// <summary>Pone el rótulo como queda en el visor: sobre su objeto y de frente a los ojos.</summary>
        private static void Face(RectTransform plate, Vector3 eye)
        {
            float height = new UnityEditor.SerializedObject(plate.GetComponent<CaptionBillboard>()).FindProperty("height").floatValue;
            plate.position = plate.parent.position + Vector3.up * height;
            plate.rotation = Quaternion.LookRotation(plate.position - eye);
        }

        /// <summary>
        /// El visor no calcula la textura de profundidad: un humo que se desvanece con ella se ve en el computador
        /// y sale invisible en las gafas.
        /// </summary>
        [Test]
        public void ElHumo_NoDependeDeLaProfundidadQueElVisorNoCalcula()
        {
            ExhaustSmoke smoke = Roots().SelectMany(r => r.GetComponentsInChildren<ExhaustSmoke>(true)).Single();
            Material material = smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            foreach (string keyword in new[] { "_SOFTPARTICLES_ON", "_FADING_ON" })
                Assert.IsFalse(material.IsKeywordEnabled(keyword), keyword);
            Assert.IsFalse(material.IsKeywordEnabled("_EMISSION"), "Con brillo propio, el hollín se vería blanco.");
            StringAssert.EndsWith("Unlit", material.shader.name, "Calcular luz en cada capa de humo es muy costoso para el visor.");
        }

        /// <summary>La persona mira el monitor mientras mide: el humo sube a su lado, dentro de la vista y sin taparlo.</summary>
        [Test]
        public void ElHumo_SeVeMientrasSeMiraElMonitor()
        {
            EmissionsTestTask task = Show<EmissionsTestTask>();
            ExhaustSmoke smoke = task.GetComponentInChildren<ExhaustSmoke>(true);
            ParticleSystem.MainModule main = smoke.GetComponent<ParticleSystem>().main;
            Vector3 top = smoke.transform.position + smoke.transform.forward * (main.startSpeed.constant * main.startLifetime.constant);
            Vector3 monitor = task.GetComponentInChildren<EmissionsMonitor>(true).transform.position;
            foreach (float height in EyeHeights)
            {
                Vector3 eyes = task.PlayerSpot.position + Vector3.up * height;
                Assert.That(Vector3.Angle(monitor - eyes, top - eyes), Is.InRange(20f, 40f), $"Ojos a {height:0.00} m");
            }
        }

        /// <summary>El estante donde se guarda el manómetro se encuentra girando la cabeza, sin darse la vuelta, y nada tapa su rótulo.</summary>
        [Test]
        public void ElEstanteDeLimpieza_SeEncuentraGirandoLaCabeza()
        {
            TechnicalInspectionTask task = Show<TechnicalInspectionTask>();
            var fields = new UnityEditor.SerializedObject(task);
            var shelf = (DropZone)fields.FindProperty("shelf").objectReferenceValue;
            Vector3 place = task.PlayerSpot.InverseTransformPoint(shelf.transform.position);
            Assert.Less(Mathf.Abs(Mathf.Atan2(place.x, place.z) * Mathf.Rad2Deg), HeadTurn, "El estante queda muy atrás.");

            // La planilla ya se retiró cuando toca guardar.
            GameObject form = ((Component)fields.FindProperty("form").objectReferenceValue).gameObject;
            form.SetActive(false);
            Physics.SyncTransforms();
            try
            {
                RectTransform sign = Canvases(task.transform.Find("Contenido")).Single(c => c.name == "Etiqueta Estante de limpieza");
                foreach (float eyes in EyeHeights)
                    Assert.IsEmpty(Blockers(task.PlayerSpot.position + Vector3.up * eyes, new[] { sign }), $"Algo tapa el rótulo del estante con los ojos a {eyes:0.00} m.");
            }
            finally
            {
                form.SetActive(true);
            }
        }

        private T Show<T>() where T : TaskController
        {
            foreach (TaskController other in _tasks) other.SetContentActive(other is T);
            Physics.SyncTransforms();
            return _tasks.OfType<T>().Single();
        }

        private static HoldTarget[] BoltsOf(ValveCoverTask task) => task.GetComponentsInChildren<HoldTarget>(true).Where(b => b.name == "Perno").ToArray();

        private static MeshRenderer[] Renderers(Component owner) => owner.GetComponentsInChildren<MeshRenderer>(true);

        private static IEnumerable<Vector3> WorldVertices(MeshRenderer renderer) =>
            renderer.GetComponent<MeshFilter>().sharedMesh.vertices.Select(renderer.transform.TransformPoint);

        /// <summary>Altura de la superficie respecto al punto, siguiendo el eje.</summary>
        private static float HeightAt(MeshCollider[] surface, Vector3 point, Vector3 axis)
        {
            const float above = 0.3f;
            var ray = new Ray(point + axis * above, -axis);
            return surface.Max(c => c.Raycast(ray, out RaycastHit hit, 1f) ? above - hit.distance : float.MinValue);
        }

        private static bool Sees(Vector3 eye, Vector3 point, Transform own)
        {
            Vector3 toPoint = point - eye;
            return !Physics.RaycastAll(eye, toPoint.normalized, toPoint.magnitude - 0.002f, ~0, QueryTriggerInteraction.Ignore)
                .Any(hit => hit.collider.TryGetComponent(out MeshRenderer _) && (hit.collider.transform.IsChildOf(own) || hit.collider.GetComponentInParent<AutoHandPlayer>() == null));
        }

        /// <summary>Espacio que ocupa un lienzo en la mirada, en grados hacia la derecha y hacia arriba del frente de la persona.</summary>
        private static Rect ViewFrom(Transform person, float eyes, RectTransform canvas)
        {
            var corners = new Vector3[4];
            canvas.GetWorldCorners(corners);
            Vector3[] seen = corners.Select(c => person.InverseTransformPoint(c) - Vector3.up * eyes).ToArray();
            float[] side = seen.Select(p => Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg).ToArray();
            float[] rise = seen.Select(p => Mathf.Atan2(p.y, new Vector2(p.x, p.z).magnitude) * Mathf.Rad2Deg).ToArray();
            return Rect.MinMaxRect(side.Min(), rise.Min(), side.Max(), rise.Max());
        }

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
                        // Las cajas para agarrar o tocar no se ven: solo tapa lo que se dibuja.
                        if (!hit.collider.TryGetComponent(out MeshRenderer _)) continue;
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
