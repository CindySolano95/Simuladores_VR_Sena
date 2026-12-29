using System;
using Autohand;
using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>
    /// El frasco ámbar en la mano: dónde está su boca, si lleva la tapa y cuándo la otra mano la toca. La lógica de llenado
    /// está en <see cref="BottleSampling"/>; aquí solo lo que se ve y se toca.
    /// </summary>
    [RequireComponent(typeof(ToolItem))]
    public sealed class SampleBottle : MonoBehaviour
    {
        [Tooltip("Centro de la boca. Su eje Y sale del frasco.")]
        [SerializeField] private Transform mouth;
        [Tooltip("Centro del fondo interior, con Y hacia la boca: desde aquí se mide la sonda.")]
        [SerializeField] private Transform innerBottom;
        [SerializeField] private GameObject cap;
        [Tooltip("Burbujas que salen de la boca al taparlo fuera del agua.")]
        [SerializeField] private ParticleSystem bubbles;
        [Tooltip("Opcional: el agua dentro del frasco, que se ve solo mientras está lleno.")]
        [SerializeField] private GameObject water;

        public ToolItem Item { get; private set; }
        public Transform Mouth => mouth;
        public Transform InnerBottom => innerBottom;

        /// <summary>La otra mano, la que no sostiene el frasco, tocó la tapa o la boca.</summary>
        public event Action CapTouched;

        private void Awake() => Item = GetComponent<ToolItem>();

        public void ShowCap(bool visible) => cap.SetActive(visible);

        public void ShowWater(bool visible)
        {
            if (water != null) water.SetActive(visible);
        }

        public void ShowBubbles()
        {
            if (bubbles != null) bubbles.Play();
        }

        /// <summary>Lo llama el disparador de la tapa. Solo cuenta la mano libre, para que la que sostiene no lo destape al agarrarlo.</summary>
        public void Touch(Hand hand)
        {
            if (!Item.IsHeld || hand == null || hand == Item.HoldingHand) return;
            CapTouched?.Invoke();
        }
    }
}
