using System;
using System.Collections.Generic;
using System.Linq;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>En qué parte de la muestra de agua va la persona.</summary>
    public enum WaterStage { Bank, Gear, Fill, Measure, Record, Store, Done }

    /// <summary>
    /// Tarea 2: elegir la orilla segura, ponerse los guantes, llenar el frasco contra la corriente y taparlo bajo el agua,
    /// medir la temperatura con la sonda dentro del frasco, registrar y guardar el frasco en la nevera.
    /// Lo que faltó en la maleta aparece en la mesa de reposición en el paso que lo necesita, con el reloj detenido
    /// hasta tomarlo. Solo mira el frasco y la sonda cuadro a cuadro, y solo mientras se usan.
    /// </summary>
    public sealed class WaterSampleTask : TaskController
    {
        [SerializeField] private AmbientalParameters parameters;
        [SerializeField] private FieldKitRecord record;
        [SerializeField] private HintLights hints;

        [Header("Orilla")]
        [Tooltip("Los tres anillos. Solo el de la zona plana deja seguir.")]
        [SerializeField] private SafeButton[] banks = Array.Empty<SafeButton>();
        [SerializeField] private SafeButton safeBank;
        [SerializeField] private string bankEventId;
        [SerializeField, TextArea] private string wrongBankWarning;
        [Tooltip("Junto al agua: adonde se va al elegir la orilla segura.")]
        [SerializeField] private TaskSpots waterSpots = new TaskSpots();
        [Tooltip("Las tablas y el kit junto al agua: aparecen al elegir la orilla segura.")]
        [SerializeField] private GameObject waterSite;

        [Header("Guantes y frasco")]
        [SerializeField] private WearableItem gloves;
        [SerializeField] private SampleBottle bottle;
        [Tooltip("Superficie del agua: su altura en el mundo decide qué está sumergido.")]
        [SerializeField] private Transform waterSurface;
        [Tooltip("De dónde viene el agua. Su eje Z apunta río arriba.")]
        [SerializeField] private Transform upstream;
        [SerializeField] private string glovesEventId;
        [SerializeField] private string fillEventId;
        [SerializeField] private string bubblesEventId;
        [SerializeField, TextArea] private string noGlovesWarning;
        [SerializeField, TextArea] private string wrongEntryWarning;
        [SerializeField, TextArea] private string bubblesWarning;

        [Header("Temperatura")]
        [Tooltip("Soporte donde se deja el frasco para meter la sonda.")]
        [SerializeField] private DropZone stand;
        [SerializeField] private ToolItem probe;
        [Tooltip("La sonda y su cable: solo se ven con el multiparámetro a la mano.")]
        [SerializeField] private GameObject[] probeKit = Array.Empty<GameObject>();
        [SerializeField] private ProbeScreen screen;
        [SerializeField] private string probeEventId;
        [SerializeField, TextArea] private string touchWarning;

        [Header("Guía de la medición")]
        [Tooltip("Se encienden de a una, en el orden de la medición. Son luces de guía: no cuentan como pista.")]
        [SerializeField] private Highlighter standGlow;
        [SerializeField] private Highlighter probeGlow;
        [SerializeField] private Highlighter bottleGlow;

        [Header("Registro y guardado")]
        [SerializeField] private RecordForm form;
        [SerializeField] private string recordEventId;
        [SerializeField, TextArea] private string recordWarning;
        [SerializeField] private DropZone cooler;
        [Tooltip("La tapa de la nevera: se abre cuando toca guardar el frasco y se cierra al guardarlo.")]
        [SerializeField] private HingedLid coolerLid;
        [Tooltip("Opcional: suena con la luz de la nevera si el frasco se suelta en otra parte.")]
        [SerializeField] private AudioSource coolerChime;
        [SerializeField] private Highlighter coolerGlow;
        [SerializeField] private string storeEventId;

        [Header("Reposición")]
        [SerializeField] private SupplyTable supply;
        [Tooltip("El objeto de la mesa de reposición que cubre cada elemento. Los de planillas y esfero solo existen ahí.")]
        [SerializeField] private KitSupply[] supplies = Array.Empty<KitSupply>();

        [Header("Asistencia")]
        [Tooltip("Con la asistencia: se sostiene el gatillo sobre el frasco para destaparlo, llenarlo y taparlo bajo el agua.")]
        [SerializeField] private AssistTarget fillAssist;
        [Tooltip("Con la asistencia: se sostiene el gatillo sobre el frasco en el soporte para que la sonda lea.")]
        [SerializeField] private AssistTarget probeAssist;
        [SerializeField] private AssistTarget glovesAssist;
        [Tooltip("Con la asistencia, los guantes quedan puestos en esta mano.")]
        [SerializeField] private Autohand.Hand glovesHand;

        private Action[] _bankHandlers = Array.Empty<Action>();
        private BottleSampling _bottle;
        private ProbeReading _probe;
        private Action _afterSupply;
        private KitSupply[] _offered = Array.Empty<KitSupply>();
        private bool _bottleTaken;
        private Highlighter _guideLight;
        private WaterSettings Settings => parameters.water;

        public WaterStage Stage { get; private set; } = WaterStage.Bank;
        public BottlePhase Bottle => _bottle?.Phase ?? BottlePhase.Closed;
        public ProbePhase Probe => _probe?.Phase ?? ProbePhase.Out;
        public ProbeGuide Guide { get; private set; }

        private void Start()
        {
            foreach (KitSupply item in supplies) item.item.gameObject.SetActive(!IsSupplyOnly(item.element));
            form.gameObject.SetActive(false);
            screen.Show(ProbeGuide.Waiting, Settings.temperature);
            enabled = false;
        }

        protected override void OnBegin()
        {
            Stage = WaterStage.Bank;
            _bottle = new BottleSampling(Settings.fillSeconds, Settings.facing);
            _probe = new ProbeReading(Settings.stabilizeSeconds);
            _bottle.WrongEntry += OnWrongEntry;
            _bottle.Filled += OnFilled;
            bottle.ShowWater(false);
            _probe.Touched += OnProbeTouched;
            _probe.Fixed += OnProbeFixed;

            _bankHandlers = banks.Select(bank => (Action)(() => OnBankChosen(bank))).ToArray();
            for (int i = 0; i < banks.Length; i++) banks[i].Clicked += _bankHandlers[i];
            // Lo que no llegó listo en la maleta espera en la mesa de reposición hasta que su paso lo pida.
            foreach (KitSupply item in supplies)
                item.item.gameObject.SetActive(!IsSupplyOnly(item.element) && record.Kit.ConditionOf(item.element) == KitCondition.Ready);
            ShowProbeKit(record.Kit.ConditionOf(KitElement.Multiparameter) == KitCondition.Ready);
            gloves.Worn += OnGlovesWorn;
            bottle.Item.Grabbed += OnBottleGrabbed;
            bottle.Item.Released += OnBottleReleased;
            bottle.CapTouched += OnCapTouched;
            stand.Placed += OnStood;
            stand.Removed += OnUnstood;
            cooler.Placed += OnStored;
            form.Recorded += OnRecorded;
            supply.Taken += OnSupplyTaken;
            if (fillAssist != null) fillAssist.Completed += OnFillAssisted;
            if (probeAssist != null) probeAssist.Completed += OnProbeAssisted;
            if (glovesAssist != null) glovesAssist.Completed += OnGlovesAssisted;
            stand.IsOpen = false;
            cooler.IsOpen = false;
            if (coolerLid != null) coolerLid.SetOpen(false);
            RefreshAssist();
        }

        protected override void OnEnd(bool timeUp)
        {
            for (int i = 0; i < banks.Length; i++) banks[i].Clicked -= _bankHandlers[i];
            gloves.Worn -= OnGlovesWorn;
            bottle.Item.Grabbed -= OnBottleGrabbed;
            bottle.Item.Released -= OnBottleReleased;
            bottle.CapTouched -= OnCapTouched;
            stand.Placed -= OnStood;
            stand.Removed -= OnUnstood;
            cooler.Placed -= OnStored;
            form.Recorded -= OnRecorded;
            supply.Taken -= OnSupplyTaken;
            if (fillAssist != null) fillAssist.Completed -= OnFillAssisted;
            if (probeAssist != null) probeAssist.Completed -= OnProbeAssisted;
            if (glovesAssist != null) glovesAssist.Completed -= OnGlovesAssisted;
            EndSupplyWait();
            LightGuide(null);
            enabled = false;
            Stage = WaterStage.Done;
        }

        public override void ShowHint(string eventId) => hints.Show(eventId);

        /// <summary>Cuadro a cuadro solo mientras se llena el frasco o lee la sonda.</summary>
        private void Update()
        {
            if (!IsRunning) return;
            float delta = Time.deltaTime;
            if (Stage == WaterStage.Fill) _bottle.Tick(delta, IsUnderwater(), bottle.Mouth.up, upstream.forward);
            else if (Stage == WaterStage.Measure)
            {
                _probe.Tick(delta, ProbeContactNow());
                Guide = ProbeGuidance.Next(stand.Contains(bottle.Item), probe.IsHeld, _probe.Phase);
                screen.Show(Guide, Settings.temperature);
                // El rayo de la asistencia o una pista apagan el mismo contorno: la luz del paso se mantiene mientras se mide.
                LightGuide(GuideLight(Guide));
            }
        }

        // ---------- Orilla ----------

        private void OnBankChosen(SafeButton bank)
        {
            if (Stage != WaterStage.Bank) return;
            hints.Hide();
            Context.ReportProgress();
            if (bank != safeBank)
            {
                Context.Fail(bankEventId, wrongBankWarning);
                return;
            }
            Context.Complete(bankEventId);
            Stage = WaterStage.Gear;
            Reveal(waterSite);
            Context.MoveTo(waterSpots, () => Supply(BeginGear, KitElement.Gloves, KitElement.Bottle));
        }

        // ---------- Guantes y frasco ----------

        private void BeginGear() => RefreshAssist();

        private void OnGlovesWorn()
        {
            Context.ReportProgress();
            // Agarró el frasco sin guantes: ponérselos después corrige.
            if (_bottleTaken && !Context.IsResolved(glovesEventId)) Context.Complete(glovesEventId);
        }

        private void OnBottleGrabbed(ToolItem item)
        {
            hints.Hide();
            Context.ReportProgress();
            if (!_bottleTaken)
            {
                _bottleTaken = true;
                if (gloves.IsWorn) Context.Complete(glovesEventId);
                else Context.Fail(glovesEventId, noGlovesWarning);
            }
            if (Stage != WaterStage.Gear) return;
            // Siguió sin tomar lo repuesto (los guantes, por ejemplo): la mesa deja de esperar y el reloj vuelve a correr.
            EndSupplyWait();
            SetStage(WaterStage.Fill);
        }

        private void OnCapTouched()
        {
            if (Stage != WaterStage.Fill) return;
            Context.ReportProgress();
            if (_bottle.Uncap())
            {
                bottle.ShowCap(false);
                return;
            }
            Cap(_bottle.Cap(IsUnderwater()));
        }

        private void Cap(CapResult result)
        {
            switch (result)
            {
                case CapResult.Sealed:
                    bottle.ShowCap(true);
                    Context.Complete(fillEventId);
                    Context.Complete(bubblesEventId);
                    SetStage(WaterStage.Measure);
                    Supply(OpenStand, KitElement.Multiparameter);
                    break;
                case CapResult.Bubbles:
                    bottle.ShowBubbles();
                    bottle.ShowWater(false);
                    Vibrate();
                    Context.Fail(bubblesEventId, bubblesWarning);
                    break;
            }
        }

        private void OnWrongEntry()
        {
            Context.ReportProgress();
            Context.Fail(fillEventId, wrongEntryWarning);
        }

        /// <summary>Lleno: lo dice la mano, no un aviso, para no dictar el paso siguiente.</summary>
        private void OnFilled()
        {
            bottle.ShowWater(true);
            Context.ReportProgress();
            Vibrate();
        }

        private bool IsUnderwater() => bottle.Mouth.position.y < waterSurface.position.y - Settings.mouthDepth;

        // ---------- Temperatura ----------

        private void OpenStand()
        {
            ShowProbeKit(true);
            stand.IsOpen = true;
            enabled = true;
            RefreshAssist();
        }

        /// <summary>En el soporte el frasco se destapa para medir, y se vuelve a tapar al sacarlo.</summary>
        private void OnStood(DropZone zone, ToolItem item)
        {
            Context.ReportProgress();
            bottle.ShowCap(false);
            RefreshAssist();
        }

        private void OnUnstood(DropZone zone, ToolItem item)
        {
            bottle.ShowCap(true);
            RefreshAssist();
        }

        private ProbeContact ProbeContactNow()
        {
            if (!stand.Contains(bottle.Item)) return ProbeContact.Outside;
            Vector3 tip = bottle.InnerBottom.InverseTransformPoint(probe.Tip.position);
            return ProbePlacement.Classify(tip, Settings.innerRadius, Settings.innerHeight, Settings.wallMargin);
        }

        private Highlighter GuideLight(ProbeGuide guide) => guide switch
        {
            ProbeGuide.PlaceBottle => standGlow,
            ProbeGuide.TakeProbe => probeGlow,
            ProbeGuide.InsertProbe => bottleGlow,
            _ => null
        };

        /// <summary>Enciende la luz del paso y apaga la del paso anterior.</summary>
        private void LightGuide(Highlighter light)
        {
            if (_guideLight != light && _guideLight != null) _guideLight.Show(false);
            _guideLight = light;
            if (light != null) light.Show(true);
        }

        private void OnProbeTouched()
        {
            Context.ReportProgress();
            Vibrate();
            Context.Fail(probeEventId, touchWarning);
        }

        private void OnProbeFixed()
        {
            Context.ReportProgress();
            Context.Complete(probeEventId);
            Guide = ProbeGuide.Done;
            screen.Show(Guide, Settings.temperature);
            LightGuide(null);
            SetStage(WaterStage.Record);
            Supply(ShowForm, KitElement.Forms, KitElement.Pen);
        }

        // ---------- Registro y guardado ----------

        private void ShowForm()
        {
            form.gameObject.SetActive(true);
            RefreshAssist();
        }

        private void OnRecorded()
        {
            if (Stage != WaterStage.Record) return;
            hints.Hide();
            Context.ReportProgress();
            if (!form.IsCorrect && Context.Fail(recordEventId, recordWarning) == FailOutcome.Warned) return;
            if (form.IsCorrect) Context.Complete(recordEventId);
            form.gameObject.SetActive(false);
            SetStage(WaterStage.Store);
            Supply(OpenCooler, KitElement.Cooler);
        }

        private void OpenCooler()
        {
            cooler.IsOpen = true;
            if (coolerLid != null) coolerLid.SetOpen(true);
            RefreshAssist();
        }

        private void OnBottleReleased(ToolItem item)
        {
            // Soltado fuera de la nevera: la nevera brilla y suena antes de que cuente como error.
            if (Stage != WaterStage.Store || !cooler.IsOpen || item.Zone != null) return;
            if (coolerGlow != null) coolerGlow.Show(true);
            if (coolerChime != null) coolerChime.Play();
        }

        private void OnStored(DropZone zone, ToolItem item)
        {
            if (item != bottle.Item) return;
            if (coolerGlow != null) coolerGlow.Show(false);
            Context.ReportProgress();
            Context.Complete(storeEventId);
            if (coolerLid != null) coolerLid.SetOpen(false);
            SetStage(WaterStage.Done);
            Finish();
        }

        // ---------- Reposición ----------

        /// <summary>Antes de un paso: si falta lo que pide, lo ofrece con un solo aviso y detiene el reloj hasta tomarlo.</summary>
        private void Supply(Action then, params KitElement[] needed)
        {
            EndSupplyWait();
            IReadOnlyList<(KitElement element, KitCondition condition)> lacking = record.Kit.Lacking(needed);
            if (lacking.Count == 0)
            {
                then();
                return;
            }
            _afterSupply = then;
            _offered = lacking.Select(l => supplies.First(s => s.element == l.element)).ToArray();
            Context.Notify(SupplyNotice.For(lacking));
            Context.WaitForSupply();
            supply.Offer(_offered.Select(s => s.item).ToList());
            RefreshAssist();
        }

        private void OnSupplyTaken()
        {
            if (_afterSupply == null) return;
            Action then = _afterSupply;
            EndSupplyWait();
            Context.ReportProgress();
            then();
        }

        /// <summary>
        /// Cierra la espera, se haya tomado todo o no: lo ofrecido que tiene sitio de trabajo pasa ahí (al soltarlo, o enseguida
        /// si no está en la mano o se escogió con el rayo) y el reloj vuelve a correr. Sin espera pendiente no hace nada.
        /// </summary>
        private void EndSupplyWait()
        {
            if (_afterSupply == null && _offered.Length == 0) return;
            _afterSupply = null;
            supply.Clear();
            foreach (KitSupply offered in _offered.Where(s => s.workSpot != null))
            {
                offered.item.SetHome(offered.workSpot);
                if (!offered.item.IsHeld) offered.item.GoHome();
            }
            _offered = Array.Empty<KitSupply>();
            Context.SupplyTaken();
            RefreshAssist();
        }

        /// <summary>Las planillas y el esfero no tienen uso en la orilla: solo existen si hay que reponerlos.</summary>
        private static bool IsSupplyOnly(KitElement element) => element == KitElement.Forms || element == KitElement.Pen;

        private void ShowProbeKit(bool visible)
        {
            foreach (GameObject part in probeKit) part.SetActive(visible);
        }

        // ---------- Asistencia ----------

        private void OnGlovesAssisted(AssistTarget target)
        {
            target.Restart();
            if (!gloves.IsWorn) gloves.Wear(glovesHand);
            RefreshAssist();
        }

        /// <summary>El gesto asistido vale como el normal hecho bien: entra boca abajo, gira contra la corriente y se tapa bajo el agua.</summary>
        private void OnFillAssisted(AssistTarget target)
        {
            target.Restart();
            if (Stage == WaterStage.Gear) OnBottleGrabbed(bottle.Item);
            if (Stage != WaterStage.Fill) return;
            if (_bottle.Phase == BottlePhase.Closed) _bottle.Uncap();
            _bottle.Tick(0f, false, Vector3.down, upstream.forward);
            _bottle.Tick(0f, true, Vector3.down, upstream.forward);
            _bottle.Tick(Settings.fillSeconds, true, upstream.forward, upstream.forward);
            Cap(_bottle.Cap(true));
        }

        private void OnProbeAssisted(AssistTarget target)
        {
            target.Restart();
            if (Stage != WaterStage.Measure || !stand.Contains(bottle.Item)) return;
            _probe.Tick(Settings.stabilizeSeconds, ProbeContact.Clear);
        }

        /// <summary>Mientras se espera la reposición, el rayo solo escoge lo de la mesa: los gestos de los guantes y del frasco esperan.</summary>
        private void RefreshAssist()
        {
            bool supplying = _afterSupply != null;
            if (glovesAssist != null) glovesAssist.enabled = !supplying && !gloves.IsWorn && Stage >= WaterStage.Gear;
            if (fillAssist != null) fillAssist.enabled = !supplying && (Stage == WaterStage.Gear || Stage == WaterStage.Fill);
            if (probeAssist != null) probeAssist.enabled = Stage == WaterStage.Measure && stand.Contains(bottle.Item);
        }

        private void SetStage(WaterStage stage)
        {
            Stage = stage;
            // La sonda se mira desde que el soporte se abre (OpenStand), no mientras se espera el multiparámetro.
            enabled = stage == WaterStage.Fill || stage == WaterStage.Measure && stand.IsOpen;
            RefreshAssist();
        }

        private void Vibrate()
        {
            ToolItem held = bottle.Item.IsHeld ? bottle.Item : probe;
            if (held.IsHeld) held.HoldingHand.PlayHapticVibration(0.15f, 0.5f);
        }
    }
}
