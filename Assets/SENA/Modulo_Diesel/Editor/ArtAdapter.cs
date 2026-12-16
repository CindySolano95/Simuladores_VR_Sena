using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sena.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>Coloca un modelo entregado dentro de un prefab del contrato: gira, escala y apoya en el centro de su base.</summary>
    internal static class ArtAdapter
    {
        private const string ModuleFolder = "Assets/SENA/Modulo_Diesel/";

        public static void Place(Transform root, ArtPiece piece)
        {
            string path = ModuleFolder + piece.File;
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? throw new FileNotFoundException($"No existe el modelo {path}.", path);
            Transform pivot = SceneKit.Node(root, Path.GetFileNameWithoutExtension(piece.File), Vector3.zero);
            Transform turn = SceneKit.Node(pivot, "Giro", Vector3.zero);
            turn.localRotation = Quaternion.Inverse(Quaternion.LookRotation(piece.Front, piece.Top));
            Transform model = Object.Instantiate(asset, turn).transform;
            model.name = "Malla";
            KeepOnly(model, piece.Parts);
            Dress(model, piece.Tint);

            float scale = piece.Size / Longest(SceneKit.BoundsOf(pivot).size);
            pivot.localScale = new Vector3(piece.Mirror ? -scale : scale, scale * piece.Flatten, scale);
            Bounds bounds = SceneKit.BoundsOf(pivot);
            pivot.localPosition = piece.Position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        }

        private static float Longest(Vector3 size) => Mathf.Max(size.x, size.y, size.z);

        private static void KeepOnly(Transform model, string[] parts)
        {
            if (parts.Length == 0) return;
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                if (parts.Contains(renderer.name)) continue;
                Object.DestroyImmediate(renderer.GetComponent<MeshFilter>());
                Object.DestroyImmediate(renderer);
            }
            if (model.GetComponentInChildren<Renderer>(true) == null)
                throw new FileNotFoundException($"{model.name} no tiene las mallas {string.Join(", ", parts)}.");
        }

        /// <summary>Los modelos del garaje llevan sus materiales en el prefab, no en el archivo: se toman de ahí.</summary>
        private static void Dress(Transform model, string tint)
        {
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (tint != null)
                    renderer.sharedMaterials = Enumerable.Repeat(SceneKit.Color("Tinte " + tint.Substring(1), tint), filter.sharedMesh.subMeshCount).ToArray();
                else if (WorkshopMaterials().TryGetValue(filter.sharedMesh, out Material[] materials)) renderer.sharedMaterials = materials;
            }
        }

        private static Dictionary<Mesh, Material[]> WorkshopMaterials()
        {
            var garage = AssetDatabase.LoadAssetAtPath<GameObject>(ModuleFolder + "Garaje.prefab");
            return garage.GetComponentsInChildren<MeshFilter>(true)
                .Where(f => f.sharedMesh != null && f.GetComponent<MeshRenderer>() != null)
                .GroupBy(f => f.sharedMesh)
                .ToDictionary(g => g.Key, g => g.First().GetComponent<MeshRenderer>().sharedMaterials);
        }
    }
}
