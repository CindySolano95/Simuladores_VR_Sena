using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Sena.EditorTools
{
    /// <summary>
    /// Mallas nuevas hechas a partir de los modelos: partir uno en dos piezas por su altura (una tapa que se quita) y el forro
    /// de una caja abierta. Nunca modifica el modelo del diseñador: las piezas se guardan aparte.
    /// </summary>
    public static class MeshKit
    {
        /// <summary>
        /// Parte la malla por una fracción de su altura (0 abajo, 1 arriba), medida con la orientación con la que se ve.
        /// Arriba quedan los triángulos con todos sus vértices sobre el corte; el resto, abajo. Conserva texturas y submallas.
        /// </summary>
        public static (Mesh below, Mesh above) ByHeight(Mesh source, Quaternion orientation, float cutFraction)
        {
            Vector3[] vertices = source.vertices;
            var heights = new float[vertices.Length];
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < vertices.Length; i++)
            {
                heights[i] = (orientation * vertices[i]).y;
                min = Mathf.Min(min, heights[i]);
                max = Mathf.Max(max, heights[i]);
            }
            float cut = Mathf.Lerp(min, max, cutFraction);

            var below = new List<int>[source.subMeshCount];
            var above = new List<int>[source.subMeshCount];
            for (int s = 0; s < source.subMeshCount; s++)
            {
                below[s] = new List<int>();
                above[s] = new List<int>();
                int[] triangles = source.GetTriangles(s);
                for (int t = 0; t < triangles.Length; t += 3)
                {
                    float lowest = Mathf.Min(heights[triangles[t]], Mathf.Min(heights[triangles[t + 1]], heights[triangles[t + 2]]));
                    (lowest >= cut ? above[s] : below[s]).AddRange(new[] { triangles[t], triangles[t + 1], triangles[t + 2] });
                }
            }
            return (Piece(source, below, source.name + " abajo"), Piece(source, above, source.name + " arriba"));
        }

        /// <summary>
        /// Forro de una caja sin tapa: fondo y cuatro paredes que miran hacia adentro, para ver el interior desde arriba.
        /// Su origen es el centro del fondo. Con <paramref name="rim"/>, un borde a la altura de la boca lo une a las paredes
        /// de afuera, que quedan ese tanto más lejos: así la caja se ve con su grosor.
        /// </summary>
        public static Mesh OpenBoxLiner(Vector3 size, float rim = 0f)
        {
            Vector3 half = size / 2f;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            void Face(Vector3 center, Vector3 inward, Vector3 a, Vector3 b)
            {
                int start = vertices.Count;
                Vector3[] corners = { center - a - b, center - a + b, center + a + b, center + a - b };
                foreach (Vector3 corner in corners) { vertices.Add(corner); normals.Add(inward); }
                uv.AddRange(new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
                // De frente se ve el lado hacia el que gira la regla de la mano izquierda: si quedó al revés, se invierte.
                bool facesIn = Vector3.Dot(Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]), inward) > 0f;
                triangles.AddRange(facesIn
                    ? new[] { start, start + 1, start + 2, start, start + 2, start + 3 }
                    : new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
            }
            Face(Vector3.zero, Vector3.up, Vector3.right * half.x, Vector3.forward * half.z);
            Face(new Vector3(half.x, half.y, 0f), Vector3.left, Vector3.up * half.y, Vector3.forward * half.z);
            Face(new Vector3(-half.x, half.y, 0f), Vector3.right, Vector3.up * half.y, Vector3.forward * half.z);
            Face(new Vector3(0f, half.y, half.z), Vector3.back, Vector3.up * half.y, Vector3.right * half.x);
            Face(new Vector3(0f, half.y, -half.z), Vector3.forward, Vector3.up * half.y, Vector3.right * half.x);
            if (rim > 0f)
            {
                // Las tiras de los lados largos cubren también las esquinas.
                foreach (float side in new[] { 1f, -1f })
                {
                    Face(new Vector3(side * (half.x + rim / 2f), size.y, 0f), Vector3.up, Vector3.right * rim / 2f, Vector3.forward * (half.z + rim));
                    Face(new Vector3(0f, size.y, side * (half.z + rim / 2f)), Vector3.up, Vector3.right * half.x, Vector3.forward * rim / 2f);
                }
            }
            var mesh = new Mesh { name = "Forro" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Guarda la malla en esa ruta. Si ya existe, reemplaza su contenido y conserva su identificador.</summary>
        public static Mesh Save(Mesh mesh, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            string name = existing.name;
            EditorUtility.CopySerialized(mesh, existing);
            existing.name = name;
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        private static Mesh Piece(Mesh source, List<int>[] triangles, string name)
        {
            var map = new Dictionary<int, int>();
            var used = new List<int>();
            foreach (List<int> list in triangles)
                foreach (int index in list)
                    if (!map.ContainsKey(index)) { map[index] = used.Count; used.Add(index); }

            var mesh = new Mesh { name = name, indexFormat = used.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(Pick(source.vertices, used));
            if (source.normals.Length > 0) mesh.SetNormals(Pick(source.normals, used));
            if (source.tangents.Length > 0) mesh.SetTangents(Pick(source.tangents, used));
            if (source.colors.Length > 0) mesh.SetColors(Pick(source.colors, used));
            for (int channel = 0; channel < 8; channel++)
            {
                var uvs = new List<Vector2>();
                source.GetUVs(channel, uvs);
                if (uvs.Count > 0) mesh.SetUVs(channel, Pick(uvs.ToArray(), used));
            }
            mesh.subMeshCount = triangles.Length;
            for (int s = 0; s < triangles.Length; s++)
                mesh.SetTriangles(triangles[s].ConvertAll(i => map[i]), s);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static List<T> Pick<T>(T[] values, List<int> used) => used.ConvertAll(i => values[i]);
    }
}
