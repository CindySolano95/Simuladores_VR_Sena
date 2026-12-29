using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>
    /// La abertura de un recipiente que recibe lo que se vierte: el balde, el comedero. Su centro está en la boca, con Y
    /// hacia arriba. No trabaja solo: el <see cref="PourSpout"/> que vierte pregunta si su boca cae sobre ella.
    /// </summary>
    public sealed class PourTarget : MonoBehaviour
    {
        [Tooltip("Media abertura, en metros, en X y en Z locales.")]
        [SerializeField] private Vector2 halfSize = new Vector2(0.1f, 0.1f);
        [Tooltip("Metros sobre la abertura desde los que ya no cae dentro.")]
        [SerializeField, Min(0.05f)] private float above = 0.5f;
        [SerializeField] private bool open = true;

        /// <summary>Cerrada, no recibe nada aunque se vierta encima.</summary>
        public bool IsOpen
        {
            get => open;
            set => open = value;
        }

        public bool Catches(Vector3 mouth) => open && PourGeometry.Catches(transform.InverseTransformPoint(mouth), halfSize, above);

        /// <summary>Hasta dónde llega el chorro: la abertura, debajo de la boca.</summary>
        public Vector3 Landing(Vector3 mouth)
        {
            Vector3 local = transform.InverseTransformPoint(mouth);
            return transform.TransformPoint(new Vector3(local.x, 0f, local.z));
        }
    }
}
