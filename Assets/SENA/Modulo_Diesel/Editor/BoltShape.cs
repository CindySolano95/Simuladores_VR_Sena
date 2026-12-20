using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>
    /// Cuerpo del perno que el motor entregado no trae: rosca, arandela y cabeza hexagonal. La base de la arandela
    /// está en el origen y la rosca baja desde ahí. Es una sola malla para que los ocho pernos cuesten poco en el visor.
    /// </summary>
    internal static class BoltShape
    {
        public const float HeadHeight = 0.0125f;

        private const string MeshPath = "Assets/SENA/Modulo_Diesel/Arte/Perno_cuerpo.asset";
        private const float HexRadius = 0.0135f, Bevel = 0.0012f, FlangeRadius = 0.0155f, FlangeHeight = 0.0025f;
        private const float ThreadRadius = 0.0055f, ThreadDepth = 0.0012f, ThreadPitch = 0.003f;
        private const int ThreadTurns = 8, RoundSides = 12, HexSides = 6;

        /// <summary>Crea la malla o la rehace en el mismo archivo, para conservar sus referencias.</summary>
        public static Mesh Build()
        {
            List<Vector3> vertices = Lathe(RoundSides, Shank().ToArray());
            vertices.AddRange(Lathe(HexSides, new Vector2(HexRadius, FlangeHeight), new Vector2(HexRadius, HeadHeight - Bevel),
                new Vector2(HexRadius - Bevel, HeadHeight), new Vector2(0f, HeadHeight)));

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(Enumerable.Range(0, vertices.Count).ToArray(), 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, MeshPath);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>Perfil de la rosca y la arandela, de abajo hacia arriba: radio y altura.</summary>
        private static IEnumerable<Vector2> Shank()
        {
            yield return new Vector2(0f, -ThreadPitch * ThreadTurns);
            for (int i = ThreadTurns; i > 0; i--)
            {
                yield return new Vector2(ThreadRadius - ThreadDepth, -ThreadPitch * i);
                yield return new Vector2(ThreadRadius, -ThreadPitch * (i - 0.5f));
            }
            yield return new Vector2(ThreadRadius - ThreadDepth, 0f);
            yield return new Vector2(FlangeRadius, 0f);
            yield return new Vector2(FlangeRadius, FlangeHeight);
            yield return new Vector2(0f, FlangeHeight);
        }

        /// <summary>Triángulos que resultan de girar un perfil alrededor del eje Y. Cada cara lleva sus vértices para que se vean las aristas.</summary>
        private static List<Vector3> Lathe(int sides, params Vector2[] profile)
        {
            Vector3 At(Vector2 point, int side)
            {
                float angle = 2f * Mathf.PI * side / sides;
                return new Vector3(point.x * Mathf.Cos(angle), point.y, point.x * Mathf.Sin(angle));
            }

            var vertices = new List<Vector3>();
            for (int side = 0; side < sides; side++)
            for (int i = 1; i < profile.Length; i++)
            {
                Vector2 low = profile[i - 1], high = profile[i];
                // En la punta del eje, la cara es un solo triángulo.
                if (high.x > 0f) vertices.AddRange(new[] { At(low, side), At(high, side), At(high, side + 1) });
                if (low.x > 0f) vertices.AddRange(new[] { At(low, side), At(high, side + 1), At(low, side + 1) });
            }
            return vertices;
        }
    }
}
