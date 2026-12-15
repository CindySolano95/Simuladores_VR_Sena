using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Sena.EditorTools
{
    /// <summary>El arte no cumple el contrato en modo producción: falta el modelo o un anclaje, un anclaje está duplicado o el modelo es provisional.</summary>
    public sealed class ArtContractException : Exception
    {
        public ArtContractException(string message) : base(message) { }
    }

    /// <summary>Modelo construido: su nodo, si es provisional y sus anclajes resueltos por nombre.</summary>
    public sealed class ArtModel
    {
        private readonly IReadOnlyDictionary<string, Transform> _anchors;

        public Transform Node { get; }
        public bool IsPlaceholder { get; }

        public ArtModel(Transform node, bool isPlaceholder, IReadOnlyDictionary<string, Transform> anchors)
        {
            Node = node;
            IsPlaceholder = isPlaceholder;
            _anchors = anchors;
        }

        /// <summary>Anclaje declarado en el ModelSpec. Pedir uno no declarado es un error del constructor.</summary>
        public Transform Anchor(string name) =>
            _anchors.TryGetValue(name, out Transform anchor)
                ? anchor
                : throw new KeyNotFoundException($"El anclaje {name} no está declarado en el ModelSpec de {Node.name}.");
    }

    /// <summary>
    /// Construcción de arte de un módulo según su contrato (ModelSpec). Usa escala real y el pivote del modelo.
    /// En graybox sustituye lo que falta por provisionales marcados con ModelKit.PlaceholderMarker y avisa;
    /// en producción lo rechaza con ArtContractException. Una escena de entrega no debe contener esa marca.
    /// </summary>
    public sealed class ArtContext
    {
        private readonly Func<string, GameObject> _load;
        private readonly List<string> _issues = new List<string>();

        public string Folder { get; }
        public ArtMode Mode { get; }

        /// <summary>Avisos de graybox acumulados: modelos provisionales y anclajes faltantes o duplicados.</summary>
        public IReadOnlyList<string> Issues => _issues;

        /// <param name="load">Cargador de modelos por ruta; por defecto, el AssetDatabase.</param>
        public ArtContext(string folder, ArtMode mode, Func<string, GameObject> load = null)
        {
            Folder = folder;
            Mode = mode;
            _load = load ?? (path => AssetDatabase.LoadAssetAtPath<GameObject>(path));
        }

        public ArtModel Model(Transform parent, ModelSpec spec, Vector3 position, Vector3 euler = default)
        {
            Validate(spec);
            string path = ModelKit.PathOf(Folder, spec.file);
            string name = Path.GetFileNameWithoutExtension(spec.file);
            GameObject asset = _load(path);

            if (asset == null)
            {
                if (Mode == ArtMode.Production) throw new ArtContractException($"[Arte producción] Falta el modelo {path}.");
                Warn($"Falta el modelo {path}: se usa un provisional de {Format(spec.placeholderSize)} m con los anclajes de los datos.");
                Transform placeholder = Placeholder(parent, name, spec, position, euler);
                return new ArtModel(placeholder, true, spec.anchors.ToDictionary(a => a.name, a => PlaceholderAnchor(placeholder, a)));
            }

            bool marked = HasMarker(asset.transform);
            if (marked && Mode == ArtMode.Production)
                throw new ArtContractException($"[Arte producción] {path} sigue siendo provisional (contiene {ModelKit.PlaceholderMarker}).");
            if (marked) Warn($"{path} es provisional (contiene {ModelKit.PlaceholderMarker}).");

            Transform node = ModelKit.Build(parent, asset, name, position, 0f, default, ModelPivot.AsAuthored, euler);
            return new ArtModel(node, marked, ResolveAnchors(node, spec, path));
        }

        /// <summary>Revisa un modelo contra su contrato sin construirlo. Útil para validar entregas de arte.</summary>
        public List<string> Inspect(ModelSpec spec)
        {
            Validate(spec);
            string path = ModelKit.PathOf(Folder, spec.file);
            GameObject asset = _load(path);
            if (asset == null) return new List<string> { $"{path}: no existe" };

            var problems = new List<string>();
            if (HasMarker(asset.transform)) problems.Add($"{path}: es provisional (contiene {ModelKit.PlaceholderMarker})");
            Transform[] all = asset.GetComponentsInChildren<Transform>(true);
            foreach (AnchorSpec anchor in spec.anchors)
            {
                string problem = AnchorProblem(anchor.name, all.Count(t => t.name == anchor.name));
                if (problem != null) problems.Add($"{path}: {problem}");
            }
            return problems;
        }

        private Dictionary<string, Transform> ResolveAnchors(Transform node, ModelSpec spec, string path)
        {
            var anchors = new Dictionary<string, Transform>();
            var problems = new List<string>();
            Transform[] all = node.GetComponentsInChildren<Transform>(true);

            foreach (AnchorSpec anchor in spec.anchors)
            {
                Transform[] found = all.Where(t => t.name == anchor.name).ToArray();
                string problem = AnchorProblem(anchor.name, found.Length);
                if (problem != null) problems.Add(problem);
                // Con duplicados se usa el primero en el orden de la jerarquía; sin ninguno, el provisional de los datos.
                anchors[anchor.name] = found.Length > 0 ? found[0] : Mode == ArtMode.Graybox ? PlaceholderAnchor(node, anchor) : null;
            }

            if (problems.Count > 0 && Mode == ArtMode.Production)
            {
                Object.DestroyImmediate(node.gameObject); // un modelo rechazado no queda a medio construir en la escena
                throw new ArtContractException($"[Arte producción] {path}: {string.Join("; ", problems)}.");
            }
            foreach (string problem in problems) Warn($"{path}: {problem}.");
            return anchors;
        }

        private static string AnchorProblem(string name, int count) =>
            count == 0 ? $"falta el anclaje {name}"
            : count > 1 ? $"el anclaje {name} aparece {count} veces"
            : null;

        /// <summary>Caja del tamaño de los datos, apoyada en su base y marcada como provisional.</summary>
        private static Transform Placeholder(Transform parent, string name, ModelSpec spec, Vector3 position, Vector3 euler)
        {
            Transform node = SceneKit.Node(parent, name, position, euler);
            Transform model = SceneKit.Node(node, "Modelo", Vector3.zero);
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = ModelKit.PlaceholderMarker;
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            box.transform.SetParent(model, false);
            box.transform.localScale = spec.placeholderSize;
            box.transform.localPosition = Vector3.up * spec.placeholderSize.y / 2f;
            return node;
        }

        /// <summary>Anclaje sacado de los datos, marcado como provisional para que una auditoría de escena lo encuentre.</summary>
        private static Transform PlaceholderAnchor(Transform node, AnchorSpec anchor)
        {
            Transform created = SceneKit.Node(node, anchor.name, anchor.position, anchor.euler);
            SceneKit.Node(created, ModelKit.PlaceholderMarker, Vector3.zero);
            return created;
        }

        /// <summary>Errores del propio ModelSpec (de los datos, no del arte): se rechazan en cualquier modo.</summary>
        private static void Validate(ModelSpec spec)
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            if (string.IsNullOrWhiteSpace(spec.file)) throw new ArgumentException("El ModelSpec no indica el archivo del modelo.", nameof(spec));
            if (spec.anchors == null) throw new ArgumentException($"{spec.file}: la lista de anclajes del ModelSpec es nula.", nameof(spec));
            if (spec.anchors.Any(a => a == null || string.IsNullOrWhiteSpace(a.name)))
                throw new ArgumentException($"{spec.file}: hay un anclaje sin nombre en el ModelSpec.", nameof(spec));
            string repeated = spec.anchors.GroupBy(a => a.name).FirstOrDefault(g => g.Count() > 1)?.Key;
            if (repeated != null)
                throw new ArgumentException($"{spec.file}: el anclaje {repeated} está declarado más de una vez en el ModelSpec.", nameof(spec));
        }

        private static bool HasMarker(Transform root) =>
            root.GetComponentsInChildren<Transform>(true).Any(t => t.name == ModelKit.PlaceholderMarker);

        private void Warn(string message)
        {
            _issues.Add(message);
            Debug.LogWarning($"[Arte graybox] {message}");
        }

        private static string Format(Vector3 v) =>
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.###} × {1:0.###} × {2:0.###}", v.x, v.y, v.z);
    }
}
