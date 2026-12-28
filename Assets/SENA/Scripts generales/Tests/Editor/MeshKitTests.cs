using System.Linq;
using NUnit.Framework;
using Sena.EditorTools;
using UnityEngine;

namespace Sena.Tests.Editor
{
    /// <summary>
    /// Partir un modelo del diseñador en dos piezas por su altura (la tapa del frasco, la tapa de la nevera) y el forro de
    /// una caja abierta. Las piezas son mallas nuevas: el modelo original no se toca.
    /// </summary>
    public sealed class MeshKitTests
    {
        /// <summary>Dos cuadrados horizontales, uno a altura 0 y otro a altura 1, con uv.</summary>
        private static Mesh TwoFloors()
        {
            var mesh = new Mesh
            {
                vertices = new[]
                {
                    new Vector3(0, 0, 0), new Vector3(0, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, 0),
                    new Vector3(0, 1, 0), new Vector3(0, 1, 1), new Vector3(1, 1, 1), new Vector3(1, 1, 0),
                },
                uv = Enumerable.Range(0, 8).Select(i => new Vector2(i / 8f, 0f)).ToArray(),
                triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 },
            };
            mesh.RecalculateNormals();
            return mesh;
        }

        [Test]
        public void PorAltura_ArribaQuedanLosTriangulosSobreElCorte()
        {
            (Mesh below, Mesh above) = MeshKit.ByHeight(TwoFloors(), Quaternion.identity, 0.5f);
            Assert.AreEqual(6, below.triangles.Length);
            Assert.AreEqual(6, above.triangles.Length);
            Assert.AreEqual(4, below.vertexCount, "Cada pieza lleva solo los vértices que usa.");
            Assert.AreEqual(4, above.vertexCount);
            Assert.IsTrue(above.vertices.All(v => Mathf.Approximately(v.y, 1f)));
            Assert.IsTrue(below.vertices.All(v => Mathf.Approximately(v.y, 0f)));
            CollectionAssert.AreEquivalent(new[] { 4 / 8f, 5 / 8f, 6 / 8f, 7 / 8f }, above.uv.Select(u => u.x), "Conserva la textura de cada vértice.");
        }

        [Test]
        public void PorAltura_MideLaAlturaConLaOrientacionDelModelo()
        {
            // Acostado: lo que era «arriba» ahora apunta a +Z, como los modelos que vienen girados 90° desde el programa 3D.
            Quaternion lying = Quaternion.Euler(-90f, 0f, 0f);
            Mesh lyingMesh = TwoFloors();
            lyingMesh.vertices = lyingMesh.vertices.Select(v => Quaternion.Inverse(lying) * v).ToArray();
            (Mesh below, Mesh above) = MeshKit.ByHeight(lyingMesh, lying, 0.5f);
            Assert.IsTrue(above.vertices.All(v => Mathf.Approximately((lying * v).y, 1f)));
            Assert.AreEqual(6, below.triangles.Length);
        }

        [Test]
        public void ForroDeCaja_MiraHaciaAdentroYQuedaAbiertoArriba()
        {
            var size = new Vector3(0.3f, 0.2f, 0.2f);
            Mesh liner = MeshKit.OpenBoxLiner(size);
            Assert.AreEqual(5 * 2 * 3, liner.triangles.Length, "Fondo y cuatro paredes, sin techo.");
            Vector3[] v = liner.vertices, n = liner.normals;
            for (int i = 0; i < v.Length; i++)
                Assert.Less(Vector3.Dot(n[i], v[i] - new Vector3(0f, size.y / 2f, 0f)), 0f, "Las caras miran al interior.");
            Assert.AreEqual(size.y, liner.bounds.size.y, 1e-5f);
            Assert.AreEqual(0f, liner.bounds.min.y, 1e-5f, "Su fondo está en su origen.");
        }

        [Test]
        public void ForroDeCaja_ConBorde_CierraArribaHastaLaPared()
        {
            var size = new Vector3(0.3f, 0.2f, 0.2f);
            const float rim = 0.012f;
            Mesh liner = MeshKit.OpenBoxLiner(size, rim);
            Assert.AreEqual(9 * 2 * 3, liner.triangles.Length, "Fondo, cuatro paredes y las cuatro tiras del borde.");
            Assert.AreEqual(size.x + 2f * rim, liner.bounds.size.x, 1e-5f, "El borde llega hasta la pared por fuera.");
            Assert.AreEqual(size.z + 2f * rim, liner.bounds.size.z, 1e-5f);
            int[] t = liner.triangles;
            Vector3[] v = liner.vertices;
            int upward = 0;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                if (Mathf.Abs(a.y - size.y) > 1e-5f || Mathf.Abs(b.y - size.y) > 1e-5f || Mathf.Abs(c.y - size.y) > 1e-5f) continue;
                Assert.Greater(Vector3.Cross(b - a, c - a).y, 0f, "El borde se ve desde arriba.");
                upward++;
            }
            Assert.AreEqual(8, upward, "Cuatro tiras de dos triángulos a la altura de la boca.");
        }
    }
}
