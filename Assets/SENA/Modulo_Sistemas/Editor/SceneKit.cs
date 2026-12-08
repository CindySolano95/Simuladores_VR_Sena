using System;
using System.IO;
using System.Linq;
using Autohand;
using Sena.EditorTools;
using Sena.Interaction;
using Sena.Runtime;
using UnityEditor;
using UnityEngine;
using static Sena.EditorTools.SerializedFields;
using Highlighter = Sena.Interaction.Highlighter;
using Object = UnityEngine.Object;

namespace Sena.Modulo.Sistemas.Editor
{
    /// <summary>Piezas para armar estaciones: modelos, herramientas, zonas, textos y botones.</summary>
    public static class SceneKit
    {
        public const string Models = "Assets/SENA/Modulo_Sistemas/PROYECTO/cosas/";
        private const string Generated = "Assets/SENA/Modulo_Sistemas/Generado";
        private const int ZoneLayer = 2;

        public static Material Outline => Mat("Contorno", "SENA/Outline", UiAtlas.Theme.guide);
        public static Material Ghost => Mat("Silueta", "Universal Render Pipeline/Unlit", new Color32(0x50, 0xE5, 0xF9, 0x60), true);

        public static Transform Node(Transform parent, string name, Vector3 position, Vector3 euler = default)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = position;
            node.localEulerAngles = euler;
            return node;
        }

        public static Material Mat(string name, string shader, Color color, bool transparent = false, int queue = -1)
        {
            string path = $"{Generated}/Materiales/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Directory.CreateDirectory(Generated + "/Materiales");
            material = new Material(Shader.Find(shader));
            material.SetColor("_BaseColor", color);
            if (transparent)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.SetOverrideTag("RenderType", "Transparent");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = queue > 0 ? queue : 3000;
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        public static Material Color(string name, string html)
        {
            ColorUtility.TryParseHtmlString(html, out Color color);
            return Mat(name, "Universal Render Pipeline/Lit", color, color.a < 1f);
        }

        public static GameObject Shape(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Vector3 euler = default, bool collider = false)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            if (!collider) Object.DestroyImmediate(shape.GetComponent<Collider>());
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.transform.localEulerAngles = euler;
            shape.GetComponent<MeshRenderer>().sharedMaterial = material;
            shape.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return shape;
        }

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

        public static Bounds BoundsOf(Transform root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        /// <summary>Convierte un nodo en un objeto que se puede tomar. El nodo debe estar centrado en su modelo y sin rotar.</summary>
        public static ToolItem Item(Transform node, string display, Vector3? tip = null, string detail = null)
        {
            // Algunos modelos vienen marcados como estáticos: en el visor su imagen no seguiría a la mano.
            foreach (Transform part in node.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
            Quaternion rotation = node.rotation;
            node.rotation = Quaternion.identity;
            Bounds bounds = BoundsOf(node);
            node.gameObject.layer = LayerMask.NameToLayer("Grabbable");
            BoxCollider box = node.gameObject.AddComponent<BoxCollider>();
            box.center = node.InverseTransformPoint(bounds.center);
            Vector3 scale = node.lossyScale;
            box.size = new Vector3(Mathf.Max(bounds.size.x, 0.022f) / scale.x, Mathf.Max(bounds.size.y, 0.022f) / scale.y, Mathf.Max(bounds.size.z, 0.022f) / scale.z);
            node.rotation = rotation;

            Rigidbody body = node.gameObject.AddComponent<Rigidbody>();
            body.mass = 0.4f;
            body.isKinematic = true;
            Grabbable grabbable = node.gameObject.AddComponent<Grabbable>();
            grabbable.throwPower = 0.3f;
            ToolItem item = node.gameObject.AddComponent<ToolItem>();
            Highlighter highlighter = node.gameObject.AddComponent<Highlighter>();
            Set(highlighter, "outline", Outline);
            Set(highlighter, "targets", node.GetComponentsInChildren<MeshFilter>(true));

            Set(item, "displayName", display);
            var serialized = new SerializedObject(item);
            serialized.FindProperty("zoneLayers").intValue = 1 << ZoneLayer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (tip.HasValue) Set(item, "tip", Node(node, "Punta", tip.Value));

            // Los componentes con detalle muestran una ficha informativa; los demás, solo su nombre.
            RectTransform caption = detail == null
                ? UiKit.Tag(node, display, Vector3.up * 0.14f)
                : UiKit.InfoCard(node, display, detail, Vector3.up * 0.14f);
            caption.gameObject.AddComponent<CaptionBillboard>();
            Set(item, "caption", caption.gameObject);
            return item;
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

        public static DropZone Zone(Transform parent, string name, Vector3 position, Vector3 size, ToolItem[] accepts, Transform[] slots, GameObject silhouette = null, bool lockItem = false)
        {
            Transform node = Node(parent, name, position);
            node.gameObject.layer = ZoneLayer;
            BoxCollider box = node.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            DropZone zone = node.gameObject.AddComponent<DropZone>();
            Set(zone, "accepts", accepts);
            Set(zone, "slots", slots);
            Set(zone, "lockOnPlace", lockItem);
            if (silhouette != null) Set(zone, "silhouette", silhouette);
            return zone;
        }

        /// <summary>Copia visual traslúcida de un objeto en la posición de destino.</summary>
        public static GameObject Silhouette(ToolItem item, Transform slot)
        {
            Transform ghost = Node(slot, "Silueta", Vector3.zero);
            foreach (MeshFilter source in item.GetComponentsInChildren<MeshFilter>())
            {
                var copy = new GameObject(source.name);
                copy.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                MeshRenderer renderer = copy.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = Enumerable.Repeat(Ghost, source.sharedMesh.subMeshCount).ToArray();
                copy.transform.SetParent(item.transform, false);
                copy.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                Vector3 parentScale = item.transform.lossyScale;
                Vector3 scale = source.transform.lossyScale;
                copy.transform.localScale = new Vector3(scale.x / parentScale.x, scale.y / parentScale.y, scale.z / parentScale.z);
                Vector3 position = copy.transform.localPosition;
                Quaternion rotation = copy.transform.localRotation;
                copy.transform.SetParent(ghost, false);
                copy.transform.localPosition = position;
                copy.transform.localRotation = rotation;
            }
            return ghost.gameObject;
        }

        public static RubSurface Rub(Transform parent, string name, Vector3 position, Vector3 size, ToolItem[] tools, float distance, GameObject[] dirt, Vector3 euler = default)
        {
            Transform node = Node(parent, name, position, euler);
            BoxCollider box = node.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            RubSurface surface = node.gameObject.AddComponent<RubSurface>();
            Set(surface, "tools", tools);
            Set(surface, "requiredDistance", distance);
            Set(surface, "dirt", dirt);
            return surface;
        }

        public static Highlighter Glow(GameObject target)
        {
            Highlighter highlighter = target.AddComponent<Highlighter>();
            Set(highlighter, "outline", Outline);
            Set(highlighter, "targets", target.GetComponentsInChildren<MeshFilter>(true));
            return highlighter;
        }
    }
}
