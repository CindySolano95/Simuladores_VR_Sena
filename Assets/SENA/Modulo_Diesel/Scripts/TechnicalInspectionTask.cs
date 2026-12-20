using System;
using System.Collections;
using Autohand;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>
    /// Tarea 2: revisar conexiones, elegir la zona segura, medir la presión de combustible sin fugas,
    /// registrarla y guardar el manómetro. Cada paso habilita el siguiente.
    /// </summary>
    public sealed class TechnicalInspectionTask : TaskController
    {
        private const float ReviewedMarkSeconds = 1f;
        private const string Inspect = "MOT.T2.E01";
        private const string ChooseZone = "MOT.T2.E02";
        private const string Protect = "MOT.T2.E03";
        private const string Couple = "MOT.T2.E04";
        private const string FixLeak = "MOT.T2.E05";
        private const string Connect = "MOT.T2.E06";
        private const string Record = "MOT.T2.E07";
        private const string Store = "MOT.T2.E08";

        [SerializeField] private DieselParameters parameters;
        [SerializeField] private HintLights hints;
        [Tooltip("Manos que trabajan sobre el riel y la perilla del manómetro.")]
        [SerializeField] private Hand[] hands = Array.Empty<Hand>();

        [Header("Revisión y zona de trabajo")]
        [SerializeField] private InspectionPoint[] points = Array.Empty<InspectionPoint>();
        [SerializeField] private GameObject zonesRoot;
        [SerializeField] private WorkZone[] zones = Array.Empty<WorkZone>();

        [Header("Medición")]
        [SerializeField] private WearableItem[] protection = Array.Empty<WearableItem>();
        [SerializeField] private ToolItem cap;
        [Tooltip("Lugar donde queda el tapón después de retirarlo.")]
        [SerializeField] private Transform capRest;
        [SerializeField] private ToolItem gauge;
        [SerializeField] private DropZone coupling;
        [SerializeField] private TwistRing thread;
        [Tooltip("Su colisionador es más grande que lo que se ve: no debe frenar la mano.")]
        [SerializeField] private Transform engine;
        [SerializeField] private GameObject leak;
        [SerializeField] private ToolItem connector;
        [SerializeField] private DropZone scannerPort;
        [SerializeField] private ScannerScreen scanner;

        [Header("Registro y orden")]
        [SerializeField] private RecordForm form;
        [SerializeField] private DropZone shelf;
        [SerializeField] private Highlighter shelfHighlight;
        [SerializeField, TextArea] private string storeInstruction;
        [SerializeField] private SafeButton finishButton;

        private bool IsProtected => Array.TrueForAll(protection, p => p.IsWorn);

        private void Start()
        {
            zonesRoot.SetActive(false);
            leak.SetActive(false);
            thread.gameObject.SetActive(false);
            form.gameObject.SetActive(false);
            finishButton.gameObject.SetActive(false);
            coupling.IsOpen = scannerPort.IsOpen = shelf.IsOpen = false;
            scanner.ShowWaiting();
        }

        protected override void OnBegin()
        {
            LetHandsReachRail(true);
            thread.RequiredDegrees = parameters.inspection.threadDegrees;
            cap.SetGrabbable(false);
            gauge.SetGrabbable(false);
            connector.SetGrabbable(false);
            foreach (InspectionPoint point in points) point.Checked += OnPointChecked;
            foreach (WorkZone zone in zones) zone.Reached += OnZoneReached;
            foreach (WearableItem item in protection) item.Worn += OnWorn;
            cap.Grabbed += OnCapGrabbed;
            gauge.Grabbed += OnGaugeGrabbed;
            coupling.Placed += OnCoupled;
            thread.Completed += OnTightened;
            scannerPort.Placed += OnConnected;
            form.Recorded += OnRecorded;
            shelf.Placed += OnStored;
            finishButton.Clicked += OnFinishPressed;
        }

        protected override void OnEnd(bool timeUp)
        {
            LetHandsReachRail(false);
            LetHandsReachThread(false);
            foreach (InspectionPoint point in points) point.Checked -= OnPointChecked;
            foreach (WorkZone zone in zones) zone.Reached -= OnZoneReached;
            foreach (WearableItem item in protection) item.Worn -= OnWorn;
            cap.Grabbed -= OnCapGrabbed;
            gauge.Grabbed -= OnGaugeGrabbed;
            coupling.Placed -= OnCoupled;
            thread.Completed -= OnTightened;
            scannerPort.Placed -= OnConnected;
            form.Recorded -= OnRecorded;
            shelf.Placed -= OnStored;
            finishButton.Clicked -= OnFinishPressed;
        }

        public override void ShowHint(string eventId) => hints.Show(eventId);

        /// <summary>El tapón está justo detrás de la marca del riel; que la mano lo atraviese no impide tomarlo.</summary>
        private void LetHandsReachRail(bool reach) => Clearance.Set(hands, new Component[] { engine, cap }, reach);

        private void LetHandsReachThread(bool reach) => Clearance.Set(hands, new[] { gauge }, reach);

        private void Advance()
        {
            hints.Hide();
            Context.ReportProgress();
        }

        // ---------- Revisión y zona ----------

        private void OnPointChecked()
        {
            Advance();
            if (!Array.TrueForAll(points, p => p.IsChecked)) return;
            Context.Complete(Inspect);
            StartCoroutine(ShowZonesAfterReview());
        }

        /// <summary>Se alcanza a ver el último «Revisado»; luego las marcas se retiran para no tapar las zonas, que están en el mismo riel.</summary>
        private IEnumerator ShowZonesAfterReview()
        {
            yield return Wait(ReviewedMarkSeconds);
            foreach (InspectionPoint point in points) point.gameObject.SetActive(false);
            zonesRoot.SetActive(true);
        }

        private void OnZoneReached(WorkZone zone)
        {
            if (Context.IsResolved(ChooseZone)) return;
            if (!zone.IsSafe)
            {
                Context.Fail(ChooseZone, zone.Warning);
                return;
            }
            Advance();
            Context.Complete(ChooseZone);
            zonesRoot.SetActive(false);
            zone.ShowGlow(true);
            cap.SetGrabbable(true);
            gauge.SetGrabbable(true);
        }

        // ---------- Medición ----------

        private void OnWorn()
        {
            Advance();
            if (IsProtected) Context.Complete(Protect);
        }

        /// <summary>El primer intento sin protección devuelve el objeto; el segundo queda registrado y se puede seguir.</summary>
        private bool CanHandleFuel(ToolItem item)
        {
            if (IsProtected || Context.IsResolved(Protect)) return true;
            FailOutcome outcome = Context.Fail(Protect, "Ponte los guantes y las gafas antes de tocar el sistema de combustible.");
            if (outcome != FailOutcome.Warned) return true;
            StartCoroutine(TakeBack(item));
            return false;
        }

        /// <summary>Espera a que la mano termine de tomarlo: soltarlo dentro del mismo aviso deja a medias el agarre.</summary>
        private static IEnumerator TakeBack(ToolItem item)
        {
            yield return null;
            item.Drop();
            item.GoHome();
        }

        private void OnCapGrabbed(ToolItem item)
        {
            if (!CanHandleFuel(item)) return;
            Advance();
            item.SetHome(capRest);
            coupling.IsOpen = true;
        }

        private void OnGaugeGrabbed(ToolItem item)
        {
            if (Context.IsResolved(Record) || CanHandleFuel(item)) hints.Hide();
        }

        private void OnCoupled(DropZone zone, ToolItem item)
        {
            Advance();
            item.SetGrabbable(false);
            LetHandsReachThread(true);
            thread.gameObject.SetActive(true);
            Context.Notify("Agarra la perilla amarilla y gírala hacia la derecha para que no gotee.");
            connector.SetGrabbable(true);
            scannerPort.IsOpen = true;
        }

        private void OnTightened()
        {
            Advance();
            leak.SetActive(false);
            Context.Complete(Couple);
            Context.Complete(FixLeak);
        }

        private void OnConnected(DropZone zone, ToolItem item)
        {
            if (!thread.IsComplete && !Context.IsResolved(Couple))
            {
                leak.SetActive(true);
                Context.Fail(FixLeak, null);
                FailOutcome outcome = Context.Fail(Couple,
                    "Se observa goteo de combustible; esto altera la presión y genera riesgo de incendio. Gira la perilla amarilla.");
                if (outcome == FailOutcome.Warned)
                {
                    StartCoroutine(TakeBack(item));
                    return;
                }
                leak.SetActive(false);
            }
            Advance();
            item.SetGrabbable(false);
            Context.Complete(Connect);
            StartCoroutine(Stabilize());
        }

        private IEnumerator Stabilize()
        {
            scanner.ShowStabilizing();
            yield return Wait(parameters.inspection.stabilizeSeconds);
            scanner.ShowReading(parameters.inspection.pressurePsi);
            Context.ReportProgress();
            form.gameObject.SetActive(true);
        }

        // ---------- Registro y orden ----------

        private void OnRecorded()
        {
            if (form.IsCorrect) Context.Complete(Record);
            else if (Context.Fail(Record, "Compara la planilla con la pantalla del escáner y el componente que mediste.") == FailOutcome.Warned) return;
            form.gameObject.SetActive(false);
            Advance();
            thread.gameObject.SetActive(false);
            LetHandsReachThread(false);
            gauge.SetGrabbable(true);
            shelf.IsOpen = true;
            finishButton.gameObject.SetActive(true);
            ShowWhereToStore();
        }

        /// <summary>Solo queda iluminado lo que sigue: el manómetro y el estante donde se guarda.</summary>
        private void ShowWhereToStore()
        {
            foreach (WorkZone zone in zones) zone.ShowGlow(false);
            hints.Show(Store);
            shelfHighlight.Show(true);
            Context.Notify(storeInstruction);
        }

        private void OnStored(DropZone zone, ToolItem item)
        {
            shelfHighlight.Show(false);
            Context.Complete(Store);
            Finish();
        }

        private void OnFinishPressed()
        {
            if (Context.Fail(Store, storeInstruction) != FailOutcome.Warned) Finish();
        }
    }
}
