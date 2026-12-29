using System;
using System.Globalization;
using Sena.Interaction;
using TMPro;
using UnityEngine;

namespace Sena.Modulo.Agro
{
    /// <summary>
    /// El termómetro en la base de la cola: con la punta en la silueta y quieto, marca a los segundos de la lectura. Moverlo
    /// después de empezar reinicia la espera y avisa; llegar moviéndose no cuenta como moverlo. Solo trabaja mientras la tarea
    /// lo pide y el termómetro está en la mano.
    /// </summary>
    public sealed class ThermometerProbe : MonoBehaviour
    {
        // La parte de la lectura que debe llevar quieto para que moverlo cuente como moverlo y no como llegar.
        private const float SettledShare = 0.1f;

        [SerializeField] private ToolItem item;
        [Tooltip("La base de la cola: donde debe quedar la punta.")]
        [SerializeField] private Transform target;
        [SerializeField] private AgroParameters parameters;
        [Tooltip("Opcional: la lectura junto a la silueta. Se ve solo mientras mide y al quedar fija.")]
        [SerializeField] private TMP_Text display;
        [SerializeField] private string measuringText = "Midiendo… {0:0} %";
        [SerializeField] private string fixedText = "{0} °C";

        private ProbeReading _reading;
        private Vector3 _lastTip;

        /// <summary>Se movió después de empezar a medir: la lectura empieza de nuevo.</summary>
        public event Action Moved;
        public event Action Fixed;

        public bool IsFixed => _reading?.Phase == ProbePhase.Fixed;

        private CalfSettings Settings => parameters.calves;

        private void Awake()
        {
            if (_reading == null) enabled = false;
        }

        /// <summary>Lectura nueva, sin mostrar nada hasta que la punta llegue.</summary>
        public void Restart()
        {
            if (_reading != null)
            {
                _reading.Touched -= OnTouched;
                _reading.Fixed -= OnFixed;
            }
            _reading = new ProbeReading(Settings.measureSeconds);
            _reading.Touched += OnTouched;
            _reading.Fixed += OnFixed;
            Show(null);
        }

        /// <summary>Mide mientras el termómetro esté en la mano; al soltarlo la lectura sin terminar se pierde.</summary>
        public void Listen(bool on)
        {
            if (_reading == null || IsFixed) on = false;
            if (on && !enabled) _lastTip = item.Tip.position;
            enabled = on;
            if (!on && _reading != null && !IsFixed) _reading.Tick(0f, ProbeContact.Outside);
            if (!on && !IsFixed) Show(null);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 tip = item.Tip.position;
            float speed = Vector3.Distance(tip, _lastTip) / dt;
            _lastTip = tip;
            ProbeContact contact = ThermometerContact.Classify(Vector3.Distance(tip, target.position), Settings.tipRadius, speed, Settings.steadySpeed);
            // Llegar a la silueta en movimiento no es moverlo: todavía no empezaba a medir.
            if (contact == ProbeContact.Touching && _reading.Progress < SettledShare) contact = ProbeContact.Outside;
            _reading.Tick(dt, contact);
            if (IsFixed) return;
            Show(_reading.Phase == ProbePhase.Stabilizing ? string.Format(CultureInfo.InvariantCulture, measuringText, _reading.Progress * 100f) : null);
        }

        /// <summary>Lo que hace el gesto de la asistencia: la lectura queda fija.</summary>
        public void Complete()
        {
            if (_reading == null || IsFixed) return;
            _reading.Tick(Settings.measureSeconds + 1f, ProbeContact.Clear);
        }

        private void OnTouched() => Moved?.Invoke();

        private void OnFixed()
        {
            enabled = false;
            Show(string.Format(fixedText, Settings.temperature.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',')));
            Fixed?.Invoke();
        }

        private void Show(string text)
        {
            if (display == null) return;
            Transform root = display.canvas != null ? display.canvas.transform : display.transform;
            root.gameObject.SetActive(text != null);
            if (text != null) display.text = text;
        }
    }
}
