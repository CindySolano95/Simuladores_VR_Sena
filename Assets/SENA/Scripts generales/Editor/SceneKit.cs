using System;
using System.IO;
using System.Linq;
using Autohand;
using Sena.Interaction;
using Sena.Runtime;
using UnityEditor;
using UnityEngine;
using static Sena.EditorTools.SerializedFields;
using Highlighter = Sena.Interaction.Highlighter;
using Object = UnityEngine.Object;

namespace Sena.EditorTools
{
    /// <summary>Piezas para armar estaciones en cualquier módulo: jugador, formas, objetos que se toman, zonas y superficies.</summary>
    public static class SceneKit
    {
        private const int ZoneLayer = 2;

        /// <summary>Carpeta de lo que se genera. Cada armador de escena indica la suya antes de empezar.</summary>
        public static string Output { get; set; }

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
            string path = $"{Output}/Materiales/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Directory.CreateDirectory(Output + "/Materiales");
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

        /// <summary>Jugador de Auto Hand sin desplazamiento, con su conexión al flujo y el fundido de la vista.</summary>
        public static AutoHandRig Player(Transform flow, out ScreenFader fader)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SENA/Prefabs/XRPlayer_SENA.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            AutoHandPlayer player = instance.GetComponentInChildren<AutoHandPlayer>();
            // Todo está al alcance de la persona: no hay desplazamiento con palanca ni teletransporte.
            player.useMovement = false;
            foreach (Teleporter teleporter in instance.GetComponentsInChildren<Teleporter>(true)) teleporter.gameObject.SetActive(false);
            // Las manos de previsualización duplican el costo de física y no se usan.
            foreach (HandProjector projector in instance.GetComponentsInChildren<HandProjector>(true)) projector.gameObject.SetActive(false);

            Camera camera = player.headCamera;
            camera.tag = "MainCamera";
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(0xDD, 0xE3, 0xE6, 0xFF);

            AutoHandRig rig = flow.gameObject.AddComponent<AutoHandRig>();
            Set(rig, "player", player);

            Material black = Mat("Fundido", "Universal Render Pipeline/Unlit", UnityEngine.Color.black, true, 4500);
            GameObject cover = Shape(camera.transform, "Fundido", PrimitiveType.Quad, new Vector3(0f, 0f, 0.1f), Vector3.one, black);
            fader = flow.gameObject.AddComponent<ScreenFader>();
            Set(fader, "cover", cover.GetComponent<Renderer>());
            return rig;
        }

        public static Bounds BoundsOf(Transform root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        /// <summary>
        /// Convierte un nodo en un objeto que se puede tomar. El nodo debe estar centrado en su modelo y sin rotar.
        /// Con bakeHighlightTargets en false no se guardan los destinos del contorno: Highlighter toma las mallas que el
        /// nodo tenga al mostrarse por primera vez. Sirve cuando el arte del nodo se reemplaza sin volver a llamar a Item.
        /// </summary>
        public static ToolItem Item(Transform node, string display, Vector3? tip = null, string detail = null, bool bakeHighlightTargets = true)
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
            if (bakeHighlightTargets) Set(highlighter, "targets", node.GetComponentsInChildren<MeshFilter>(true));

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
