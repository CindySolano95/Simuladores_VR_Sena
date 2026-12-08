using System;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Un módulo visto desde el pasillo. Sin escena asignada aparece como «Próximamente».</summary>
    [Serializable]
    public sealed class PortalDefinition
    {
        [Tooltip("El mismo código de la definición del módulo, por ejemplo SIS.")]
        public string code;
        public int number;
        public string title;
        public string role;
        [Min(1)] public int minutes = 9;
        public Color color = Color.white;
        [Tooltip("Nombre de la escena. Vacío: próximamente.")]
        public string scene;
        [Tooltip("Vista del escenario que se ve a través del portal.")]
        public Texture2D preview;

        public bool IsAvailable => !string.IsNullOrEmpty(scene);
    }
}
