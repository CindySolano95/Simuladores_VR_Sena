using System;
using System.Collections.Generic;
using System.Linq;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Modulo.Agro
{
    /// <summary>
    /// Tarea 2 en tres paradas del lote de café. Al borde del lote: los guantes y los tres anillos de zona. En el suelo
    /// suelto: la cinta que se apunta al cafeto, la estaca, el barreno corto, la plántula con su bolsa, la tierra para tapar y
    /// la planilla. En el estante: el barreno sucio, la cinta, el trapo y sus siluetas. La secuencia la juzga
    /// <see cref="PlantingJob"/>; aquí solo se lee la mano y se muestra lo que pasa. Lo que no entró a la maleta en el
    /// alistamiento se repone en una tabla antes del paso que lo pide.
    /// </summary>
    public sealed class PlantingTask : TaskController
    {
        [SerializeField] private AgroParameters parameters;
        [SerializeField] private HintLights hints;
        [Tooltip("Lo que entró a la maleta en el alistamiento.")]
        [SerializeField] private PackedKit packed;

        [Header("Sitios")]
        [Tooltip("El suelo suelto con sus piezas: aparece al elegir la zona correcta, para que nada lo delate antes.")]
        [SerializeField] private GameObject plotSite;
        [Tooltip("El estante con sus piezas: aparece al pasar a guardar.")]
        [SerializeField] private GameObject storeSite;

        [Header("Guantes")]
        [SerializeField] private WearableItem gloves;
        [Tooltip("El kit de salud animal del alistamiento: los guantes de nitrilo van en él.")]
        [SerializeField] private ToolItem glovesSource;
        [Tooltip("Donde esperan los guantes en el suelo suelto si la persona aún no se los puso.")]
        [SerializeField] private Transform glovesPlotHome;
        [SerializeField] private AssistTarget glovesAssist;
        [SerializeField] private Autohand.Hand glovesHand;

        [Header("Zona")]
        [SerializeField] private SafeButton stonyRing;
        [SerializeField] private SafeButton waterloggedRing;
        [SerializeField] private SafeButton looseRing;
        [SerializeField] private TaskSpots plotSpots = new TaskSpots();
        [SerializeField, TextArea] private string stonyWarning;
        [SerializeField, TextArea] private string waterloggedWarning;

        [Header("Cinta y estaca")]
        [SerializeField] private MeasuringTape tape;
        [SerializeField] private ToolItem stake;
        [Tooltip("Junto al punto de siembra, donde termina la cinta.")]
        [SerializeField] private DropZone stakeZone;
        [SerializeField] private AssistTarget tapeAssist;
        [SerializeField, TextArea] private string anchoredNotice;
        [SerializeField, TextArea] private string shortTapeWarning;

        [Header("Barreno")]
        [SerializeField] private ToolItem auger;
        [Tooltip("El barreno del alistamiento.")]
        [SerializeField] private ToolItem augerSource;
        [Tooltip("Punto de siembra: su espacio deja el barreno clavado 2 cm.")]
        [SerializeField] private DropZone hole;
        [SerializeField] private AugerHandle handle;
        [Tooltip("La boca del hoyo, que aparece al terminar de perforar.")]
        [SerializeField] private GameObject holeMark;
        [SerializeField] private AssistTarget drillAssist;
        [SerializeField, TextArea] private string tiltWarning;
        [SerializeField, TextArea] private string shallowWarning;

        [Header("Plántula")]
        [SerializeField] private ToolItem seedling;
        [Tooltip("Las plántulas del alistamiento.")]
        [SerializeField] private ToolItem seedlingSource;
        [SerializeField] private SeedlingBag bag;
        [Tooltip("La plántula en el hoyo.")]
        [SerializeField] private DropZone seedlingZone;
        [Tooltip("El montón de tierra que se toca para tapar el hoyo.")]
        [SerializeField] private TouchTarget cover;
        [SerializeField] private GameObject coverHeap;
        [SerializeField] private GameObject coveredMound;
        [SerializeField] private AssistTarget unbagAssist;
        [SerializeField] private AssistTarget coverAssist;
        [SerializeField, TextArea] private string baggedWarning;

        [Header("Planilla")]
        [SerializeField] private RecordForm form;
        [SerializeField, TextArea] private string recordWarning;

        [Header("Guardado")]
        [SerializeField] private TaskSpots storeSpots = new TaskSpots();
        [Tooltip("La cinta y el barreno del suelo suelto: no se ven en el estante, donde esperan sus copias sucias.")]
        [SerializeField] private GameObject[] plotTools = Array.Empty<GameObject>();
        [SerializeField] private ShelfEntry[] equipment = Array.Empty<ShelfEntry>();
        [SerializeField, TextArea] private string storeNotice;
        [SerializeField, TextArea] private string dirtyWarning;

        [Header("Reposición")]
        [SerializeField] private SupplyTable zoneSupply;
        [SerializeField] private SupplyTable plotSupply;
        [Tooltip("Sitios de trabajo del barreno y la plántula: adonde pasan si se repusieron.")]
        [SerializeField] private Transform augerHome;
        [SerializeField] private Transform seedlingHome;

        [Header("Eventos")]
        [SerializeField] private string glovesEventId;
        [SerializeField] private string zoneEventId;
        [SerializeField] private string tapeEventId;
        [SerializeField] private string depthEventId;
        [SerializeField] private string bagEventId;
        [SerializeField] private string recordEventId;
        [SerializeField] private string storeEventId;
        [SerializeField, TextArea] private string noGlovesWarning;

        private PlantingJob _job;
        private AugerBoring _boring;
        private bool _drilling;
        private Vector3 _plantedTip;
        private Quaternion _plantedRotation;
        private Vector3 _tipLocal;
        private Vector3 _lean;
        private float _tilt;
        private SupplyTable _waitingAt;
        private (ToolItem item, Transform home)[] _offered = Array.Empty<(ToolItem, Transform)>();
        private ToolItem[] _tools = Array.Empty<ToolItem>();
        private Action[] _zoneHandlers = Array.Empty<Action>();

        public PlantingStage Stage => _job?.Stage ?? PlantingStage.Zone;
        public PlantingJob Job => _job;
        public float Depth => _boring?.Depth ?? 0f;

        private PlantingSettings Settings => parameters.planting;

        private void Start()
        {
            if (_job == null) ResetPieces();
        }

        /// <summary>Lo que aparece en su paso empieza oculto: la boca del hoyo, la tierra tapada y la planilla.</summary>
        private void ResetPieces()
        {
            form.gameObject.SetActive(false);
            holeMark.SetActive(false);
            coverHeap.SetActive(true);
            coveredMound.SetActive(false);
            handle.enabled = false;
            SetCoverable(false);
            SetRings(false);
        }

        /// <summary>Los anillos solo se ven mientras se elige la zona y la tarea corre: después no tapan el suelo donde se trabaja.</summary>
        private void ShowRings() => SetRings(IsRunning && Stage == PlantingStage.Zone);

        private void SetRings(bool on)
        {
            foreach (SafeButton ring in new[] { stonyRing, waterloggedRing, looseRing })
                ring.GetComponentInParent<Canvas>(true).gameObject.SetActive(on);
        }

        protected override void OnBegin()
        {
            _job = new PlantingJob(Settings, equipment.Length);
            _boring = new AugerBoring(Settings.depth, Settings.turnDegrees, Settings.maxTilt);
            _boring.Tilted += OnTilted;
            _boring.Reached += OnReached;
            _drilling = false;

            _zoneHandlers = new Action[] { () => OnZone(SoilPlot.Stony), () => OnZone(SoilPlot.Waterlogged), () => OnZone(SoilPlot.Loose) };
            stonyRing.Clicked += _zoneHandlers[0];
            waterloggedRing.Clicked += _zoneHandlers[1];
            looseRing.Clicked += _zoneHandlers[2];
            RunningChanged += ShowRings;

            gloves.Worn += OnGlovesWorn;
            tape.Pulled += OnTapePulled;
            stakeZone.Placed += OnStaked;
            hole.Placed += OnPlanted;
            handle.Turned += OnTurned;
            seedlingZone.Placed += OnSeedlingPlaced;
            bag.Opened += OnUnbagged;
            cover.Touched += OnCovered;
            form.Recorded += OnRecorded;
            foreach (ShelfEntry entry in equipment)
            {
                entry.place.Placed += OnStored;
                if (entry.dirt != null) entry.dirt.Cleaned += OnCleaned;
            }
            _tools = new[] { tape.GetComponent<ToolItem>(), stake, auger, seedling }.Concat(equipment.Select(e => e.item)).ToArray();
            foreach (ToolItem tool in _tools) tool.Grabbed += OnToolGrabbed;
            zoneSupply.Taken += OnSupplyTaken;
            plotSupply.Taken += OnSupplyTaken;
            if (glovesAssist != null) glovesAssist.Completed += OnGlovesAssisted;
            if (tapeAssist != null) tapeAssist.Completed += OnTapeAssisted;
            if (drillAssist != null) drillAssist.Completed += OnDrillAssisted;
            if (unbagAssist != null) unbagAssist.Completed += OnUnbagAssisted;
            if (coverAssist != null) coverAssist.Completed += OnCoverAssisted;

            ResetPieces();
            tape.Show(0f, 0f, false);
            // Ninguna zona del suelo suelto se abre antes de elegirlo: su silueta delataría la respuesta.
            stakeZone.IsOpen = false;
            hole.IsOpen = false;
            seedlingZone.IsOpen = false;
            foreach (ShelfEntry entry in equipment) entry.place.IsOpen = false;
            foreach (GameObject tool in plotTools) tool.SetActive(true);
            auger.gameObject.SetActive(!packed.Lacks(augerSource));
            seedling.gameObject.SetActive(!packed.Lacks(seedlingSource));
            gloves.gameObject.SetActive(!packed.Lacks(glovesSource));
            Offer(zoneSupply, packed.Lacks(glovesSource) ? new[] { (gloves.GetComponent<ToolItem>(), (Transform)null) } : Array.Empty<(ToolItem, Transform)>());
            RefreshAssist();
            ShowRings();
        }

        protected override void OnEnd(bool timeUp)
        {
            stonyRing.Clicked -= _zoneHandlers[0];
            waterloggedRing.Clicked -= _zoneHandlers[1];
            looseRing.Clicked -= _zoneHandlers[2];
            RunningChanged -= ShowRings;
            SetRings(false);
            gloves.Worn -= OnGlovesWorn;
            tape.Pulled -= OnTapePulled;
            stakeZone.Placed -= OnStaked;
            hole.Placed -= OnPlanted;
            handle.Turned -= OnTurned;
            seedlingZone.Placed -= OnSeedlingPlaced;
            bag.Opened -= OnUnbagged;
            cover.Touched -= OnCovered;
            form.Recorded -= OnRecorded;
            foreach (ShelfEntry entry in equipment)
            {
                entry.place.Placed -= OnStored;
                if (entry.dirt != null) entry.dirt.Cleaned -= OnCleaned;
            }
            foreach (ToolItem tool in _tools) tool.Grabbed -= OnToolGrabbed;
            zoneSupply.Taken -= OnSupplyTaken;
            plotSupply.Taken -= OnSupplyTaken;
            if (glovesAssist != null) glovesAssist.Completed -= OnGlovesAssisted;
            if (tapeAssist != null) tapeAssist.Completed -= OnTapeAssisted;
            if (drillAssist != null) drillAssist.Completed -= OnDrillAssisted;
            if (unbagAssist != null) unbagAssist.Completed -= OnUnbagAssisted;
            if (coverAssist != null) coverAssist.Completed -= OnCoverAssisted;
            _boring.Tilted -= OnTilted;
            _boring.Reached -= OnReached;
            EndSupplyWait();
            Conclude();
            handle.enabled = false;
            SetCoverable(false);
            RefreshAssist();
        }

        public override void ShowHint(string eventId) => hints.Show(eventId);

        // ---------- Guantes ----------

        private void OnGlovesWorn()
        {
            Context.ReportProgress();
            Context.CheckStep(0);
            // Tomó una herramienta sin guantes: ponérselos después corrige.
            if (_job.WearGloves()) Context.Complete(glovesEventId);
            RefreshAssist();
        }

        private void OnToolGrabbed(ToolItem item)
        {
            Context.ReportProgress();
            switch (_job.TouchTool())
            {
                case GloveCheck.Worn:
                    Context.Complete(glovesEventId);
                    break;
                case GloveCheck.Missing:
                    Context.Fail(glovesEventId, noGlovesWarning);
                    break;
            }
        }

        // ---------- Zona ----------

        private void OnZone(SoilPlot plot)
        {
            if (Stage != PlantingStage.Zone) return;
            hints.Hide();
            Context.ReportProgress();
            switch (_job.ChooseZone(plot))
            {
                case PlantingMistake.Stony:
                    Context.Fail(zoneEventId, stonyWarning);
                    return;
                case PlantingMistake.Waterlogged:
                    Context.Fail(zoneEventId, waterloggedWarning);
                    return;
            }
            // Elegirla después de una zona no apta corrige la elección.
            Context.Complete(zoneEventId);
            Context.CheckStep(1);
            ShowRings();
            Reveal(plotSite);
            stakeZone.IsOpen = true;
            EndSupplyWait();
            // Los guantes que no se puso lo acompañan al suelo suelto.
            if (!gloves.IsWorn)
            {
                ToolItem item = gloves.GetComponent<ToolItem>();
                item.SetHome(glovesPlotHome);
                if (!item.IsHeld) item.GoHome();
            }
            Context.MoveTo(plotSpots, ArriveAtPlot);
        }

        /// <summary>En el suelo suelto: lo que faltó en la maleta para perforar y sembrar se repone antes de empezar.</summary>
        private void ArriveAtPlot()
        {
            var lacking = new List<(ToolItem, Transform)>();
            if (packed.Lacks(augerSource)) lacking.Add((auger, augerHome));
            if (packed.Lacks(seedlingSource)) lacking.Add((seedling, seedlingHome));
            Offer(plotSupply, lacking);
            RefreshAssist();
        }

        // ---------- Cinta y estaca ----------

        private void OnTapePulled(float seconds)
        {
            if (Stage != PlantingStage.Tape || !IsRunning) return;
            bool anchored = _job.Extend(seconds);
            ShowTape();
            if (!anchored) return;
            hints.Hide();
            Context.ReportProgress();
            Context.Notify(anchoredNotice);
            ToolItem item = tape.GetComponent<ToolItem>();
            item.Drop();
            item.GoHome();
            RefreshAssist();
        }

        private void ShowTape() => tape.Show((float)(_job.TapeMeters / Settings.spacing), (float)_job.TapeMeters, _job.IsTapeAnchored);

        private void OnStaked(DropZone zone, ToolItem item)
        {
            if (Stage != PlantingStage.Tape) return;
            hints.Hide();
            Context.ReportProgress();
            if (_job.DriveStake() == PlantingMistake.ShortTape)
            {
                if (Context.Fail(tapeEventId, shortTapeWarning) == FailOutcome.Warned)
                {
                    stake.GoHome();
                    return;
                }
                _job.Overrule();
                ShowTape();
            }
            else Context.Complete(tapeEventId);
            stake.SetGrabbable(false);
            Context.CheckStep(2);
            hole.IsOpen = true;
            seedlingZone.IsOpen = true;
            RefreshAssist();
        }

        // ---------- Barreno ----------

        private void OnPlanted(DropZone zone, ToolItem item)
        {
            if (Stage != PlantingStage.Drill || _drilling) return;
            hints.Hide();
            Context.ReportProgress();
            auger.SetGrabbable(false);
            _plantedTip = auger.Tip.position;
            _plantedRotation = auger.transform.rotation;
            _tipLocal = auger.transform.InverseTransformPoint(_plantedTip);
            _drilling = true;
            handle.enabled = true;
            RefreshAssist();
        }

        private void OnTurned(float degrees, Vector3 lean)
        {
            // Con el menú abierto la mano puede seguir en el mango: ni perfora ni cuenta como ladearlo.
            if (!_drilling || !IsRunning) return;
            float tilt = AugerBoring.TiltOf(lean.magnitude, Settings.leanDeadZone, Settings.lever - _boring.Depth);
            bool advanced = _boring.Turn(degrees, tilt);
            if (!_drilling) return;
            (_tilt, _lean) = (tilt, lean);
            if (advanced) Context.ReportProgress();
            Pose();
        }

        /// <summary>Ladearlo no es un error del anexo: solo se avisa y se pide volver la mano hacia el barreno.</summary>
        private void OnTilted() => Context.Notify(tiltWarning);

        private void OnReached()
        {
            hints.Hide();
            Context.ReportProgress();
            Context.Complete(depthEventId);
            Context.CheckStep(3);
            StopDrilling();
            _job.Drilled();
            RefreshAssist();
        }

        /// <summary>El barreno sale del hoyo y vuelve a su base; queda la boca del hoyo.</summary>
        private void StopDrilling()
        {
            _drilling = false;
            (_tilt, _lean) = (0f, Vector3.zero);
            handle.enabled = false;
            hole.IsOpen = false;
            auger.SetGrabbable(true);
            auger.GoHome();
            holeMark.SetActive(true);
        }

        /// <summary>El barreno clavado: baja lo perforado, gira lo girado y se ladea hacia donde se corren las manos.</summary>
        private void Pose()
        {
            float tilt = Mathf.Min(_tilt, Settings.maxTilt + 5f) * Mathf.Deg2Rad;
            Vector3 side = _lean.sqrMagnitude > 1e-6f ? _lean.normalized : Vector3.zero;
            Quaternion leaning = Quaternion.FromToRotation(Vector3.up, Vector3.up + side * Mathf.Tan(tilt));
            Quaternion rotation = leaning * Quaternion.AngleAxis(_boring.TurnedDegrees, Vector3.up) * _plantedRotation;
            Vector3 tip = _plantedTip + Vector3.down * _boring.Depth;
            auger.transform.SetPositionAndRotation(tip - rotation * _tipLocal, rotation);
        }

        // ---------- Plántula ----------

        private void OnUnbagged()
        {
            hints.Hide();
            Context.ReportProgress();
            _job.Unbag();
            RefreshAssist();
        }

        private void OnSeedlingPlaced(DropZone zone, ToolItem item)
        {
            if (Stage != PlantingStage.Drill && Stage != PlantingStage.Seedling) return;
            hints.Hide();
            Context.ReportProgress();
            switch (_job.PlaceSeedling())
            {
                case PlantingMistake.Shallow:
                    if (Context.Fail(depthEventId, shallowWarning) == FailOutcome.Warned)
                    {
                        seedling.GoHome();
                        return;
                    }
                    // El hoyo quedó sin la profundidad: se da por abierto y se juzga la bolsa como estaba.
                    bool bagged = _job.IsBagged;
                    _job.Overrule();
                    StopDrilling();
                    if (bagged) Miss(bagEventId);
                    else Context.Complete(bagEventId);
                    break;
                case PlantingMistake.Bagged:
                    if (Context.Fail(bagEventId, baggedWarning) == FailOutcome.Warned)
                    {
                        seedling.GoHome();
                        return;
                    }
                    _job.Overrule();
                    break;
                default:
                    Context.Complete(bagEventId);
                    break;
            }
            if (!bag.IsOpen) bag.Open();
            seedling.SetGrabbable(false);
            SetCoverable(true);
            RefreshAssist();
        }

        private void OnCovered()
        {
            if (Stage != PlantingStage.Cover) return;
            hints.Hide();
            Context.ReportProgress();
            _job.Cover();
            coverHeap.SetActive(false);
            coveredMound.SetActive(true);
            SetCoverable(false);
            Context.CheckStep(4);
            form.gameObject.SetActive(true);
            RefreshAssist();
        }

        /// <summary>El montón solo responde en su paso: la física avisa el toque aunque el componente esté apagado.</summary>
        private void SetCoverable(bool on)
        {
            if (cover.TryGetComponent(out Collider area)) area.enabled = on;
        }

        // ---------- Planilla ----------

        private void OnRecorded()
        {
            if (Stage != PlantingStage.Record) return;
            hints.Hide();
            Context.ReportProgress();
            if (_job.Record(form.IsCorrect) == PlantingMistake.WrongRecord)
            {
                if (Context.Fail(recordEventId, recordWarning) == FailOutcome.Warned) return;
                _job.Overrule();
            }
            else Context.Complete(recordEventId);
            Context.CheckStep(5);
            form.gameObject.SetActive(false);
            foreach (GameObject tool in plotTools) tool.SetActive(false);
            foreach (ShelfEntry entry in equipment) entry.place.IsOpen = true;
            Reveal(storeSite);
            Context.Notify(storeNotice);
            Context.MoveTo(storeSpots, RefreshAssist);
        }

        // ---------- Guardado ----------

        private void OnCleaned(RubSurface surface)
        {
            hints.Hide();
            Context.ReportProgress();
            ShelfEntry entry = Array.Find(equipment, e => e.dirt == surface);
            if (entry?.cleanBorder != null) entry.cleanBorder.SetActive(true);
        }

        private void OnStored(DropZone zone, ToolItem item)
        {
            if (Stage != PlantingStage.Store) return;
            hints.Hide();
            Context.ReportProgress();
            ShelfEntry entry = Array.Find(equipment, e => e.place == zone);
            if (_job.Store(entry.IsClean) == PlantingMistake.Dirty)
            {
                if (Context.Fail(storeEventId, dirtyWarning) == FailOutcome.Warned)
                {
                    item.GoHome();
                    return;
                }
                _job.Overrule();
            }
            item.SetGrabbable(false);
            if (Stage != PlantingStage.Done) return;
            if (!Context.IsResolved(storeEventId)) Context.Complete(storeEventId);
            Context.CheckStep(6);
            Finish();
        }

        // ---------- Reposición ----------

        /// <summary>Si falta algo, lo ofrece en la tabla con un solo aviso y detiene el reloj hasta tomarlo.</summary>
        private void Offer(SupplyTable table, IReadOnlyList<(ToolItem item, Transform home)> lacking)
        {
            EndSupplyWait();
            if (lacking.Count == 0) return;
            _waitingAt = table;
            _offered = lacking.ToArray();
            string names = string.Join(" y ", _offered.Select(o => o.item.DisplayName.ToLowerInvariant()));
            Context.Notify($"No alistaste {names}. Tómalo de la tabla que brilla.");
            Context.WaitForSupply();
            table.Offer(_offered.Select(o => o.item).ToList());
            RefreshAssist();
        }

        private void OnSupplyTaken()
        {
            if (_waitingAt == null) return;
            EndSupplyWait();
            Context.ReportProgress();
        }

        /// <summary>Cierra la espera, se haya tomado todo o no: lo ofrecido pasa a su sitio de trabajo y el reloj vuelve a correr.</summary>
        private void EndSupplyWait()
        {
            if (_waitingAt == null) return;
            _waitingAt.Clear();
            _waitingAt = null;
            foreach ((ToolItem item, Transform home) in _offered.Where(o => o.home != null))
            {
                item.SetHome(home);
                if (!item.IsHeld) item.GoHome();
            }
            _offered = Array.Empty<(ToolItem, Transform)>();
            Context.SupplyTaken();
            RefreshAssist();
        }

        // ---------- Asistencia ----------

        private void OnGlovesAssisted(AssistTarget target)
        {
            target.Restart();
            if (!gloves.IsWorn) gloves.Wear(glovesHand);
        }

        /// <summary>El gesto vale como apuntar la cinta al cafeto hasta que se ancla.</summary>
        private void OnTapeAssisted(AssistTarget target)
        {
            target.Restart();
            if (Stage == PlantingStage.Tape && !_job.IsTapeAnchored) OnTapePulled(Settings.spacing / Settings.tapeSpeed + 1f);
        }

        /// <summary>El gesto vale como girarlo derecho hasta la marca; se gira con una sola mano.</summary>
        private void OnDrillAssisted(AssistTarget target)
        {
            target.Restart();
            if (_drilling) _boring.Finish();
        }

        private void OnUnbagAssisted(AssistTarget target)
        {
            target.Restart();
            bag.Open();
        }

        private void OnCoverAssisted(AssistTarget target)
        {
            target.Restart();
            OnCovered();
        }

        /// <summary>Mientras se espera la reposición, el rayo solo escoge lo de la tabla: los gestos esperan.</summary>
        private void RefreshAssist()
        {
            if (_job == null) return;
            bool supplying = _waitingAt != null;
            PlantingStage stage = _job.Stage;
            if (glovesAssist != null) glovesAssist.enabled = !supplying && !gloves.IsWorn && gloves.gameObject.activeInHierarchy;
            if (tapeAssist != null) tapeAssist.enabled = !supplying && stage == PlantingStage.Tape && !_job.IsTapeAnchored;
            if (drillAssist != null) drillAssist.enabled = _drilling;
            if (unbagAssist != null) unbagAssist.enabled = !supplying && !bag.IsOpen && (stage == PlantingStage.Drill || stage == PlantingStage.Seedling);
            if (coverAssist != null) coverAssist.enabled = stage == PlantingStage.Cover;
        }

        // ---------- Cierre ----------

        /// <summary>Lo que quedó pendiente al terminar es definitivo. Los guantes cuentan si se los puso, aunque no tomara herramientas.</summary>
        private void Conclude()
        {
            if (_job == null) return;
            if (!Context.IsResolved(glovesEventId))
            {
                if (_job.GlovesWorn) Context.Complete(glovesEventId);
                else Miss(glovesEventId);
            }
            foreach (string eventId in new[] { zoneEventId, tapeEventId, depthEventId, bagEventId, recordEventId, storeEventId })
                Miss(eventId);
        }

        private void Miss(string eventId)
        {
            if (Context.IsResolved(eventId)) return;
            if (Context.Fail(eventId, null) == FailOutcome.Warned) Context.Fail(eventId, null);
        }
    }
}
