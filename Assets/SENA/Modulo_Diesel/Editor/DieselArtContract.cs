using System.Collections.Generic;
using System.Linq;
using Sena.EditorTools;
using UnityEngine;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>Modelos que el módulo espera del arte: archivo, tamaño real y anclajes.</summary>
    public sealed class DieselArtContract : ScriptableObject
    {
        [SerializeField] private List<ModelSpec> models = new List<ModelSpec>();

        public IReadOnlyList<ModelSpec> Models => models;

        private const string Prefix = "MOT_", Extension = ".prefab";

        public static string FileOf(string id) => Prefix + id + Extension;

        public static string IdOf(ModelSpec spec) => spec.file.Substring(Prefix.Length, spec.file.Length - Prefix.Length - Extension.Length);

        public ModelSpec Find(string id) =>
            models.Find(m => m.file == FileOf(id)) ?? throw new KeyNotFoundException($"El contrato de arte no incluye {FileOf(id)}.");

        /// <summary>Agrega los modelos y los anclajes que falten. Lo que ya está se edita desde el Inspector y no se toca.</summary>
        public bool AddMissing(IEnumerable<ModelSpec> specs)
        {
            bool changed = false;
            foreach (ModelSpec spec in specs)
            {
                ModelSpec existing = models.Find(m => m.file == spec.file);
                if (existing == null) models.Add(spec);
                else if (!AddMissingAnchors(existing, spec.anchors)) continue;
                changed = true;
            }
            return changed;
        }

        private static bool AddMissingAnchors(ModelSpec spec, AnchorSpec[] anchors)
        {
            AnchorSpec[] missing = anchors.Where(a => spec.anchors.All(e => e.name != a.name)).ToArray();
            spec.anchors = spec.anchors.Concat(missing).ToArray();
            return missing.Length > 0;
        }
    }
}
