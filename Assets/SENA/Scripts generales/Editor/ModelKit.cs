using System.IO;
using System.Linq;
using Sena.Interaction;
using UnityEditor;
using UnityEngine;
using static Sena.EditorTools.SceneKit;

namespace Sena.EditorTools
{
    /// <summary>Cómo se ubica el modelo dentro de su nodo.</summary>
    public enum ModelPivot
    {
        /// <summary>El centro de la base del modelo queda en el nodo (objetos que reposan).</summary>
        BaseCenter,
        /// <summary>El centro de los límites del modelo queda en el nodo.</summary>
        BoundsCenter,
        /// <summary>Se respeta el pivote con el que se modeló (contrato de arte de M04).</summary>
        AsAuthored
    }

    /// <summary>
    /// Modelos visuales para cualquier módulo: instancia el arte como hijo «Modelo» de un nodo lógico,
    /// quita sus colliders y sombras, y opcionalmente lo ajusta a un tamaño. Cada módulo indica su carpeta.
    /// </summary>
    public static class ModelKit
    {
        /// <summary>Nombre del hijo que marca un modelo provisional; la validación de producción lo rechaza.</summary>
        public const string PlaceholderMarker = "GRAYBOX";

        public static string PathOf(string folder, string file) =>
            folder.Replace('\\', '/').TrimEnd('/') + "/" + file.Replace('\\', '/');

        /// <summary>Instancia un modelo de la carpeta centrado en su nodo. Con size mayor que cero ajusta su lado más largo.</summary>
        public static Transform Model(Transform parent, string folder, string file, Vector3 position, float size = 0f, Vector3 modelEuler = default, bool onBase = true, Vector3 euler = default, string skipMesh = null)
        {
            string path = PathOf(folder, file);
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? throw new FileNotFoundException($"No existe el modelo {path}.", path);
            return Build(parent, asset, Path.GetFileNameWithoutExtension(file), position, size, modelEuler, onBase ? ModelPivot.BaseCenter : ModelPivot.BoundsCenter, euler, skipMesh);
        }

        /// <summary>Crea el nodo con una copia de source como hijo «Modelo». Sin size conserva la escala real.</summary>
        public static Transform Build(Transform parent, GameObject source, string name, Vector3 position, float size = 0f, Vector3 modelEuler = default, ModelPivot pivot = ModelPivot.BaseCenter, Vector3 euler = default, string skipMesh = null)
        {
            Transform node = Node(null, name, Vector3.zero);
            GameObject model = Object.Instantiate(source, node);
            model.name = "Modelo";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(modelEuler) * source.transform.localRotation;
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            foreach (MeshFilter extra in model.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name == skipMesh).ToList())
            {
                Object.DestroyImmediate(extra.GetComponent<Renderer>());
                Object.DestroyImmediate(extra);
            }
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true)) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Los límites solo se piden si hacen falta: un modelo sin mallas con el pivote original es válido.
            if (size > 0f)
            {
                Bounds original = BoundsOf(node);
                model.transform.localScale *= size / Mathf.Max(original.size.x, original.size.y, original.size.z);
            }
            if (pivot != ModelPivot.AsAuthored)
            {
                Bounds bounds = BoundsOf(node);
                model.transform.localPosition -= pivot == ModelPivot.BaseCenter ? new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) : bounds.center;
            }
            node.SetParent(parent, false);
            node.localPosition = position;
            node.localEulerAngles = euler;
            return node;
        }

        /// <summary>Crea una herramienta a partir de un modelo de la carpeta, apoyada sobre la altura indicada.</summary>
        public static ToolItem Tool(Transform parent, string folder, string file, string display, Vector3 rest, float size, Vector3 modelEuler = default, Vector3? tip = null, float yaw = 0f, string skipMesh = null)
        {
            Transform node = Model(parent, folder, file, Vector3.zero, size, modelEuler, false, default, skipMesh);
            float half = BoundsOf(node).extents.y;
            node.name = display;
            ToolItem item = Item(node, display, tip);
            node.localPosition = rest + Vector3.up * (half + 0.002f);
            node.localEulerAngles = new Vector3(0f, yaw, 0f);
            return item;
        }
    }
}
