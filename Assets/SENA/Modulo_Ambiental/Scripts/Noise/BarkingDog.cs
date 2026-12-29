using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>
    /// El perro del diseñador ladra mientras dura la interferencia; el resto del tiempo olfatea. Usa los estados de su
    /// propio controlador de animación, sin cambiarlo.
    /// </summary>
    public sealed class BarkingDog : TimedInterference
    {
        [SerializeField] private Animator dog;
        [SerializeField] private string idleState = "Perro_Olfatea";
        [SerializeField] private string barkState = "Perro_Ladra";

        protected override void OnIdle() => PlayState(idleState);

        protected override void OnPlay() => PlayState(barkState);

        protected override void Animate(float progress) { }

        protected override void OnPaused(bool paused)
        {
            if (dog != null) dog.speed = paused ? 0f : 1f;
        }

        private void PlayState(string state)
        {
            if (dog == null) return;
            dog.speed = 1f;
            dog.Play(state, 0, 0f);
        }
    }
}
