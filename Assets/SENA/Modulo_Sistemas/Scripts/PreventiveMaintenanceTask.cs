using System;
using System.Collections;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Sena.Modulo.Sistemas
{
    /// <summary>Tarea 3: superficie segura, limpieza, tornillos, memoria RAM, una falla al azar y etiquetado.</summary>
    public sealed class PreventiveMaintenanceTask : TaskController
    {
        private const string ChooseSurface = "SIS.T3.E01";
        private const string CleanCase = "SIS.T3.E02";
        private const string ScrewOrder = "SIS.T3.E03";
        private const string KeepVertical = "SIS.T3.E04";
        private const string ExtractMemory = "SIS.T3.E05";
        private const string ReinstallMemory = "SIS.T3.E06";
        private const string SolveAnomaly = "SIS.T3.E07";
        private const string LabelParts = "SIS.T3.E08";

        [Header("Superficie")]
        [SerializeField] private Transform computer;
        [SerializeField] private Transform matSpot;
        [SerializeField] private SafeButton matButton;
        [SerializeField] private SafeButton metalButton;

        [Header("Carcasa")]
        [SerializeField] private GameObject caseContent;
        [SerializeField] private RubSurface dust;
        [SerializeField] private HoldTarget[] screws;
        [SerializeField] private GameObject[] storedScrews;
        [SerializeField] private Transform cover;
        [SerializeField] private Transform coverRest;
        [SerializeField] private Highlighter brushHighlight;
        [SerializeField] private Highlighter screwdriverHighlight;

        [Header("Memoria RAM")]
        [SerializeField] private ToolItem memory;
        [SerializeField] private Highlighter memoryHighlight;
        [SerializeField] private TouchTarget memoryMark;
        [SerializeField] private Transform memoryRaised;
        [SerializeField] private DropZone memorySocket;

        [Header("Falla y cierre")]
        [SerializeField] private HardwareAnomaly[] anomalies;
        [SerializeField] private GameObject closingRoot;
        [SerializeField] private SafeButton labelButton;
        [SerializeField] private GameObject label;
        [SerializeField] private SafeButton finishButton;

        private int _nextScrew;
        private bool _memoryFree;
        private bool _memoryOut;

        public HardwareAnomaly ActiveAnomaly { get; private set; }

        protected override void OnBegin()
        {
            ShowSurfaces(true);
            matButton.Clicked += OnMatChosen;
            metalButton.Clicked += OnMetalChosen;
            dust.Cleaned += OnDustCleaned;
            foreach (HoldTarget screw in screws)
            {
                screw.Gate = CanUnscrew;
                screw.Completed += OnScrewRemoved;
                screw.Tilted += OnTilted;
            }
            memoryMark.Touched += OnMarkTouched;
            memory.Grabbed += OnMemoryGrabbed;
            memorySocket.Placed += OnMemoryPlaced;
            foreach (HardwareAnomaly anomaly in anomalies)
            {
                anomaly.Pointed += OnPointed;
                anomaly.Solved += OnAnomalySolved;
            }
            labelButton.Clicked += OnLabelPressed;
            finishButton.Clicked += OnFinishPressed;
        }

        protected override void OnEnd(bool timeUp)
        {
            matButton.Clicked -= OnMatChosen;
            metalButton.Clicked -= OnMetalChosen;
            dust.Cleaned -= OnDustCleaned;
            foreach (HoldTarget screw in screws)
            {
                screw.Gate = null;
                screw.Completed -= OnScrewRemoved;
                screw.Tilted -= OnTilted;
            }
            memoryMark.Touched -= OnMarkTouched;
            memory.Grabbed -= OnMemoryGrabbed;
            memorySocket.Placed -= OnMemoryPlaced;
            foreach (HardwareAnomaly anomaly in anomalies)
            {
                anomaly.Pointed -= OnPointed;
                anomaly.Solved -= OnAnomalySolved;
            }
            labelButton.Clicked -= OnLabelPressed;
            finishButton.Clicked -= OnFinishPressed;
        }

        private void Start()
        {
            int chosen = Random.Range(0, anomalies.Length);
            for (int i = 0; i < anomalies.Length; i++) anomalies[i].Prepare(i == chosen);
            ActiveAnomaly = anomalies[chosen];
            // Las opciones aparecen al comenzar: antes taparían el panel de instrucciones.
            ShowSurfaces(false);
            ShowComponents(false);
            caseContent.SetActive(false);
            closingRoot.SetActive(false);
            label.SetActive(false);
            foreach (GameObject screw in storedScrews) screw.SetActive(false);
            SetMemoryActive(false);
            memorySocket.IsOpen = false;
        }

        public override void ShowHint(string eventId)
        {
            if (eventId == CleanCase) brushHighlight.Show(true);
            else if (eventId == ScrewOrder || eventId == KeepVertical) screwdriverHighlight.Show(true);
        }

        private void OnMetalChosen() =>
            Context.Fail(ChooseSurface, "El metal conduce electricidad. Busca una superficie protegida.");

        private void OnMatChosen()
        {
            Context.Complete(ChooseSurface);
            ShowSurfaces(false);
            StartCoroutine(MoveTo(computer, matSpot, 1f, () =>
            {
                caseContent.SetActive(true);
                memory.SetHome(memory.transform);
            }));
        }

        private void ShowSurfaces(bool visible)
        {
            matButton.gameObject.SetActive(visible);
            metalButton.gameObject.SetActive(visible);
        }

        private void OnDustCleaned(RubSurface surface)
        {
            brushHighlight.Show(false);
            Context.Complete(CleanCase);
        }

        /// <summary>Revisa limpieza y orden al apoyar el destornillador en un tornillo.</summary>
        private bool CanUnscrew(HoldTarget screw)
        {
            if (!Context.IsResolved(CleanCase) && Context.Fail(CleanCase,
                "El polvo externo puede contaminar los componentes internos al abrir el equipo.") == FailOutcome.Warned) return false;

            bool inOrder = Array.IndexOf(screws, screw) == _nextScrew;
            return inOrder || Context.IsResolved(ScrewOrder) ||
                   Context.Fail(ScrewOrder, "Sigue el orden de los números.") != FailOutcome.Warned;
        }

        private void OnTilted(HoldTarget screw)
        {
            FailOutcome outcome = Context.Fail(KeepVertical,
                "¡Atención! Mantén el destornillador en posición vertical para no dañar la cabeza del tornillo.");
            if (outcome == FailOutcome.Warned) return;
            foreach (HoldTarget item in screws) item.RequireVertical = false;
        }

        private void OnScrewRemoved(HoldTarget screw)
        {
            Context.ReportProgress();
            screwdriverHighlight.Show(false);
            screw.gameObject.SetActive(false);
            storedScrews[Array.IndexOf(screws, screw)].SetActive(true);
            _nextScrew = Array.FindIndex(screws, s => !s.IsComplete);
            if (_nextScrew >= 0) return;

            Context.Complete(ScrewOrder);
            Context.Complete(KeepVertical);
            caseContent.SetActive(false);
            StartCoroutine(MoveTo(cover, coverRest, 1.2f, () =>
            {
                SetMemoryActive(true);
                ShowComponents(true);
                Context.Notify("Toca la marca amarilla para liberar la memoria RAM.");
            }));
        }

        /// <summary>Con la tapa puesta no se ve nada del interior.</summary>
        private void ShowComponents(bool value)
        {
            foreach (HardwareAnomaly anomaly in anomalies) anomaly.gameObject.SetActive(value);
        }

        private void SetMemoryActive(bool value)
        {
            memory.SetGrabbable(value);
            memoryMark.gameObject.SetActive(value);
        }

        private void OnMarkTouched()
        {
            if (_memoryFree) return;
            FreeMemory();
            Context.Complete(ExtractMemory);
            Context.Notify("Toma la memoria RAM que quedó sobre el equipo.");
        }

        private void FreeMemory()
        {
            _memoryFree = true;
            memoryMark.gameObject.SetActive(false);
            memory.SetHome(memoryRaised);
            if (!memory.IsHeld) memory.GoHome();
            memoryHighlight.Show(true);
        }

        private void OnMemoryGrabbed(ToolItem item)
        {
            if (!_memoryFree)
            {
                if (Context.Fail(ExtractMemory, "Primero toca la marca de color para liberar la memoria.") == FailOutcome.Warned)
                {
                    StartCoroutine(PutBack(item));
                    return;
                }
                FreeMemory();
            }
            if (_memoryOut) return;
            _memoryOut = true;
            memorySocket.IsOpen = true;
            Context.ReportProgress();
            Context.Notify("Revísala y suéltala sobre el equipo para reinstalarla.");
        }

        private static IEnumerator PutBack(ToolItem item)
        {
            yield return new WaitForSeconds(0.2f);
            item.Drop();
            item.GoHome();
        }

        private void OnMemoryPlaced(DropZone zone, ToolItem item)
        {
            memoryHighlight.Show(false);
            Context.Complete(ReinstallMemory);
            foreach (HardwareAnomaly anomaly in anomalies) anomaly.SetPointable(true);
            Context.Notify("Observa los componentes. Señala el que tenga un problema.");
        }

        private void OnPointed(HardwareAnomaly anomaly)
        {
            if (anomaly != ActiveAnomaly &&
                Context.Fail(SolveAnomaly, "Ese componente se ve bien. Observa de nuevo.") == FailOutcome.Warned) return;
            foreach (HardwareAnomaly item in anomalies) item.SetPointable(false);
            Context.ReportProgress();
            Context.Notify(ActiveAnomaly.RepairInstruction);
            ActiveAnomaly.BeginRepair();
        }

        private void OnAnomalySolved()
        {
            Context.Complete(SolveAnomaly);
            closingRoot.SetActive(true);
            Context.Notify("Antes de terminar, identifica las partes que retiraste.");
        }

        private void OnLabelPressed()
        {
            label.SetActive(true);
            labelButton.Interactable = false;
            Context.Complete(LabelParts);
        }

        private void OnFinishPressed()
        {
            if (!Context.IsResolved(LabelParts) &&
                Context.Fail(LabelParts, "Falta etiquetar las partes.") == FailOutcome.Warned) return;
            Finish();
        }

        private static IEnumerator MoveTo(Transform item, Transform target, float seconds, Action done)
        {
            Vector3 fromPosition = item.position;
            Quaternion fromRotation = item.rotation;
            for (float time = 0f; time < seconds; time += Time.deltaTime)
            {
                float t = Mathf.SmoothStep(0f, 1f, time / seconds);
                Vector3 arc = Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.2f);
                item.SetPositionAndRotation(Vector3.Lerp(fromPosition, target.position, t) + arc, Quaternion.Slerp(fromRotation, target.rotation, t));
                yield return null;
            }
            item.SetPositionAndRotation(target.position, target.rotation);
            done();
        }
    }
}
