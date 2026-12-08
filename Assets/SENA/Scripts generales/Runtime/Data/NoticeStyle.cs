using System;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Aspecto de un tipo de mensaje.</summary>
    [Serializable]
    public struct NoticeStyle
    {
        public Sprite frame;
        public Sprite icon;
        public Color color;
    }
}
