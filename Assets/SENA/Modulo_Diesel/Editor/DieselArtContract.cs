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

        /// <summary>Agrega los modelos que falten. Los que ya están se editan desde el Inspector y no se tocan.</summary>
        public bool AddMissing(IEnumerable<ModelSpec> specs)
        {
            List<ModelSpec> missing = specs.Where(s => models.All(m => m.file != s.file)).ToList();
            models.AddRange(missing);
            return missing.Count > 0;
        }
    }
}
