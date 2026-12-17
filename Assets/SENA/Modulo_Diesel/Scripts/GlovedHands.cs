using System.Collections.Generic;
using System.Linq;
using Autohand;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>
    /// Guantes puestos: las manos de la persona toman el material del guante, así los dedos siguen moviéndose.
    /// Al terminar la tarea vuelven a verse sin guantes.
    /// </summary>
    public sealed class GlovedHands : MonoBehaviour
    {
        [SerializeField] private Hand[] hands;
        [SerializeField] private Material glove;

        private readonly List<(Renderer renderer, Material[] bare)> _covered = new List<(Renderer, Material[])>();

        private void OnEnable()
        {
            foreach (Hand hand in hands)
                foreach (SkinnedMeshRenderer skin in hand.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    _covered.Add((skin, skin.sharedMaterials));
                    skin.sharedMaterials = Enumerable.Repeat(glove, skin.sharedMaterials.Length).ToArray();
                }
        }

        private void OnDisable()
        {
            foreach ((Renderer renderer, Material[] bare) in _covered)
                if (renderer != null) renderer.sharedMaterials = bare;
            _covered.Clear();
        }
    }
}
