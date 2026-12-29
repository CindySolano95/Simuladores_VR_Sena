using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>
    /// Verter sin Unity: sale lo que se sostiene con la boca hacia abajo, y cae en un recipiente solo si la boca queda sobre
    /// su abertura y no muy por encima (el bulto sobre el balde, el balde sobre el comedero).
    /// </summary>
    public static class PourGeometry
    {
        /// <summary>Lo que baja de la abertura sin quedar por debajo de su borde.</summary>
        public const float RimSlack = 0.02f;

        /// <param name="mouthOut">Hacia dónde mira la boca, en el mundo.</param>
        /// <param name="maxFromDown">Grados desde la vertical hacia abajo con los que todavía sale.</param>
        public static bool Tilted(Vector3 mouthOut, float maxFromDown) =>
            mouthOut.sqrMagnitude > 1e-8f && Vector3.Angle(mouthOut, Vector3.down) <= maxFromDown;

        /// <param name="localOffset">La boca medida desde el centro de la abertura, con Y hacia arriba.</param>
        /// <param name="halfSize">Media abertura en X y en Z.</param>
        /// <param name="above">Altura sobre la abertura desde la que ya no cae dentro.</param>
        public static bool Catches(Vector3 localOffset, Vector2 halfSize, float above) =>
            localOffset.y >= -RimSlack && localOffset.y <= above &&
            Mathf.Abs(localOffset.x) <= halfSize.x && Mathf.Abs(localOffset.z) <= halfSize.y;
    }
}
