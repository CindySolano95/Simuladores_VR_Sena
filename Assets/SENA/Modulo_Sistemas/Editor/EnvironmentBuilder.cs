using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sena.Modulo.Sistemas.Editor
{
    /// <summary>
    /// Recorta una zona de las escenas originales y la guarda como prefab liviano para el visor.
    /// Trabaja sobre una copia temporal: las escenas originales no se modifican.
    /// </summary>
    public static class EnvironmentBuilder
    {
        private const string Sources = "Assets/SENA/Modulo_Sistemas/PROYECTO/escenas/";
        private const string Output = "Assets/SENA/Modulo_Sistemas/Ambientes";
        private const string TempScene = "Assets/SENA/Modulo_Sistemas/Ambientes/_Temporal.unity";
        public const string WorkshopPath = Output + "/Ambiente_Taller.prefab";
        public const string OfficePath = Output + "/Ambiente_Oficina.prefab";

        /// <summary>Color de reemplazo por palabra clave, para materiales que perdieron sus texturas.</summary>
        private static readonly (string key, string color, float smoothness)[] Palette =
        {
            ("CeilingLight", "#FFFFFF", 0f), ("InteriorLight", "#FFFFFF", 0f), ("Ceiling", "#E4E6E6", 0f), ("Carpet", "#5F6E7C", 0f), ("Linoleum", "#C9CCCB", .3f),
            ("Wall", "#E9E6DE", 0f), ("Coving", "#8A6A4C", .1f), ("Cubicle", "#8D9BA6", 0f), ("OfficeChair", "#30363D", .1f),
            ("Computer", "#3A3F45", .3f), ("Door", "#9A7450", .2f), ("Plant_0", "#4E8A45", 0f), ("Planter", "#D9D5CB", .1f),
            ("Glass", "#BFD9E2", .6f), ("Blinds", "#DADDDD", 0f), ("Cabinet", "#B9BFC3", .2f), ("Counter", "#4B4F54", .4f), ("Table", "#B08D68", .2f),
            ("Bookshelf", "#A07C57", .1f), ("Sofa", "#39607A", 0f), ("LoungeChair", "#39607A", 0f), ("Paper", "#F2F1EC", 0f), ("Box", "#B89467", 0f),
            ("Noticeboard", "#B78B5C", 0f), ("Trash", "#4A5057", .1f), ("Printer", "#D7DADB", .2f), ("Elevator", "#A9AEB2", .5f),
            ("Water", "#BFD9E2", .5f), ("Exit", "#2E8B4E", 0f), ("TV", "#15181B", .5f), ("Vending", "#2F5E8C", .3f), ("Fire", "#B93A32", .2f)
        };

        [MenuItem("SENA/Sistemas/1. Reconstruir ambientes")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Output + "/Materiales");
            AssetDatabase.Refresh();
            var workshop = new Bounds();
            workshop.SetMinMax(new Vector3(5.7f, -3.6f, 30.8f), new Vector3(12.4f, 0.2f, 40.3f));
            Build("QA_Office_demoScene_Level_00", workshop, new Vector3(9f, -3.3f, 35f), WorkshopPath, "ChairOffice", "Firehose");
            var office = new Bounds();
            office.SetMinMax(new Vector3(-16f, -0.5f, -19f), new Vector3(0f, 4.5f, -3.5f));
            // La oficina se gira para que la recepción quede al frente de la persona.
            Build("Office_SampleScene", office, new Vector3(-11.5f, 0.1f, -10.6f), OfficePath);
            RotateOffice();
        }

        /// <summary>Orienta la oficina y cierra los bordes del recorte con paredes lisas.</summary>
        private static void RotateOffice()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(OfficePath);
            var pivot = new GameObject("Oficina").transform;
            pivot.SetParent(root.transform, false);
            foreach (Transform child in root.transform.Cast<Transform>().Where(t => t != pivot).ToList()) child.SetParent(pivot, true);
            // Despeja el puesto: nada suelto a menos de dos metros de la persona.
            foreach (MeshRenderer near in pivot.GetComponentsInChildren<MeshRenderer>().Where(IsInsideStation).ToList()) Object.DestroyImmediate(near.gameObject);
            Material wall = GetMaterial("Wall", "#E9E6DE", 0f, false);
            AddWall(pivot, wall, new Vector3(3.5f, 1.6f, 7f), new Vector3(16f, 3.6f, 0.1f));
            AddWall(pivot, wall, new Vector3(3.5f, 1.6f, -8.3f), new Vector3(16f, 3.6f, 0.1f));
            AddWall(pivot, wall, new Vector3(-4.4f, 1.6f, -0.6f), new Vector3(0.1f, 3.6f, 15.4f));
            AddWall(pivot, wall, new Vector3(11.5f, 1.6f, -0.6f), new Vector3(0.1f, 3.6f, 15.4f));
            pivot.localEulerAngles = new Vector3(0f, -90f, 0f);
            PrefabUtility.SaveAsPrefabAsset(root, OfficePath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static bool IsInsideStation(Renderer renderer)
        {
            Vector3 center = renderer.bounds.center;
            return center.y > 0.3f && center.y < 2f && new Vector2(center.x, center.z).magnitude < 2f && !IsShell(renderer.bounds);
        }

        private static void AddWall(Transform parent, Material material, Vector3 position, Vector3 scale)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Pared de cierre";
            Object.DestroyImmediate(wall.GetComponent<Collider>());
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = position;
            wall.transform.localScale = scale;
            wall.GetComponent<MeshRenderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(wall, StaticEditorFlags.BatchingStatic);
        }

        public static string Build(string sceneName, Bounds area, Vector3 origin, string prefabPath, params string[] exclude)
        {
            AssetDatabase.DeleteAsset(TempScene);
            AssetDatabase.CopyAsset(Sources + sceneName + ".unity", TempScene);
            Scene scene = EditorSceneManager.OpenScene(TempScene, OpenSceneMode.Additive);
            var root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            root.transform.position = origin;
            int triangles = 0;

            foreach (MeshRenderer source in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>()).ToList())
            {
                if (!source.enabled || !source.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                if (!area.Contains(source.bounds.center) && !(IsShell(source.bounds) && area.Intersects(source.bounds))) continue;
                if (exclude.Any(word => source.name.Contains(word) || (source.transform.parent != null && source.transform.parent.name.Contains(word)))) continue;
                if (IsLowerLod(source)) continue;

                var copy = new GameObject(source.name);
                copy.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                copy.transform.localScale = source.transform.lossyScale;
                copy.transform.SetParent(root.transform, true);
                copy.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                MeshRenderer renderer = copy.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = source.sharedMaterials.Select(Replace).ToArray();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                GameObjectUtility.SetStaticEditorFlags(copy, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                for (int i = 0; i < filter.sharedMesh.subMeshCount; i++) triangles += (int)filter.sharedMesh.GetIndexCount(i) / 3;
            }

            var floor = new GameObject("Piso_Colision");
            floor.transform.SetParent(root.transform, false);
            BoxCollider box = floor.AddComponent<BoxCollider>();
            box.size = new Vector3(30f, 0.2f, 30f);
            box.center = new Vector3(0f, -0.1f, 0f);

            int count = root.transform.childCount;
            root.transform.position = Vector3.zero;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.DeleteAsset(TempScene);
            string summary = $"{Path.GetFileName(prefabPath)}: {count} objetos, {triangles} triángulos";
            Debug.Log(summary);
            return summary;
        }

        private static bool IsShell(Bounds bounds) => bounds.size.magnitude > 2.9f;

        /// <summary>En los modelos con niveles de detalle se conserva solo el más liviano que se ve de cerca.</summary>
        private static bool IsLowerLod(Renderer renderer)
        {
            LODGroup group = renderer.GetComponentInParent<LODGroup>();
            if (group == null) return false;
            LOD[] lods = group.GetLODs();
            int keep = Mathf.Min(1, lods.Length - 1);
            return lods.Any(l => l.renderers.Contains(renderer)) && !lods[keep].renderers.Contains(renderer);
        }

        private static Material Replace(Material source)
        {
            if (source == null) return GetMaterial("Neutro", "#C9CCCB", 0f, false);
            if (!source.shader.name.StartsWith("Shader Graphs")) return source;
            (string key, string color, float smoothness) match = Palette.FirstOrDefault(p => source.name.Contains(p.key));
            return match.key == null
                ? GetMaterial("Neutro", "#A7AEB3", 0f, false)
                : GetMaterial(match.key.TrimEnd('_', '0'), match.color, match.smoothness, match.key.EndsWith("Light"));
        }

        private static Material GetMaterial(string name, string html, float smoothness, bool unlit)
        {
            string path = $"{Output}/Materiales/Oficina_{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            ColorUtility.TryParseHtmlString(html, out Color color);
            material = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            if (!unlit) material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
