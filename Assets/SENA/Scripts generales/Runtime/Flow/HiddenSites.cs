using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>
    /// Sitios de trabajo de una opción que se elige. Mientras se elige no se ven ni se pueden tomar, para no delatar la
    /// respuesta; aparecen cuando la persona llega. Apagados, sus piezas no tienen colliders activos.
    /// </summary>
    public sealed class HiddenSites
    {
        private readonly GameObject[] _sites;

        public HiddenSites(IEnumerable<GameObject> sites) =>
            _sites = sites?.Where(s => s != null).ToArray() ?? new GameObject[0];

        public void Hide()
        {
            foreach (GameObject site in _sites) site.SetActive(false);
        }

        /// <summary>Enciende el sitio si es uno de los que esperan la llegada.</summary>
        public bool Reveal(GameObject site)
        {
            if (site == null || !_sites.Contains(site)) return false;
            site.SetActive(true);
            return true;
        }
    }
}
