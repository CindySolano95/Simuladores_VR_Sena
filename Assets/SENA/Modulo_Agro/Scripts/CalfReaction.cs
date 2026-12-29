using UnityEngine;

namespace Sena.Modulo.Agro
{
    public enum CalfMood { Resting, Startled, Calm }

    /// <summary>
    /// Cómo responde el ternero débil a quien se acerca. Por detrás se sobresalta: se corre de lado y levanta la cabeza de
    /// golpe. Por el costado se calma: gira la cabeza despacio hacia la persona. El animador del diseñador sigue con la
    /// respiración; esto se suma encima solo mientras dura el gesto, y después todo vuelve a su lugar.
    /// </summary>
    public sealed class CalfReaction : MonoBehaviour
    {
        [Tooltip("La raíz del ternero del diseñador: se corre al sobresaltarse.")]
        [SerializeField] private Transform body;
        [Tooltip("El hueso de la cabeza.")]
        [SerializeField] private Transform head;
        [Tooltip("Hacia dónde se corre al sobresaltarse, en el mundo.")]
        [SerializeField] private Vector3 away = Vector3.left;
        [SerializeField, Min(0.1f)] private float startleSeconds = 0.9f;
        [SerializeField, Min(0f)] private float startleShift = 0.08f;
        [SerializeField, Min(0f)] private float startleLift = 18f;
        [SerializeField, Min(0.1f)] private float calmSeconds = 2.4f;
        [SerializeField, Min(0f)] private float calmTurn = 22f;

        private Vector3 _bodyHome;
        private Quaternion _headHome;
        private float _elapsed;

        public CalfMood Mood { get; private set; } = CalfMood.Resting;

        private void Awake()
        {
            if (Mood == CalfMood.Resting) enabled = false;
        }

        public void Startle() => Play(CalfMood.Startled);

        public void Calm() => Play(CalfMood.Calm);

        /// <summary>Vuelve a su sitio de inmediato, a mitad del gesto o al reiniciar la tarea.</summary>
        public void Rest()
        {
            if (Mood == CalfMood.Resting) return;
            body.position = _bodyHome;
            head.localRotation = _headHome;
            Mood = CalfMood.Resting;
            enabled = false;
        }

        private void Play(CalfMood mood)
        {
            Rest();
            _bodyHome = body.position;
            _headHome = head.localRotation;
            _elapsed = 0f;
            Mood = mood;
            enabled = true;
        }

        // Después del animador, para que el gesto se vea encima de la respiración.
        private void LateUpdate()
        {
            _elapsed += Time.deltaTime;
            float seconds = Mood == CalfMood.Startled ? startleSeconds : calmSeconds;
            float t = Mathf.Clamp01(_elapsed / seconds);
            if (t >= 1f)
            {
                Rest();
                return;
            }
            float arc = Mathf.Sin(t * Mathf.PI);
            if (Mood == CalfMood.Startled)
            {
                Vector3 side = Vector3.ProjectOnPlane(away, Vector3.up).normalized;
                float shake = Mathf.Sin(_elapsed * 45f) * 0.25f * (1f - t);
                body.position = _bodyHome + side * startleShift * (arc + shake);
                Vector3 across = Vector3.Cross(Vector3.up, side);
                head.localRotation = _headHome;
                head.rotation = Quaternion.AngleAxis(-startleLift * arc, across) * head.rotation;
            }
            else
            {
                head.localRotation = _headHome;
                head.rotation = Quaternion.AngleAxis(calmTurn * arc, Vector3.up) * head.rotation;
            }
        }
    }
}
