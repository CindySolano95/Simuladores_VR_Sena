using System.IO;
using System.Linq;
using Sena.Interaction;
using UnityEditor;
using UnityEngine;
using static Sena.EditorTools.SceneKit;

namespace Sena.Modulo.Sistemas.Editor
{
    /// <summary>Modelos y herramientas del módulo de sistemas.</summary>
    public static class ModelKit
    {
        public const string Models = "Assets/SENA/Modulo_Sistemas/PROYECTO/cosas/";

        /// <summary>Instancia un modelo centrado en su nodo. Con size mayor que cero ajusta su lado más largo.</summary>
        public static Transform Model(Transform parent, string file, Vector3 position, float size = 0f, Vector3 modelEuler = default, bool onBase = true, Vector3 euler = default, string skipMesh = null)
        {
            Transform node = Node(null, Path.GetFileNameWithoutExtension(file), Vector3.zero);
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(Models + file) ?? throw new FileNotFoundException(file);
            GameObject model = Object.Instantiate(asset, node);
            model.name = "Modelo";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(modelEuler) * asset.transform.localRotation;
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            foreach (MeshFilter extra in model.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name == skipMesh).ToList())
            {
                Object.DestroyImmediate(extra.GetComponent<Renderer>());
                Object.DestroyImmediate(extra);
            }
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true)) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Bounds bounds = BoundsOf(node);
            if (size > 0f)
            {
                model.transform.localScale *= size / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                bounds = BoundsOf(node);
            }
            model.transform.localPosition -= onBase ? new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) : bounds.center;
            node.SetParent(parent, false);
            node.localPosition = position;
            node.localEulerAngles = euler;
            return node;
        }

        /// <summary>Crea una herramienta a partir de un modelo, apoyada sobre la altura indicada.</summary>
        public static ToolItem Tool(Transform parent, string file, string display, Vector3 rest, float size, Vector3 modelEuler = default, Vector3? tip = null, float yaw = 0f, string skipMesh = null)
        {
            Transform node = Model(parent, file, Vector3.zero, size, modelEuler, false, default, skipMesh);
            float half = BoundsOf(node).extents.y;
            node.name = display;
            ToolItem item = Item(node, display, tip);
            node.localPosition = rest + Vector3.up * (half + 0.002f);
            node.localEulerAngles = new Vector3(0f, yaw, 0f);
            return item;
        }
    }
}
