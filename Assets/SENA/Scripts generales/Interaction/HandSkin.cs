using System;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Parte visible de una mano, con el material que lleva sin guante.</summary>
    [Serializable]
    public sealed class HandSkin
    {
        public SkinnedMeshRenderer renderer;
        public Material bare;
    }
}
