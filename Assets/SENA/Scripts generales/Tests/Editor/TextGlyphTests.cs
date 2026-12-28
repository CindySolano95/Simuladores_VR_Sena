using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Sena.EditorTools;
using Sena.Runtime;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Sena.Tests.Editor
{
    /// <summary>
    /// Todo texto de los datos y de los componentes de las escenas se puede escribir con la letra de los paneles.
    /// Falla si un texto usa un símbolo que la letra no tiene: en el visor sale un cuadrado (pasó con ▶ y ✓ del sonómetro).
    /// </summary>
    public sealed class TextGlyphTests
    {
        private static readonly Regex RichTextTag = new Regex("<[^>]+>");

        private static IEnumerable<string> DataAssets() =>
            AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/SENA/DATA" })
                .Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p);

        private static IEnumerable<string> ProjectScenes() => SceneAudit.ProjectScenes();

        [Test]
        public void HayLetrasYDatosParaRevisar()
        {
            Assert.IsNotNull(UiAtlas.Theme.regular);
            Assert.IsNotNull(UiAtlas.Theme.bold);
            CollectionAssert.IsNotEmpty(DataAssets().ToList());
        }

        [TestCaseSource(nameof(DataAssets))]
        public void TextosDeDatos_UsanLetrasQueExisten(string path)
        {
            List<string> problems = AssetDatabase.LoadAllAssetsAtPath(path).OfType<ScriptableObject>()
                .SelectMany(asset => Missing(asset, path)).ToList();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [TestCaseSource(nameof(ProjectScenes))]
        public void TextosDeEscena_UsanLetrasQueExisten(string path)
        {
            using var opened = new OpenedScene(path);
            List<string> problems = SceneAudit.AllComponents<MonoBehaviour>(opened.Scene)
                .Where(c => c != null && (c is TMP_Text || (c.GetType().Namespace ?? "").StartsWith("Sena")))
                .SelectMany(c => Missing(c, SceneAudit.PathOf(c.gameObject))).ToList();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        private static IEnumerable<string> Missing(Object target, string where)
        {
            TMP_FontAsset[] fonts = { UiAtlas.Theme.regular, UiAtlas.Theme.bold };
            using var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.String || string.IsNullOrEmpty(property.stringValue)) continue;
                string visible = new string(RichTextTag.Replace(property.stringValue, "").Where(ch => !char.IsControl(ch)).ToArray());
                var absent = new HashSet<char>();
                foreach (TMP_FontAsset font in fonts)
                    if (!font.HasCharacters(visible, out uint[] missing, true, false)) absent.UnionWith(missing.Select(code => (char)code));
                if (absent.Count > 0)
                    yield return $"{where} · {target.GetType().Name}.{property.propertyPath}: «{string.Join(" ", absent.Select(c => $"{c} (U+{(int)c:X4})"))}» en «{Short(property.stringValue)}»";
            }
        }

        private static string Short(string text) => text.Length <= 70 ? text : text.Substring(0, 70) + "…";
    }
}
