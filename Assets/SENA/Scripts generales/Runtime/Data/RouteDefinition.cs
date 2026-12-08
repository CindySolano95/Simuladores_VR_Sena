using System.Collections.Generic;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Módulos del pasillo, de izquierda a derecha. Para habilitar uno basta con escribir su escena.</summary>
    [CreateAssetMenu(menuName = "SENA/Recorrido", fileName = "Recorrido")]
    public sealed class RouteDefinition : ScriptableObject
    {
        public List<PortalDefinition> portals = new List<PortalDefinition>();

        /// <summary>Primer módulo disponible que falta, o nulo si ya se hicieron todos.</summary>
        public PortalDefinition Next => portals.Find(p => p.IsAvailable && !VisitSession.IsCompleted(p.code));
    }
}
