using System;
using System.Collections;
using Sena.Core;
using Sena.Runtime;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Sena.Interaction
{
    /// <summary>
    /// Mediciones de duración fija. Una de las dos primeras presenta una falla al azar que debe descartarse;
    /// la tarea termina al guardar las mediciones estables requeridas.
    /// </summary>
    public sealed class CaptureTask : TaskController
    {
        private enum Fault { Jumps, Outage, Interference }

        [SerializeField] private SignalGraph graph;
        [SerializeField] private TextMeshProUGUI status;
        [SerializeField] private TextMeshProUGUI counter;
        [SerializeField] private SafeButton startButton;
        [SerializeField] private SafeButton pauseButton;
        [SerializeField] private SafeButton saveButton;
        [SerializeField] private string anomalyEventId;
        [SerializeField] private string[] validEventIds = Array.Empty<string>();
        [SerializeField, Min(1f)] private float duration = 10f;
        [SerializeField] private Vector2 faultWindow = new Vector2(2f, 5f);
        [SerializeField, TextArea] private string saveWarning;

        private Coroutine _capture;
        private Fault _fault;
        private float _faultAt;
        private int _faultyRun;
        private int _run;
        private int _saved;
        private bool _faultVisible;

        /// <summary>Indica si la medición en pantalla muestra una falla.</summary>
        public bool FaultVisible => _faultVisible;

        protected override void OnBegin()
        {
            _fault = (Fault)Random.Range(0, 3);
            _faultAt = Random.Range(faultWindow.x, faultWindow.y);
            _faultyRun = Random.Range(0, 2);
            startButton.Clicked += StartCapture;
            pauseButton.Clicked += Pause;
            saveButton.Clicked += Save;
            graph.Clear();
            ShowCounter();
            SetButtons(start: true, pause: false, save: false);
            status.text = "Listo para iniciar";
        }

        protected override void OnEnd(bool timeUp)
        {
            startButton.Clicked -= StartCapture;
            pauseButton.Clicked -= Pause;
            saveButton.Clicked -= Save;
            SetButtons(false, false, false);
        }

        private bool IsFaultyRun => _run == _faultyRun && !Context.IsResolved(anomalyEventId);

        private void StartCapture()
        {
            DiscardIfFaulty();
            _faultVisible = false;
            graph.Clear();
            SetButtons(start: false, pause: true, save: false);
            _capture = StartCoroutine(Capture());
        }

        private IEnumerator Capture()
        {
            bool faulty = IsFaultyRun;
            float interval = duration / graph.Count;
            for (int i = 0; i < graph.Count; i++)
            {
                yield return Wait(interval);
                float time = (i + 1) * interval;
                _faultVisible |= faulty && time >= _faultAt;
                float value = Sample(i, _faultVisible);
                graph.Set(i, value);
                status.SetText("Midiendo: {0} s   Velocidad: {1} Mbps", Mathf.CeilToInt(duration - time), Mathf.RoundToInt(value * 120f));
            }
            _capture = null;
            status.text = "Medición terminada. ¿La guardas o la repites?";
            SetButtons(start: true, pause: false, save: true);
        }

        private float Sample(int index, bool faulty)
        {
            float stable = Random.Range(0.76f, 0.82f);
            if (!faulty) return stable;
            switch (_fault)
            {
                case Fault.Outage: return 0.02f;
                case Fault.Interference: return Random.Range(0.1f, 0.95f);
                default: return index % 4 < 2 ? 0.2f : stable;
            }
        }

        private void Pause()
        {
            if (_capture == null) return;
            StopCoroutine(_capture);
            _capture = null;
            DiscardIfFaulty();
            _faultVisible = false;
            status.text = "Medición en pausa. Vuelve a iniciar.";
            SetButtons(start: true, pause: false, save: false);
        }

        /// <summary>Repetir o pausar una medición con falla es la respuesta esperada.</summary>
        private void DiscardIfFaulty()
        {
            if (_faultVisible) Context.Complete(anomalyEventId);
        }

        private void Save()
        {
            if (_faultVisible)
            {
                if (Context.Fail(anomalyEventId, saveWarning) != FailOutcome.Definitive) return;
                _faultVisible = false;
                status.text = "La medición no era estable. Inicia otra.";
                SetButtons(start: true, pause: false, save: false);
                return;
            }

            Context.Complete(validEventIds[_saved]);
            _saved++;
            _run++;
            ShowCounter();
            if (_saved >= validEventIds.Length)
            {
                status.text = "Mediciones guardadas";
                Finish();
                return;
            }
            status.text = "Medición guardada. Inicia la siguiente.";
            SetButtons(start: true, pause: false, save: false);
        }

        private void ShowCounter() => counter.SetText("Pruebas válidas: {0} de {1}", _saved, validEventIds.Length);

        private void SetButtons(bool start, bool pause, bool save)
        {
            startButton.Interactable = start;
            pauseButton.Interactable = pause;
            saveButton.Interactable = save;
        }
    }
}
