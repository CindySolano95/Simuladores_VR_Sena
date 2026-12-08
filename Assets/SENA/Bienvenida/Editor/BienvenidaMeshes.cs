using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autohand;
using UnityEditor;
using UnityEngine;

namespace Sena.Bienvenida.Editor
{
    /// <summary>Mallas generadas: arco del portal y mano de la silueta.</summary>
    public static class BienvenidaMeshes
    {
        private const string Folder = BienvenidaSceneBuilder.Generated + "/Mallas";

        /// <summary>Puerta de extremo redondo, apoyada en el origen y mirando hacia −Z.</summary>
        public static Mesh Arch(string name, float width, float height) => Load(name, () =>
        {
            const int segments = 32;
            float radius = width / 2f;
            var points = new List<Vector3> { new Vector3(0f, height / 2f, 0f), new Vector3(radius, 0f, 0f), new Vector3(-radius, 0f, 0f) };
            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.PI * (1f - i / (float)segments);
                points.Add(new Vector3(Mathf.Cos(angle) * radius, height - radius + Mathf.Sin(angle) * radius, 0f));
            }
            var triangles = new List<int>();
            for (int i = 1; i < points.Count; i++)
            {
                triangles.Add(0);
                triangles.Add(i);
                triangles.Add(i == points.Count - 1 ? 1 : i + 1);
            }
            var mesh = new Mesh
            {
                vertices = points.ToArray(),
                uv = points.Select(p => new Vector2(p.x / width + 0.5f, p.y / height)).ToArray(),
                triangles = triangles.ToArray()
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        });

        /// <summary>Copia fija de la mano derecha del jugador, con el origen en la palma, los dedos hacia +Z y la palma hacia abajo.</summary>
        public static Mesh Hand(Hand hand) => Load("Mano", () =>
        {
            SkinnedMeshRenderer source = hand.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "OuterMesh");
            var mesh = new Mesh();
            source.BakeMesh(mesh, true);
            // La mano derecha de Auto Hand es la izquierda reflejada: hay que reflejarla de nuevo, con sus caras.
            Matrix4x4 toPalm = Matrix4x4.Scale(new Vector3(1f, -1f, 1f))
                * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, -90f) * Quaternion.LookRotation(Vector3.left, Vector3.down)) * hand.palmTransform.worldToLocalMatrix * source.transform.localToWorldMatrix;
            mesh.vertices = mesh.vertices.Select(v => toPalm.MultiplyPoint3x4(v)).ToArray();
            mesh.triangles = mesh.triangles.Reverse().ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        });

        private static Mesh Load(string name, Func<Mesh> create)
        {
            string path = $"{Folder}/{name}.asset";
            Mesh mesh = create();
            mesh.name = name;
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                // Se actualiza en su lugar para conservar las referencias.
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                return existing;
            }
            Directory.CreateDirectory(Folder);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
