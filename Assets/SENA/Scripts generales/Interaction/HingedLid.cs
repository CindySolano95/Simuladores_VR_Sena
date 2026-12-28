using System.Collections;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>
    /// Tapa que gira sobre una bisagra: este objeto es la bisagra y la tapa cuelga de él. Cerrada, su giro local es nulo;
    /// abierta, gira <see cref="openAngle"/> grados sobre <see cref="axis"/>. Solo anima mientras se mueve; apagada o
    /// fuera de juego se pone de una vez en su sitio.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HingedLid : MonoBehaviour
    {
        [Tooltip("Eje local de la bisagra. Con el borde delantero hacia +Z, girar sobre −X lo levanta.")]
        [SerializeField] private Vector3 axis = Vector3.left;
        [SerializeField, Range(10f, 180f)] private float openAngle = 105f;
        [SerializeField, Min(0.05f)] private float seconds = 0.45f;
        [Tooltip("Opcional: el sonido de abrir o cerrar.")]
        [SerializeField] private AudioSource creak;

        private Coroutine _moving;

        public bool IsOpen { get; private set; }

        public void SetOpen(bool open)
        {
            if (_moving != null) StopCoroutine(_moving);
            _moving = null;
            IsOpen = open;
            Quaternion target = Pose(open);
            if (Application.isPlaying && isActiveAndEnabled)
            {
                if (creak != null) creak.Play();
                _moving = StartCoroutine(Swing(target));
            }
            else transform.localRotation = target;
        }

        private Quaternion Pose(bool open) => open ? Quaternion.AngleAxis(openAngle, axis) : Quaternion.identity;

        private IEnumerator Swing(Quaternion target)
        {
            Quaternion from = transform.localRotation;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                transform.localRotation = Quaternion.Slerp(from, target, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            transform.localRotation = target;
            _moving = null;
        }

        private void OnDisable()
        {
            if (_moving == null) return;
            _moving = null;
            transform.localRotation = Pose(IsOpen);
        }
    }
}
