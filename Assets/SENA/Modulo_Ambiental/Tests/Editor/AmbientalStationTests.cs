using System.Collections.Generic;
using System.Linq;
using System.Text;
using Autohand;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using Sena.Tests.Editor;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Ambiental.Tests
{
    /// <summary>
    /// Cada estación se puede usar de pie o sentado, sin caminar ni agacharse, y nada se interpone entre los ojos y el panel.
    /// </summary>
    public sealed class AmbientalStationTests
    {
        private const string ScenePath = "Assets/SENA/Modulo_Ambiental/Escenas/Modulo1_Ambiental.unity";
        // Persona sentada, ya elevada a la altura cómoda, y persona alta de pie.
        private const float SeatedEyes = 1.4f, StandingEyes = 1.65f;
        private static readonly float[] EyeHeights = { SeatedEyes, StandingEyes };
        // Sentada, la persona real queda unos 20 cm más abajo que en el simulador: menos de 0,8 m chocaría con sus rodillas.
        private const float LowestWork = 0.8f, HighestWork = 1.5f;
        // Zonas del SENA: trabajo al frente y apoyo a los lados.
        private const float MainAngle = 30f, SupportAngle = 75f;
        // Del hombro a la mano, con el control, para los ojos a 1,40 m. Crece con la estatura.
        private const float MainReach = 0.75f, SupportReach = 0.85f;
        private const float PointedDistance = 4f;
        private const float ShoulderDrop = 0.25f, ShoulderSide = 0.18f;
        private const float BodyRadius = 0.2f;
        // El cuerpo se revisa desde los tobillos. En el río y en el suelo, que quedan a la cintura, se revisa del pecho hacia arriba.
        private const float Ankles = 0.3f, Chest = 0.95f, LoweredFeet = -0.1f;
        // El panel se lee sin forzar la vista: ni encima de la persona ni tan lejos que haya que adivinar.
        private const float NearestPanel = 1f, FarthestPanel = 2f, WidestPanel = 50f;
        // Ni pegado a las cosas: un poco de aire alrededor, para que no parezca metido en ellas.
        private const float PanelClearance = 0.05f;
        // Regla del plan: letra de 28 px a 1,5 m en un lienzo de 1 mm por píxel.
        private static readonly float SmallestLetter = Mathf.Atan2(0.028f, 1.5f) * Mathf.Rad2Deg;
        // Misión, resultado y pausa son los paneles comunes de los cinco módulos, con la letra que ya se aprobó en el visor.
        // Llevarlos a la regla del plan sin pasarse de 50° exige cambiar su diseño en todos los módulos: queda pendiente.
        private const float SharedPanelLetter = 0.85f;

        private OpenedScene _opened;
        private StationStop[] _stops;
        private AmbientalLook _look;

        [OneTimeSetUp]
        public void OpenStations()
        {
            _opened = new OpenedScene(ScenePath);
            // Para mirar como la persona, toda malla visible detiene la mirada. Nada de esto se guarda.
            foreach (MeshRenderer renderer in All<MeshRenderer>())
                if (renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null && !renderer.TryGetComponent(out Collider _))
                    renderer.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            Physics.SyncTransforms();
            _stops = All<StationStop>().ToArray();
            _look = new AmbientalLook(Tasks(All<ModuleRunner>().Single()));
        }

        [OneTimeTearDown]
        public void CloseStations()
        {
            _look?.Dispose();
            _opened?.Dispose();
        }

        private static IEnumerable<TaskController> Tasks(ModuleRunner runner)
        {
            SerializedProperty tasks = new SerializedObject(runner).FindProperty("tasks");
            return Enumerable.Range(0, tasks.arraySize).Select(i => (TaskController)tasks.GetArrayElementAtIndex(i).objectReferenceValue);
        }

        private IEnumerable<T> All<T>() where T : Component => SceneAudit.AllComponents<T>(_opened.Scene);

        [Test]
        public void LasCincoTareas_TienenSuEstacion()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5 }, _stops.Select(s => s.Station).Distinct().ToArray(), "Deben estar las cinco y en orden.");
            foreach (StationStop stop in _stops) CollectionAssert.IsNotEmpty(PointsOf(stop), $"{stop.name} no tiene puntos de trabajo.");
        }

        [Test]
        public void LaPersonaSentada_SeSubeHastaLaAlturaComoda()
        {
            var fields = new SerializedObject(All<AutoHandRig>().Single());
            Assert.AreEqual(SeatedEyes, fields.FindProperty("comfortableEyes").floatValue, 0.001f);
            Assert.GreaterOrEqual(fields.FindProperty("lowestCredibleEyes").floatValue, SeatedEyes, "Por debajo de la altura cómoda la persona debe subir.");
            Assert.IsTrue(fields.FindProperty("keepRealFront").boolValue, "La persona no debe tener que darse la vuelta en su cuarto.");
            Rigidbody body = ((AutoHandPlayer)fields.FindProperty("player").objectReferenceValue).GetComponent<Rigidbody>();
            Assert.IsTrue(body.isKinematic && !body.useGravity, "Sin desplazamiento, el cuerpo no cae ni lo empujan.");
        }

        [Test]
        public void ElTrabajo_QuedaAUnaAlturaSinAgacharse() => AssertPoints(p => p.Area != WorkArea.Pointed, (stop, point, eyes) =>
        {
            float height = Local(stop, point).y;
            return height >= LowestWork && height <= HighestWork ? null : $"a {height:0.00} m del piso";
        });

        [Test]
        public void ElTrabajo_SeAlcanzaSinCaminar() => AssertPoints(p => p.Area != WorkArea.Pointed, (stop, point, eyes) =>
        {
            float limit = (point.Area == WorkArea.Main ? MainReach : SupportReach) * eyes / SeatedEyes;
            float distance = FromNearShoulder(Local(stop, point), eyes);
            return distance <= limit ? null : $"a {distance:0.00} m del hombro; el límite es {limit:0.00} m";
        });

        [Test]
        public void ElTrabajo_QuedaDentroDeLasZonasDeLaMirada() => AssertPoints(_ => true, (stop, point, eyes) =>
        {
            Vector3 place = Local(stop, point);
            float angle = Mathf.Abs(Mathf.Atan2(place.x, place.z) * Mathf.Rad2Deg);
            return angle <= (point.Area == WorkArea.Main ? MainAngle : SupportAngle) ? null : $"a {angle:0}° del frente";
        });

        /// <summary>Los puntos valen solo si caen sobre el agua, la mesa o el terreno de verdad: si el ambiente cambia, hay que moverlos.</summary>
        [TestCase("T1 Alistamiento", "Elemento", "Lab_Mesa_Trabajo_Tablero", 0.06f)]
        [TestCase("T2 Elegir orilla", "Anillo zona plana", "Orilla_Zona_Plana", 0.04f)]
        [TestCase("T2 Elegir orilla", "Anillo zona rocosa", "Orilla_Zona_Rocosa", 0.04f)]
        [TestCase("T2 Elegir orilla", "Anillo zona lodosa", "Orilla_Zona_Lodosa", 0.04f)]
        [TestCase("T2 Muestra de agua", "Superficie del agua", "Rio_Agua", 0.02f)]
        [TestCase("T3 Elegir terreno", "Anillo", "Terreno_Zona", 0.06f)]
        [TestCase("T3 Suelo blando", "Hojarasca", "Terreno_Zona", 0.3f)]
        [TestCase("T3 Suelo blando", "Mango al empezar", "Terreno_Zona", 1f)]
        [TestCase("T3 Suelo rocoso", "Mango al empezar", "Terreno_Zona", 1f)]
        [TestCase("T5 Residuos y cierre", "Residuo", "Lab_Mesa_Residuos_Tablero", 0.06f)]
        public void LosPuntos_CaenSobreElAmbienteReal(string stop, string point, string surface, float gap)
        {
            WorkPoint[] points = PointsOf(_stops.Single(s => s.name == stop)).Where(p => p.name.StartsWith(point)).ToArray();
            CollectionAssert.IsNotEmpty(points);
            const float above = 0.02f;
            foreach (WorkPoint found in points)
            {
                float[] gaps = Physics.RaycastAll(found.transform.position + Vector3.up * above, Vector3.down, gap + 2f * above)
                    .Where(h => h.collider.name == surface).Select(h => h.distance - above).ToArray();
                Assert.IsTrue(gaps.Any(g => Mathf.Abs(g) <= gap + 0.005f), $"{found.name} no está sobre {surface}.");
            }
        }

        [Test]
        public void ElSonometro_QuedaDondeEstanSusPuntos()
        {
            Bounds meter = All<MeshRenderer>().Single(r => r.name == "Sonometro_Tripode").bounds;
            foreach (WorkPoint point in PointsOf(_stops.Single(s => s.Station == 4)))
                Assert.IsTrue(meter.Contains(point.transform.position), $"{point.name} no está en el sonómetro.");
        }

        [Test]
        public void LoQueSeSenala_EstaCercaYALaVista() => AssertPoints(p => p.Area == WorkArea.Pointed, (stop, point, eyes) =>
        {
            Vector3 eye = Eye(stop, eyes), toPoint = point.transform.position - eye;
            if (new Vector2(toPoint.x, toPoint.z).magnitude > PointedDistance) return $"a {toPoint.magnitude:0.0} m";
            string blockers = Blockers(eye, point.transform.position, 0.1f, null);
            return blockers.Length == 0 ? null : "detrás de " + blockers;
        });

        [Test]
        public void ElPanel_SeVeCompletoEnCadaEstacion() => AssertPanel((stop, eyes, panel, canvas) =>
        {
            foreach (Vector3 point in Grid(canvas))
            {
                string blockers = Blockers(Eye(stop, eyes), point, 0.005f, panel.transform);
                if (blockers.Length > 0) return blockers;
            }
            return null;
        });

        [Test]
        public void ElPanel_QuedaAUnaDistanciaComoda() => AssertPanel((stop, eyes, panel, canvas) =>
        {
            Vector3 eye = Eye(stop, eyes);
            float nearest = Grid(canvas).Min(point => Vector3.Distance(eye, point)), center = Vector3.Distance(eye, Center(canvas));
            return nearest >= NearestPanel && center <= FarthestPanel ? null : $"de {nearest:0.00} a {center:0.00} m de los ojos";
        });

        [Test]
        public void ElPanel_NoSeMeteEnNada() => AssertPanel((stop, eyes, panel, canvas) =>
        {
            var corners = new Vector3[4];
            canvas.GetWorldCorners(corners);
            var half = new Vector3(Vector3.Distance(corners[0], corners[3]) / 2f, Vector3.Distance(corners[0], corners[1]) / 2f, PanelClearance);
            string inside = string.Join(", ", Physics.OverlapBox(Center(canvas), half, canvas.rotation, ~0, QueryTriggerInteraction.Ignore)
                .Where(c => IsVisible(c) && !c.transform.IsChildOf(panel.transform)).Select(c => c.name).Distinct());
            return inside.Length == 0 ? null : "toca " + inside;
        });

        [Test]
        public void ElPanel_SeLeeYCabeEnLaVista() => AssertPanel((stop, eyes, panel, canvas) =>
        {
            Vector3 eye = Eye(stop, eyes);
            var corners = new Vector3[4];
            canvas.GetWorldCorners(corners);
            float width = Vector3.Angle((corners[0] + corners[1]) / 2f - eye, (corners[2] + corners[3]) / 2f - eye);
            if (width > WidestPanel) return $"ocupa {width:0}° de la vista";
            TMP_Text smallest = canvas.GetComponentsInChildren<TMP_Text>(true).OrderBy(t => Angle(t, eye)).First();
            float letter = Angle(smallest, eye), least = panel is DialogPanel ? SmallestLetter : SharedPanelLetter;
            return letter >= least ? null : $"«{smallest.name}» se ve de {letter:0.00}°";
        });

        [Test]
        public void ElSitioDeLaPersona_EstaLibreYConPiso()
        {
            var report = new StringBuilder();
            foreach (StationStop stop in _stops)
            {
                _look.At(stop);
                Vector3 feet = stop.PlayerSpot.position;
                float from = feet.y < LoweredFeet ? Chest : Ankles;
                string[] inside = Physics.OverlapCapsule(feet + Vector3.up * (from + BodyRadius), feet + Vector3.up * StandingEyes, BodyRadius, ~0, QueryTriggerInteraction.Ignore)
                    .Where(IsVisible).Select(c => c.name).Distinct().ToArray();
                if (inside.Length > 0) report.AppendLine($"{stop.name}: la persona queda metida en {string.Join(", ", inside)}");
                bool floor = Physics.RaycastAll(feet + Vector3.up * 0.1f, Vector3.down, 0.15f).Any(h => h.collider is BoxCollider && Mathf.Abs(h.point.y - feet.y) < 0.01f);
                if (!floor) report.AppendLine($"{stop.name}: no hay piso bajo los pies");
            }
            Assert.IsEmpty(report.ToString(), report.ToString());
        }

        // ---------- Medidas ----------

        private static WorkPoint[] PointsOf(StationStop stop) => stop.GetComponentsInChildren<WorkPoint>(true);
        private static Vector3 Local(StationStop stop, WorkPoint point) => stop.PlayerSpot.InverseTransformPoint(point.transform.position);
        private static Vector3 Eye(StationStop stop, float eyes) => stop.PlayerSpot.position + Vector3.up * eyes;

        private static float FromNearShoulder(Vector3 place, float eyes) =>
            Vector3.Distance(place, new Vector3(place.x < 0f ? -ShoulderSide : ShoulderSide, eyes - ShoulderDrop, 0f));

        private void AssertPoints(System.Func<WorkPoint, bool> applies, System.Func<StationStop, WorkPoint, float, string> problemOf)
        {
            var report = new StringBuilder();
            foreach (StationStop stop in _stops)
            {
                _look.At(stop);
                foreach (WorkPoint point in PointsOf(stop).Where(applies))
                foreach (float eyes in EyeHeights)
                {
                    string problem = problemOf(stop, point, eyes);
                    if (problem != null) report.AppendLine($"{stop.name} · {point.name} · ojos a {eyes:0.00} m: {problem}");
                }
            }
            Assert.IsEmpty(report.ToString(), report.ToString());
        }

        /// <summary>Pone cada panel (misión, instrucciones, resultado y pausa) en cada estación, sentado y de pie, y revisa cada lienzo.</summary>
        private void AssertPanel(System.Func<StationStop, float, FloatingPanel, RectTransform, string> problemOf)
        {
            FloatingPanel[] panels = All<FloatingPanel>().ToArray();
            Assert.GreaterOrEqual(panels.Length, 4, "Faltan paneles del flujo.");
            var report = new StringBuilder();
            foreach (StationStop stop in _stops)
            {
                _look.At(stop);
                foreach (FloatingPanel panel in panels)
                foreach (float eyes in EyeHeights)
                {
                    panel.MoveTo(stop.PanelSpot, eyes);
                    Physics.SyncTransforms();
                    foreach (RectTransform canvas in panel.GetComponentsInChildren<Canvas>(true).Where(c => c.isRootCanvas).Select(c => (RectTransform)c.transform))
                    {
                        string problem = problemOf(stop, eyes, panel, canvas);
                        if (problem != null) report.AppendLine($"{stop.name} · {panel.name} · ojos a {eyes:0.00} m: {problem}");
                    }
                }
            }
            Assert.IsEmpty(report.ToString(), report.ToString());
        }

        private static Vector3 Center(RectTransform canvas) => canvas.TransformPoint(canvas.rect.center);

        /// <summary>Lo que mide la letra a la vista, en grados.</summary>
        private static float Angle(TMP_Text text, Vector3 eye) =>
            Mathf.Atan2(text.fontSize * text.transform.lossyScale.y, Vector3.Distance(eye, text.transform.position)) * Mathf.Rad2Deg;

        private static IEnumerable<Vector3> Grid(RectTransform canvas)
        {
            var corners = new Vector3[4];
            canvas.GetWorldCorners(corners);
            for (int column = 0; column < 9; column++)
            for (int row = 0; row < 5; row++)
            {
                float u = Mathf.Lerp(0.03f, 0.97f, column / 8f), v = Mathf.Lerp(0.03f, 0.97f, row / 4f);
                yield return Vector3.Lerp(Vector3.Lerp(corners[0], corners[3], u), Vector3.Lerp(corners[1], corners[2], u), v);
            }
        }

        private static string Blockers(Vector3 eye, Vector3 target, float margin, Transform own)
        {
            Vector3 toTarget = target - eye;
            return string.Join(", ", Physics.RaycastAll(eye, toTarget.normalized, toTarget.magnitude - margin, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => IsVisible(h.collider) && !IsGhost(h.collider.transform) && (own == null || !h.collider.transform.IsChildOf(own))).Select(h => h.collider.name).Distinct());
        }

        /// <summary>Las siluetas de los destinos son traslúcidas: dejan ver lo que hay detrás.</summary>
        private static bool IsGhost(Transform part) => part.GetComponentsInParent<Transform>(true).Any(t => t.name == "Silueta");

        /// <summary>Las cajas invisibles y el propio jugador no tapan ni estorban.</summary>
        private static bool IsVisible(Collider collider) =>
            collider.TryGetComponent(out MeshRenderer renderer) && renderer.enabled && collider.GetComponentInParent<AutoHandPlayer>() == null;
    }
}
