using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>
    /// Deja que unas piezas atraviesen a otras mientras dura un paso. Los colisionadores del motor son cajas más grandes
    /// que lo que se ve: frenarían la mano o la llave antes de llegar a donde se trabaja.
    /// </summary>
    internal static class Clearance
    {
        public static void Set(IEnumerable<Component> movers, IEnumerable<Component> obstacles, bool pass)
        {
            Collider[] blockers = CollidersOf(obstacles).ToArray();
            foreach (Collider own in CollidersOf(movers))
                foreach (Collider blocker in blockers)
                    Physics.IgnoreCollision(own, blocker, pass);
        }

        private static IEnumerable<Collider> CollidersOf(IEnumerable<Component> owners) =>
            owners.SelectMany(o => o.GetComponentsInChildren<Collider>(true));
    }
}
