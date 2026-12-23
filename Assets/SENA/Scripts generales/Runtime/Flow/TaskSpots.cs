using System;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Dónde quedan la persona, los paneles, el tablero y los avisos en un sitio de trabajo.</summary>
    [Serializable]
    public sealed class TaskSpots
    {
        public Transform player;
        public Transform panel;
        public Transform hud;
        public Transform notice;

        public TaskSpots() { }

        public TaskSpots(Transform player, Transform panel, Transform hud, Transform notice) =>
            (this.player, this.panel, this.hud, this.notice) = (player, panel, hud, notice);
    }
}
