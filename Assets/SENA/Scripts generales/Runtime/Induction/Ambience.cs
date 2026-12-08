using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Cambia los colores del domo y del piso. Se usa con la vista en negro.</summary>
    public sealed class Ambience : MonoBehaviour
    {
        private static readonly int Top = Shader.PropertyToID("_TopColor");
        private static readonly int Horizon = Shader.PropertyToID("_HorizonColor");
        private static readonly int Center = Shader.PropertyToID("_CenterColor");
        private static readonly int Rings = Shader.PropertyToID("_RingColor");
        private static readonly int Band = Shader.PropertyToID("_BandColor");

        [SerializeField] private Renderer dome;
        [SerializeField] private Renderer floor;

        public void Apply(AmbienceLook look)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor(Top, look.top);
            block.SetColor(Horizon, look.horizon);
            block.SetColor(Center, look.floorCenter);
            block.SetColor(Rings, look.rings);
            block.SetColor(Band, look.band);
            dome.SetPropertyBlock(block);
            floor.SetPropertyBlock(block);
        }
    }
}
