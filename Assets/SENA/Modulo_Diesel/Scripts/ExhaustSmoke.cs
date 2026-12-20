using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>
    /// Humo que sale del escape con el motor encendido. Con hollín se vuelve negro, denso y más grande;
    /// al despejarse se aclara y pierde intensidad poco a poco. Solo cambia el humo que va saliendo:
    /// el que ya está en el aire se disipa con su color. Solo se actualiza mientras dura una transición.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class ExhaustSmoke : MonoBehaviour
    {
        [Header("Humo normal")]
        [SerializeField] private Color normalColor = new Color(0.75f, 0.75f, 0.75f, 0.5f);
        [SerializeField, Min(0f)] private float normalRate = 8f;
        [SerializeField, Min(0.01f)] private float normalSize = 0.12f;

        [Header("Humo negro por hollín")]
        [SerializeField] private Color sootColor = new Color(0.02f, 0.02f, 0.02f, 0.95f);
        [SerializeField, Min(0f)] private float sootRate = 36f;
        [SerializeField, Min(0.01f)] private float sootSize = 0.34f;

        [Header("Transición")]
        [Tooltip("Segundos en que el humo pasa de normal a negro.")]
        [SerializeField, Min(0f)] private float riseSeconds = 0.6f;
        [Tooltip("Segundos en que el humo negro se aclara hasta volver a ser el normal.")]
        [SerializeField, Min(0f)] private float clearSeconds = 3f;

        private ParticleSystem.MainModule _main;
        private ParticleSystem.EmissionModule _emission;
        private SmokeLevel _level;
        private float _shown = -1f;

        /// <summary>0 es el humo normal y 1, el negro denso.</summary>
        public float Soot => _level?.Value ?? 0f;

        private void Awake() => ResetToNormal();

        /// <summary>Aparece el hollín: el humo se vuelve negro.</summary>
        public void Thicken()
        {
            _level.Thicken();
            enabled = !_level.IsSettled;
        }

        /// <summary>Se despejó: el humo se aclara poco a poco.</summary>
        public void Clear()
        {
            _level.Clear();
            enabled = !_level.IsSettled;
        }

        /// <summary>
        /// Vuelve al humo normal sin transición. También se usa al armar la escena, para que el humo que ya está
        /// en el aire al entrar a la estación nazca con su tamaño.
        /// </summary>
        public void ResetToNormal()
        {
            if (_level == null) Prepare();
            _level.Reset();
            Apply();
            enabled = false;
        }

        private void Update()
        {
            _level.Tick(Time.deltaTime);
            Apply();
            enabled = !_level.IsSettled;
        }

        private void Prepare()
        {
            var particles = GetComponent<ParticleSystem>();
            _main = particles.main;
            _emission = particles.emission;
            _level = new SmokeLevel(riseSeconds, clearSeconds);
        }

        private void Apply()
        {
            float soot = _level.Value;
            if (Mathf.Approximately(soot, _shown)) return;
            _shown = soot;
            _main.startColor = Color.Lerp(normalColor, sootColor, soot);
            _main.startSize = Mathf.Lerp(normalSize, sootSize, soot);
            _emission.rateOverTime = Mathf.Lerp(normalRate, sootRate, soot);
        }
    }
}
