using System;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>
    /// Lo que se vierte al inclinarlo: el bulto sobre el balde, el balde sobre el comedero. Solo trabaja mientras está en
    /// la mano; vierte con la boca hacia abajo y sobre la abertura de uno de sus destinos. Avisa al empezar, mientras
    /// vierte y al dejar de verter; lo que cae y cuánto lo decide la tarea.
    /// </summary>
    [RequireComponent(typeof(ToolItem))]
    public sealed class PourSpout : MonoBehaviour
    {
        [Tooltip("La boca: su eje Y mira hacia afuera del recipiente.")]
        [SerializeField] private Transform mouth;
        [Tooltip("Grados desde la vertical hacia abajo con los que todavía sale.")]
        [SerializeField, Range(10f, 90f)] private float maxFromDown = 60f;
        [SerializeField] private PourTarget[] targets = Array.Empty<PourTarget>();
        [Tooltip("Opcional: el chorro, un cilindro de 2 m de alto que se estira de la boca a la abertura.")]
        [SerializeField] private Transform stream;

        private ToolItem _item;
        private PourTarget _current;

        public event Action<PourSpout, PourTarget> Began;
        public event Action<PourSpout, PourTarget, float> Pouring;
        public event Action<PourSpout> Ended;

        public ToolItem Item => _item != null ? _item : _item = GetComponent<ToolItem>();
        public bool IsPouring => _current != null;

        public float MaxFromDown
        {
            get => maxFromDown;
            set => maxFromDown = Mathf.Clamp(value, 10f, 90f);
        }

        private void Awake()
        {
            Item.Grabbed += OnGrabbed;
            Item.Released += OnReleased;
            if (stream != null) stream.gameObject.SetActive(false);
            enabled = Item.IsHeld;
        }

        private void OnDestroy()
        {
            if (_item == null) return;
            _item.Grabbed -= OnGrabbed;
            _item.Released -= OnReleased;
        }

        private void OnGrabbed(ToolItem item) => enabled = true;

        private void OnReleased(ToolItem item) => enabled = false;

        private void OnDisable() => Stop();

        private void Update()
        {
            PourTarget target = PourGeometry.Tilted(mouth.up, maxFromDown) ? Array.Find(targets, t => t != null && t.Catches(mouth.position)) : null;
            if (target != _current)
            {
                Stop();
                if (target == null) return;
                _current = target;
                if (stream != null) stream.gameObject.SetActive(true);
                Began?.Invoke(this, target);
                // La tarea pudo cerrar el destino o soltar el objeto al empezar.
                if (_current == null) return;
            }
            if (_current == null) return;
            ShowStream();
            Pouring?.Invoke(this, _current, Time.deltaTime);
        }

        /// <summary>
        /// Vierte sin inclinarlo, con la asistencia: los mismos avisos que inclinarlo sobre ese destino, con los segundos
        /// sostenidos. Un destino cerrado no recibe nada. Sin chorro: el objeto sigue en su lugar, lejos de la abertura.
        /// </summary>
        public void Assist(PourTarget target, float seconds)
        {
            if (target == null || !target.IsOpen)
            {
                Stop();
                return;
            }
            if (target != _current)
            {
                Stop();
                _current = target;
                Began?.Invoke(this, target);
                // La tarea pudo cerrar el destino al empezar.
                if (_current == null) return;
            }
            Pouring?.Invoke(this, _current, seconds);
        }

        /// <summary>Deja de verter, si estaba vertiendo.</summary>
        public void Stop()
        {
            if (_current == null) return;
            _current = null;
            if (stream != null) stream.gameObject.SetActive(false);
            Ended?.Invoke(this);
        }

        private void ShowStream()
        {
            if (stream == null) return;
            Vector3 from = mouth.position, to = _current.Landing(from);
            float length = Mathf.Max(0.01f, from.y - to.y);
            stream.SetPositionAndRotation((from + new Vector3(from.x, to.y, from.z)) / 2f, Quaternion.identity);
            Vector3 scale = stream.localScale;
            Vector3 parent = stream.parent != null ? stream.parent.lossyScale : Vector3.one;
            stream.localScale = new Vector3(scale.x, length / 2f / Mathf.Max(parent.y, 1e-4f), scale.z);
        }
    }
}
