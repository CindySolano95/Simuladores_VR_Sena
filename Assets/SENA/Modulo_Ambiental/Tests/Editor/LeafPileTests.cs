using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Highlighter = Sena.Interaction.Highlighter;

namespace Sena.Modulo.Ambiental.Tests
{
    /// <summary>
    /// Cada montón de hojas que falta apartar brilla, y deja de brillar al pasarle la mano.
    /// En el visor el aviso decía que había hojas, pero no se sabía cuáles ni cómo quitarlas.
    /// </summary>
    public sealed class LeafPileTests
    {
        private GameObject _root;
        private Material _outline;

        [TearDown]
        public void CleanUp()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_outline);
        }

        private LeafPile NewPile(out Transform visual)
        {
            _outline = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            // Apagado: así el montón se aparta en el acto, sin corrutina.
            _root = new GameObject("Toque montón");
            _root.SetActive(false);
            _root.AddComponent<BoxCollider>().isTrigger = true;
            visual = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            visual.SetParent(_root.transform, false);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            var glow = visual.gameObject.AddComponent<Highlighter>();
            using (var so = new SerializedObject(glow)) { so.FindProperty("outline").objectReferenceValue = _outline; so.ApplyModifiedPropertiesWithoutUndo(); }
            var pile = _root.AddComponent<LeafPile>();
            using (var so = new SerializedObject(pile))
            {
                so.FindProperty("visual").objectReferenceValue = visual;
                so.FindProperty("glow").objectReferenceValue = glow;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return pile;
        }

        private static bool Glowing(Transform visual)
        {
            Transform copy = visual.Find("Contorno");
            return copy != null && copy.gameObject.activeSelf;
        }

        [Test]
        public void Marcado_BrillaHastaQueSeAparta()
        {
            LeafPile pile = NewPile(out Transform visual);
            pile.SetMarked(true);
            Assert.IsTrue(pile.IsMarked);
            Assert.IsTrue(Glowing(visual), "Mientras falta apartarlo, el montón brilla.");
            pile.Sweep();
            Assert.IsFalse(pile.IsMarked);
            Assert.IsFalse(Glowing(visual), "Apartado, ya no brilla.");
        }

        [Test]
        public void YaApartado_NoVuelveABrillar()
        {
            LeafPile pile = NewPile(out Transform visual);
            pile.Sweep();
            pile.SetMarked(true);
            Assert.IsFalse(pile.IsMarked);
            Assert.IsFalse(Glowing(visual));
        }

        [Test]
        public void Desmarcado_DejaDeBrillar()
        {
            LeafPile pile = NewPile(out Transform visual);
            pile.SetMarked(true);
            pile.SetMarked(false);
            Assert.IsFalse(Glowing(visual));
            Assert.IsFalse(pile.IsSwept, "Desmarcarlo no lo aparta.");
        }
    }
}
