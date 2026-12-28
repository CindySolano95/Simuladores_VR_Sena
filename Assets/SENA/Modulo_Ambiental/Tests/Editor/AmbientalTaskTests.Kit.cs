using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Sena.Modulo.Ambiental.Tests
{
    /// <summary>
    /// La maleta del alistamiento: cada elemento tiene su lugar, queda dentro sin atravesar la espuma ni a otro elemento y
    /// apoyado en algo; la nevera, que no cabe, queda sobre la mesa al lado. El rótulo no tapa el botón de cerrarla y los
    /// textos piden guardar la protección, no ponérsela.
    /// </summary>
    public sealed partial class AmbientalTaskTests
    {
        // Lo que una malla puede hundirse en otra sin que se note, y lo que puede quedar en el aire sin que parezca flotar.
        private const float Sink = 0.003f, Hover = 0.008f;
        // Separación mínima en la mirada entre el rótulo y el botón, para leerlos y señalarlos por separado.
        private const float LabelGap = 2f;

        [Test]
        public void LaMaleta_TieneUnLugarParaCadaElemento()
        {
            DropZone suitcase = Suitcase(out ToolItem[] items);
            Assert.IsNotNull(new SerializedObject(suitcase).FindProperty("slotOwners"), "La maleta no dice qué elemento va en cada espacio.");
            ToolItem[] owners = Array<ToolItem>(suitcase, "slotOwners");
            Assert.AreEqual(Array<Transform>(suitcase, "slots").Length, owners.Length, "Un dueño por espacio.");
            CollectionAssert.AreEquivalent(items, owners.Where(o => o != null), "Cada elemento tiene un lugar y uno solo.");
        }

        [Test]
        public void LoGuardado_QuedaDentroDeLaMaletaSinAtravesarla()
        {
            var report = new StringBuilder();
            PackAll(packed =>
            {
                Transform model = SuitcaseModel();
                Bounds shell = BoundsOf(model);
                Collider[] foam = model.GetComponentsInChildren<Collider>(true);
                foreach (Packed item in packed.Where(p => !IsCooler(p.Item)))
                {
                    Bounds bounds = item.Bounds;
                    if (bounds.min.x < shell.min.x || bounds.max.x > shell.max.x || bounds.min.z < shell.min.z || bounds.max.z > shell.max.z || bounds.min.y < shell.min.y)
                        report.AppendLine($"{item.Item.name} sale de la maleta: {bounds.min:F3}–{bounds.max:F3}; la maleta va de {shell.min:F3} a {shell.max:F3}");
                    float depth = item.Depth(foam, Vector3.zero);
                    if (depth > Sink) report.AppendLine($"{item.Item.name} atraviesa la maleta {depth * 1000f:0} mm");
                }
            });
            Assert.IsEmpty(report.ToString(), report.ToString());
        }

        [Test]
        public void LoGuardado_NoSeMeteEnOtroElemento()
        {
            var report = new StringBuilder();
            PackAll(packed =>
            {
                for (int a = 0; a < packed.Length; a++)
                for (int b = a + 1; b < packed.Length; b++)
                {
                    float depth = packed[a].Depth(packed[b].Shapes, Vector3.zero);
                    if (depth > Sink) report.AppendLine($"{packed[a].Item.name} y {packed[b].Item.name} se cruzan {depth * 1000f:0} mm");
                }
            });
            Assert.IsEmpty(report.ToString(), report.ToString());
        }

        /// <summary>Bajado unos milímetros, cada elemento ya toca la espuma, la tapa, las bolsas, la mesa u otro elemento.</summary>
        [Test]
        public void LoGuardado_QuedaApoyado()
        {
            var report = new StringBuilder();
            PackAll(packed =>
            {
                Collider[] fixedParts = SuitcaseModel().parent.parent.GetComponentsInChildren<Collider>(true).Where(c => !c.isTrigger && c.GetComponent<ToolItem>() == null)
                    .Append(Table().GetComponent<Collider>()).ToArray();
                foreach (Packed item in packed)
                {
                    Collider[] supports = fixedParts.Concat(packed.Where(p => p != item).SelectMany(p => p.Shapes)).ToArray();
                    if (item.Depth(supports, Vector3.down * Hover) <= 0f) report.AppendLine($"{item.Item.name} queda en el aire");
                }
            });
            Assert.IsEmpty(report.ToString(), report.ToString());
        }

        /// <summary>La nevera no cabe en la maleta: va sobre la mesa, pegada a ella, y dejarla ahí también cuenta como guardada.</summary>
        [Test]
        public void LaNevera_QuedaSobreLaMesaJuntoALaMaleta()
        {
            DropZone suitcase = Suitcase(out _);
            PackAll(packed =>
            {
                Packed cooler = packed.Single(p => IsCooler(p.Item));
                Bounds bounds = cooler.Bounds, shell = BoundsOf(SuitcaseModel()), table = Table().GetComponent<Renderer>().bounds;
                Assert.AreEqual(table.max.y, bounds.min.y, 0.01f, "La nevera queda sobre la mesa.");
                Assert.IsTrue(bounds.min.x >= table.min.x && bounds.max.x <= table.max.x && bounds.min.z >= table.min.z && bounds.max.z <= table.max.z, "La nevera queda entera sobre la mesa.");
                float gapX = Mathf.Max(shell.min.x - bounds.max.x, bounds.min.x - shell.max.x), gapZ = Mathf.Max(shell.min.z - bounds.max.z, bounds.min.z - shell.max.z);
                Assert.Greater(Mathf.Max(gapX, gapZ), -0.001f, "La nevera no se mete en la maleta.");
                Assert.Less(Mathf.Max(gapX, gapZ), 0.05f, "La nevera queda al lado de la maleta.");
                Vector3 place = cooler.Slot.position;
                Assert.IsTrue(suitcase.GetComponents<Collider>().Any(c => c.isTrigger && (c.ClosestPoint(place) - place).sqrMagnitude < 1e-6f),
                    "Dejar la nevera en su sitio, al lado de la maleta, también la guarda.");
            });
        }

        [Test]
        public void ElRotuloDeLaMaleta_NoTapaElBotonDeCerrar()
        {
            FieldKitTask kit = _tasks.OfType<FieldKitTask>().Single();
            _look.At(kit);
            RectTransform[] canvases = Content(kit).SelectMany(c => c.GetComponentsInChildren<Canvas>(true)).Where(c => c.isRootCanvas).Select(c => (RectTransform)c.transform).ToArray();
            RectTransform sign = canvases.Single(c => c.name.StartsWith("Etiqueta Equipo de campo"));
            RectTransform button = (RectTransform)Field<SafeButton>(kit, "closeButton").GetComponentInParent<Canvas>(true).rootCanvas.transform;
            foreach (float eyes in EyeHeights)
            {
                Rect label = ViewFrom(kit.PlayerSpot, eyes, sign), press = ViewFrom(kit.PlayerSpot, eyes, button);
                var around = Rect.MinMaxRect(label.xMin - LabelGap, label.yMin - LabelGap, label.xMax + LabelGap, label.yMax + LabelGap);
                Assert.IsFalse(around.Overlaps(press), $"Ojos a {eyes:0.00} m: el rótulo ({label}) queda sobre el botón ({press}).");
            }
        }

        [Test]
        public void ElAlistamiento_PideGuardarLaProteccionSinPonersela()
        {
            FieldKitTask kit = _tasks.OfType<FieldKitTask>().Single();
            var serialized = new SerializedObject(kit);
            string[] texts = new[] { kit.Definition.instruction }.Concat(kit.Definition.steps).Concat(kit.Definition.events.Select(e => e.hint ?? string.Empty))
                .Concat(new[] { "sequenceWarning", "reviewWarning" }.Select(n => serialized.FindProperty(n).stringValue)).ToArray();
            foreach (string wear in new[] { "protegernos", "protégete", "ponte ", "ponerte", "ponerse", "póntel", "colócate", "vístete" })
            foreach (string text in texts)
                StringAssert.DoesNotContain(wear, text.ToLowerInvariant(), "En el alistamiento la protección se guarda; ponérsela es en el río.");
            StringAssert.Contains("no te la pones aquí", kit.Definition.instruction, "La instrucción aclara que la protección va guardada.");
        }

        // ---------- Ayudas de la maleta ----------

        /// <summary>Un elemento puesto en su espacio de la maleta, con una copia convexa de cada malla para medir choques.</summary>
        private sealed class Packed
        {
            public ToolItem Item;
            public Transform Slot;
            public Collider[] Shapes;
            public Bounds Bounds;

            /// <summary>Cuánto se hunde, corrido en offset, en el más profundo de esos colisionadores.</summary>
            public float Depth(IEnumerable<Collider> others, Vector3 offset)
            {
                float deepest = 0f;
                foreach (Collider shape in Shapes)
                foreach (Collider other in others)
                {
                    if (other == shape || !Physics.ComputePenetration(shape, shape.transform.position + offset, shape.transform.rotation,
                            other, other.transform.position, other.transform.rotation, out _, out float distance)) continue;
                    deepest = Mathf.Max(deepest, distance);
                }
                return deepest;
            }
        }

        private DropZone Suitcase(out ToolItem[] items)
        {
            FieldKitTask kit = _tasks.OfType<FieldKitTask>().Single();
            items = Entries(kit).Select(e => e.FindPropertyRelative("item").objectReferenceValue).Cast<ToolItem>().ToArray();
            return Field<DropZone>(kit, "suitcase");
        }

        /// <summary>Pone cada elemento como queda al guardarlo y, al terminar, lo deja como estaba.</summary>
        private void PackAll(Action<Packed[]> check)
        {
            FieldKitTask kit = _tasks.OfType<FieldKitTask>().Single();
            _look.At(kit);
            DropZone suitcase = Suitcase(out ToolItem[] items);
            Assert.IsNotNull(new SerializedObject(suitcase).FindProperty("slotOwners"), "La maleta no dice qué elemento va en cada espacio.");
            Transform[] slots = Array<Transform>(suitcase, "slots");
            ToolItem[] owners = Array<ToolItem>(suitcase, "slotOwners");
            var shapes = new List<GameObject>();
            try
            {
                Packed[] packed = items.Select(item =>
                {
                    int index = System.Array.IndexOf(owners, item);
                    Assert.GreaterOrEqual(index, 0, $"{item.name} no tiene lugar en la maleta.");
                    Transform slot = slots[index];
                    Matrix4x4 there = Matrix4x4.TRS(slot.position, slot.rotation, item.transform.lossyScale) * item.transform.worldToLocalMatrix;
                    var copies = new List<Collider>();
                    var corners = new List<Vector3>();
                    foreach (MeshFilter filter in item.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null && f.GetComponent<Renderer>() != null
                                 && f.GetComponentInParent<Canvas>(true) == null))
                    {
                        Matrix4x4 pose = there * filter.transform.localToWorldMatrix;
                        var copy = new GameObject("Prueba " + filter.name);
                        shapes.Add(copy);
                        copy.transform.SetPositionAndRotation(pose.GetPosition(), pose.rotation);
                        copy.transform.localScale = pose.lossyScale;
                        MeshCollider collider = copy.AddComponent<MeshCollider>();
                        collider.sharedMesh = filter.sharedMesh;
                        collider.convex = true;
                        copies.Add(collider);
                        Bounds local = filter.sharedMesh.bounds;
                        foreach (float x in new[] { -1f, 1f })
                        foreach (float y in new[] { -1f, 1f })
                        foreach (float z in new[] { -1f, 1f })
                            corners.Add(pose.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents, new Vector3(x, y, z))));
                    }
                    var bounds = new Bounds(corners[0], Vector3.zero);
                    foreach (Vector3 corner in corners) bounds.Encapsulate(corner);
                    return new Packed { Item = item, Slot = slot, Shapes = copies.ToArray(), Bounds = bounds };
                }).ToArray();
                Physics.SyncTransforms();
                check(packed);
            }
            finally
            {
                foreach (GameObject shape in shapes) Object.DestroyImmediate(shape);
            }
        }

        private Transform SuitcaseModel()
        {
            FieldKitTask kit = _tasks.OfType<FieldKitTask>().Single();
            return Content(kit).Select(c => c.transform.Find("Maleta/Modelo/Maleta_Kit")).Single(t => t != null);
        }

        private Transform Table() => Designer("Lab_Mesa_Trabajo_Tablero");

        private static bool IsCooler(ToolItem item) => item.DisplayName == "Nevera de icopor";
    }
}
