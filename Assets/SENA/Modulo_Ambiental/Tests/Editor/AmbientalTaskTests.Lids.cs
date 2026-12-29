using System;
using System.Linq;
using NUnit.Framework;
using Sena.Interaction;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Ambiental.Tests
{
    /// <summary>
    /// Las tapas son las de los modelos, separadas de su cuerpo: el frasco se destapa de verdad y la nevera se abre sobre
    /// su bisagra, con un interior donde el frasco cabe acostado y la tapa cierra sin tocarlo.
    /// </summary>
    public sealed partial class AmbientalTaskTests
    {
        private const string Generated = "Assets/SENA/Modulo_Ambiental/Generado/";
        // Los modelos abribles que el diseñador hizo aparte de la escena.
        internal const string Props = "Assets/SENA_Ambiental/Props_Interactivos/";
        // Lo que mide el frasco abrible del diseñador, con su tapa puesta.
        private const float BottleHeight = 0.17f;
        // Lo mínimo que miden las paredes y el fondo de la nevera abrible: lo guardado queda por dentro.
        private const float CoolerShell = 0.015f;

        [Test]
        public void LaTapaDelFrasco_EsLaDelModeloYNoHayOtraEncima()
        {
            SampleBottle bottle = Field<SampleBottle>(Water(), "bottle");
            GameObject cap = Field<GameObject>(bottle, "cap");
            MeshFilter capMesh = cap.GetComponent<MeshFilter>();
            Assert.IsNotNull(capMesh, "La tapa es una malla, no un objeto vacío.");
            StringAssert.StartsWith(Props, AssetDatabase.GetAssetPath(capMesh.sharedMesh), "La tapa es la pieza del modelo abrible, no una figura.");
            MeshFilter body = bottle.GetComponentsInChildren<MeshFilter>(true).SingleOrDefault(f => f.name == "Kit_03_Frasco_Ambar");
            Assert.IsNotNull(body, "El cuerpo es el del modelo abrible.");
            Assert.IsTrue(cap.transform.IsChildOf(body.transform), "La tapa va sobre su frasco.");
            foreach (Material material in cap.GetComponent<Renderer>().sharedMaterials)
                StringAssert.DoesNotStartWith(Generated, AssetDatabase.GetAssetPath(material), "La tapa conserva el material del diseñador.");

            Assert.AreEqual(BottleHeight, BoundsOf(bottle.transform).size.y, 0.006f, "Con la tapa puesta mide lo que el modelo: no hay una tapa de más.");
            Bounds capBounds = BoundsOf(cap.transform);
            Assert.AreEqual(capBounds.min.y, Field<Transform>(bottle, "mouth").position.y, 0.01f, "La boca queda donde empieza la tapa.");
            Vector3 touch = bottle.GetComponentInChildren<CapTouch>(true).transform.position;
            Assert.Less(Vector3.Distance(capBounds.center, touch), 0.02f, "Se destapa tocando la tapa.");
        }

        [Test]
        public void LaNevera_SeAbreSobreSuBisagraYYaEsHueca()
        {
            WaterSampleTask water = Water();
            HingedLid lid = Field<HingedLid>(water, "coolerLid");
            Assert.IsNotNull(lid, "Sin tapa con bisagra la nevera no se abre.");
            Transform cooler = Field<DropZone>(water, "cooler").GetComponentInParent<ToolItem>(true).transform;
            Assert.IsTrue(lid.transform.IsChildOf(cooler), "La tapa viaja con la nevera.");
            Assert.IsFalse(lid.IsOpen, "Empieza cerrada.");
            Assert.AreEqual(Quaternion.identity, lid.transform.localRotation, "Cerrada, la bisagra no tiene giro propio: así la deja al cerrarse.");
            MeshFilter lidMesh = lid.GetComponentInChildren<MeshFilter>(true);
            StringAssert.StartsWith(Props, AssetDatabase.GetAssetPath(lidMesh.sharedMesh), "La tapa es la pieza del modelo abrible.");
            // El modelo abrible ya trae la cara de abajo de la tapa y sus paredes con grosor: no lleva piezas generadas.
            foreach (MeshFilter part in cooler.GetComponentsInChildren<MeshFilter>(true))
                StringAssert.DoesNotStartWith(Generated, AssetDatabase.GetAssetPath(part.sharedMesh), part.name + " es una pieza generada.");
        }

        [Test]
        public void ElFrascoGuardado_CabeAcostadoYLaTapaCierraSinTocarlo()
        {
            WaterSampleTask water = Water();
            DropZone zone = Field<DropZone>(water, "cooler");
            Transform cooler = zone.GetComponentInParent<ToolItem>(true).transform;
            HingedLid lid = Field<HingedLid>(water, "coolerLid");
            Transform bottle = Field<SampleBottle>(water, "bottle").transform;
            Transform slot = Array<Transform>(zone, "slots").Single();

            Bounds stored = LocalBounds(bottle, cooler, slot);
            Bounds shell = LocalBounds(cooler.GetComponentsInChildren<MeshFilter>(true).Single(f => f.name == "Kit_08_Nevera_Icopor").transform, cooler);
            Bounds lidBounds = LocalBounds(lid.transform, cooler);
            var inside = new Bounds();
            inside.SetMinMax(shell.min + new Vector3(CoolerShell, CoolerShell, CoolerShell), new Vector3(shell.max.x - CoolerShell, lidBounds.min.y, shell.max.z - CoolerShell));
            Assert.Less(stored.max.y, LocalBounds(lid.transform, cooler).min.y, "La tapa cerrada chocaría con el frasco.");
            foreach (int axis in new[] { 0, 2 })
            {
                Assert.GreaterOrEqual(stored.min[axis], inside.min[axis], "El frasco se sale del forro.");
                Assert.LessOrEqual(stored.max[axis], inside.max[axis], "El frasco se sale del forro.");
            }
            Assert.GreaterOrEqual(stored.min.y, inside.min.y - 0.001f, "El frasco queda dentro, sobre el fondo.");
        }

        [Test]
        public void LaTapaAbierta_SeVaHaciaAtrasYDejaVerElInterior()
        {
            WaterSampleTask water = Water();
            DropZone zone = Field<DropZone>(water, "cooler");
            Transform cooler = zone.GetComponentInParent<ToolItem>(true).transform;
            HingedLid lid = Field<HingedLid>(water, "coolerLid");
            Vector3 slot = cooler.InverseTransformPoint(Array<Transform>(zone, "slots").Single().position);
            var spot = (Transform)new SerializedObject(water).FindProperty("waterSpots").FindPropertyRelative("player").objectReferenceValue;
            Vector3 player = cooler.InverseTransformPoint(spot.position);
            Vector3 toPlayer = Vector3.ProjectOnPlane(player - slot, Vector3.up).normalized;
            Vector3 closed = LocalBounds(lid.transform, cooler).center;

            lid.SetOpen(true);
            try
            {
                Bounds open = LocalBounds(lid.transform, cooler);
                Assert.Less(Vector3.Dot(open.center - closed, toPlayer), -0.03f, "Al abrirse se va hacia atrás, lejos de la persona.");
                bool overSlot = slot.x > open.min.x && slot.x < open.max.x && slot.z > open.min.z && slot.z < open.max.z && open.max.y > slot.y;
                Assert.IsFalse(overSlot, "Abierta no tapa el espacio del frasco.");
            }
            finally { lid.SetOpen(false); }
        }

        /// <summary>Cada paso de la guía del multiparámetro y la temperatura caben en su renglón: nada se sale de la pantalla.</summary>
        [Test]
        public void LaPantallaDelMultiparametro_MuestraCadaPasoSinSalirse()
        {
            ProbeScreen screen = Field<ProbeScreen>(Water(), "screen");
            var status = Field<TextMeshProUGUI>(screen, "status");
            var value = Field<TextMeshProUGUI>(screen, "value");
            string statusBefore = status.text, valueBefore = value.text;
            try
            {
                foreach (ProbeGuide guide in Enum.GetValues(typeof(ProbeGuide)))
                {
                    screen.Show(guide, 18.4f);
                    foreach (TextMeshProUGUI label in new[] { status, value })
                    {
                        Rect area = label.rectTransform.rect;
                        Vector2 needed = label.GetPreferredValues(label.text, area.width, 0f);
                        Assert.LessOrEqual(needed.y, area.height + 0.5f, $"{guide}: «{label.text}» no cabe en {label.name} ({area.size}).");
                    }
                }
            }
            finally
            {
                screen.Show(ProbeGuide.Waiting, 0f);
                status.text = statusBefore;
                value.text = valueBefore;
            }
        }

        private WaterSampleTask Water() => _tasks.OfType<WaterSampleTask>().Single();

        /// <summary>
        /// La caja de sus mallas vista desde otro objeto. Con <paramref name="at"/>, como si la pieza estuviera puesta ahí.
        /// </summary>
        private static Bounds LocalBounds(Transform part, Transform frame, Transform at = null)
        {
            Vector3[] corners = part.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).SelectMany(f =>
            {
                Bounds local = f.sharedMesh.bounds;
                return new[] { -1f, 1f }.SelectMany(x => new[] { -1f, 1f }.SelectMany(y => new[] { -1f, 1f }.Select(z =>
                    f.transform.TransformPoint(local.center + Vector3.Scale(local.extents, new Vector3(x, y, z))))));
            }).Select(world => at == null ? world : at.TransformPoint(part.InverseTransformPoint(world)))
              .Select(frame.InverseTransformPoint).ToArray();
            Assert.IsNotEmpty(corners, part.name);
            var bounds = new Bounds(corners[0], Vector3.zero);
            foreach (Vector3 corner in corners) bounds.Encapsulate(corner);
            return bounds;
        }
    }
}
