using System;
using System.Collections.Generic;
using System.Linq;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using TMPro;
using UnityEngine;

namespace Sena.Modulo.Agro
{
    /// <summary>Uno de los peligros del corral: lo que se ve cuando sale y lo que queda al atenderlo.</summary>
    [Serializable]
    public sealed class CorralHazard
    {
        [Tooltip("El identificador de la variante en el catálogo de peligros.")]
        public string id;
        [Tooltip("La copia del arte que se ve cuando este peligro sale.")]
        public GameObject shown;
        [Tooltip("Opcional: lo que aparece al atenderlo, como el aviso del piso mojado.")]
        public GameObject handled;
        [TextArea] public string notice;
    }

    /// <summary>
    /// Tarea 3 en tres paradas del corral. En la entrada: una marca igual sobre cada ternero, dos anillos iguales para
    /// acercarse (al costado y detrás del débil) y los dos sitios del piso donde puede estar el peligro, que se señalan sin
    /// marca. Junto al ternero: los guantes y el termómetro sobre una caja, la silueta del termómetro en la base de la cola y
    /// la planilla. En el comedero: el palín para raspar los restos, la báscula con el balde y su «TARA», el bulto de
    /// concentrado y, al servir, el paño y el kit donde se guarda el termómetro limpio. La secuencia la juzga
    /// <see cref="CalfJob"/>; aquí solo se lee la mano y se muestra lo que pasa.
    /// </summary>
    public sealed class CalfTask : TaskController
    {
        [SerializeField] private AgroParameters parameters;
        [SerializeField] private HintLights hints;
        [Tooltip("Lo que entró a la maleta en el alistamiento.")]
        [SerializeField] private PackedKit packed;
        [Tooltip("Para vibrar en las dos manos al elegir mal o al servir sobre los restos.")]
        [SerializeField] private PlayerRig rig;

        [Header("Sitios")]
        [Tooltip("Junto al ternero: aparece al atender el peligro del corral.")]
        [SerializeField] private GameObject calfSite;
        [Tooltip("En el comedero: aparece al registrar la planilla.")]
        [SerializeField] private GameObject feederSite;
        [SerializeField] private TaskSpots calfSpots = new TaskSpots();
        [SerializeField] private TaskSpots feederSpots = new TaskSpots();

        [Header("Elegir al ternero")]
        [SerializeField] private SafeButton weakRing;
        [SerializeField] private SafeButton activeRing;
        [SerializeField] private SafeButton thirdRing;
        [SerializeField, TextArea] private string wrongCalfWarning;

        [Header("Acercamiento")]
        [SerializeField] private SafeButton sideRing;
        [SerializeField] private SafeButton behindRing;
        [Tooltip("Hacia dónde mira la cabeza del ternero débil, en el mundo.")]
        [SerializeField] private Vector3 calfHead = Vector3.left;
        [Tooltip("El lomo del ternero débil: desde ahí se mide de qué lado llega la persona.")]
        [SerializeField] private Transform calfAxis;
        [SerializeField] private CalfReaction reaction;
        [SerializeField, TextArea] private string behindWarning;
        [SerializeField, TextArea] private string frontWarning;
        [SerializeField, TextArea] private string calmNotice;

        [Header("Peligro del corral")]
        [Tooltip("Los sitios del piso que se señalan, en el orden de los peligros.")]
        [SerializeField] private SafeButton[] hazardPlaces = Array.Empty<SafeButton>();
        [SerializeField] private CorralHazard[] hazards = Array.Empty<CorralHazard>();
        [SerializeField, TextArea] private string clearFloorWarning;

        [Header("Guantes y temperatura")]
        [SerializeField] private WearableItem gloves;
        [Tooltip("El kit de salud animal del alistamiento: los guantes y el termómetro van en él.")]
        [SerializeField] private ToolItem kitSource;
        [SerializeField] private AssistTarget glovesAssist;
        [SerializeField] private Autohand.Hand glovesHand;
        [SerializeField] private ToolItem thermometer;
        [SerializeField] private ThermometerProbe probe;
        [Tooltip("La silueta del termómetro en la base de la cola.")]
        [SerializeField] private GameObject probeGhost;
        [SerializeField] private AssistTarget probeAssist;
        [Tooltip("Las manchas del termómetro: aparecen al usarlo.")]
        [SerializeField] private GameObject[] thermometerStains = Array.Empty<GameObject>();
        [SerializeField] private Transform glovesHome;
        [SerializeField] private Transform thermometerHome;
        [SerializeField, TextArea] private string noGlovesWarning;
        [SerializeField, TextArea] private string movedWarning;
        [SerializeField, TextArea] private string appetiteNotice;

        [Header("Planilla")]
        [SerializeField] private RecordForm form;
        [SerializeField, TextArea] private string recordWarning;

        [Header("Comedero")]
        [SerializeField] private RubSurface oldFood;
        [SerializeField] private ToolItem shovel;
        [Tooltip("El palín del alistamiento.")]
        [SerializeField] private ToolItem shovelSource;
        [SerializeField] private Transform shovelHome;
        [SerializeField] private DropZone plate;
        [SerializeField] private ToolItem bucket;
        [SerializeField] private PourSpout bucketSpout;
        [SerializeField] private PourSpout sackSpout;
        [SerializeField] private PourTarget feederTarget;
        [SerializeField] private SafeButton tareButton;
        [SerializeField] private TMP_Text scaleScreen;
        [Tooltip("El concentrado dentro del balde: crece con lo servido.")]
        [SerializeField] private Transform bucketFill;
        [Tooltip("El concentrado servido en el comedero.")]
        [SerializeField] private GameObject served;
        [Tooltip("El palín y el bulto: se van al servir, y en su lugar aparece lo del guardado.")]
        [SerializeField] private GameObject[] feedTools = Array.Empty<GameObject>();
        [SerializeField] private string screenText = "{0} kg";
        [SerializeField, TextArea] private string emptiedNotice;
        [SerializeField, TextArea] private string notEmptiedWarning;
        [SerializeField, TextArea] private string noTareWarning;
        [SerializeField, TextArea] private string shortWarning;
        [SerializeField, TextArea] private string wasteWarning;

        [Header("Guardado")]
        [Tooltip("El paño y el kit: aparecen al servir.")]
        [SerializeField] private GameObject[] storeTools = Array.Empty<GameObject>();
        [SerializeField] private RubSurface thermometerDirt;
        [SerializeField] private GameObject thermometerClean;
        [SerializeField] private DropZone kitPlace;
        [Tooltip("Junto al paño, adonde pasa el termómetro al servir.")]
        [SerializeField] private Transform thermometerStoreHome;
        [SerializeField, TextArea] private string storeNotice;
        [SerializeField, TextArea] private string dirtyWarning;

        [Header("Reposición")]
        [SerializeField] private SupplyTable calfSupply;
        [SerializeField] private SupplyTable feederSupply;

        [Header("Eventos")]
        [SerializeField] private string calfEventId;
        [SerializeField] private string approachEventId;
        [SerializeField] private string hazardEventId;
        [SerializeField] private string glovesEventId;
        [SerializeField] private string temperatureEventId;
        [SerializeField] private string recordEventId;
        [SerializeField] private string emptyEventId;
        [SerializeField] private string serveEventId;
        [SerializeField] private string storeEventId;

        private CalfJob _job;
        private int _hazard = -1;
        private SupplyTable _waitingAt;
        private (ToolItem item, Transform home)[] _offered = Array.Empty<(ToolItem, Transform)>();
        private Action[] _calfHandlers = Array.Empty<Action>();
        private Action[] _approachHandlers = Array.Empty<Action>();
        private Action[] _hazardHandlers = Array.Empty<Action>();
        private bool _bucketServed;

        public CalfStage Stage => _job?.Stage ?? CalfStage.Choose;
        public CalfJob Job => _job;

        private CalfSettings Settings => parameters.calves;
        private SafeButton[] CalfRings => new[] { weakRing, activeRing, thirdRing };
        private SafeButton[] ApproachRings => new[] { sideRing, behindRing };

        private void Start()
        {
            if (_job == null) ResetPieces();
        }

        /// <summary>
        /// Lo que aparece en su paso empieza oculto y sin poderse señalar: las marcas, los sitios del peligro, la silueta, la
        /// planilla, lo servido y lo del guardado. Los dos peligros quedan a la vista hasta sortear cuál sale.
        /// </summary>
        private void ResetPieces()
        {
            form.gameObject.SetActive(false);
            probeGhost.SetActive(false);
            served.SetActive(false);
            if (bucketFill != null) bucketFill.gameObject.SetActive(false);
            foreach (GameObject stain in thermometerStains) stain.SetActive(false);
            thermometerDirt.gameObject.SetActive(false);
            if (thermometerClean != null) thermometerClean.SetActive(false);
            foreach (GameObject tool in feedTools) tool.SetActive(true);
            foreach (GameObject tool in storeTools) tool.SetActive(false);
            foreach (CorralHazard hazard in hazards)
                if (hazard.handled != null) hazard.handled.SetActive(false);
            if (reaction != null) reaction.Rest();
            ShowMarks();
        }

        /// <summary>Cada marca se ve y se puede señalar solo en su paso, con la tarea en curso.</summary>
        private void ShowMarks()
        {
            bool running = IsRunning && _job != null;
            foreach (SafeButton ring in CalfRings) SetMark(ring, running && Stage == CalfStage.Choose);
            foreach (SafeButton ring in ApproachRings) SetMark(ring, running && Stage == CalfStage.Approach);
            foreach (SafeButton place in hazardPlaces) SetMark(place, running && Stage == CalfStage.Hazard);
        }

        private static void SetMark(SafeButton mark, bool on) => mark.GetComponentInParent<Canvas>(true).gameObject.SetActive(on);

        protected override void OnBegin()
        {
            _job = new CalfJob(Settings);
            _bucketServed = false;

            _calfHandlers = new Action[] { () => OnCalf(CalfPick.Weak), () => OnCalf(CalfPick.Active), () => OnCalf(CalfPick.Third) };
            for (int i = 0; i < 3; i++) CalfRings[i].Clicked += _calfHandlers[i];
            _approachHandlers = ApproachRings.Select(ring => (Action)(() => OnApproach(ring))).ToArray();
            for (int i = 0; i < 2; i++) ApproachRings[i].Clicked += _approachHandlers[i];
            _hazardHandlers = hazardPlaces.Select((_, i) => (Action)(() => OnInspect(i))).ToArray();
            for (int i = 0; i < hazardPlaces.Length; i++) hazardPlaces[i].Clicked += _hazardHandlers[i];
            RunningChanged += ShowMarks;

            gloves.Worn += OnGlovesWorn;
            thermometer.Grabbed += OnThermometerGrabbed;
            thermometer.Released += OnThermometerReleased;
            probe.Moved += OnProbeMoved;
            probe.Fixed += OnProbeFixed;
            form.Recorded += OnRecorded;
            oldFood.Cleaned += OnEmptied;
            plate.Placed += OnBucketPlaced;
            plate.Removed += OnBucketRemoved;
            tareButton.Clicked += OnTare;
            sackSpout.Pouring += OnSackPouring;
            bucketSpout.Began += OnBucketPoured;
            bucketSpout.Ended += OnBucketPourEnded;
            thermometerDirt.Cleaned += OnThermometerCleaned;
            kitPlace.Placed += OnStored;
            calfSupply.Taken += OnSupplyTaken;
            feederSupply.Taken += OnSupplyTaken;
            if (glovesAssist != null) glovesAssist.Completed += OnGlovesAssisted;
            if (probeAssist != null) probeAssist.Completed += OnProbeAssisted;

            ResetPieces();
            DrawHazard();
            sackSpout.MaxFromDown = Settings.pourTilt;
            bucketSpout.MaxFromDown = Settings.pourTilt;
            feederTarget.IsOpen = true;
            kitPlace.IsOpen = false;
            probe.Restart();
            ShowScale();

            bool lacksKit = packed.Lacks(kitSource);
            gloves.gameObject.SetActive(!lacksKit);
            thermometer.gameObject.SetActive(!lacksKit);
            shovel.gameObject.SetActive(!packed.Lacks(shovelSource));
            RefreshAssist();
            ShowMarks();
        }

        protected override void OnEnd(bool timeUp)
        {
            for (int i = 0; i < 3; i++) CalfRings[i].Clicked -= _calfHandlers[i];
            for (int i = 0; i < 2; i++) ApproachRings[i].Clicked -= _approachHandlers[i];
            for (int i = 0; i < hazardPlaces.Length; i++) hazardPlaces[i].Clicked -= _hazardHandlers[i];
            RunningChanged -= ShowMarks;
            gloves.Worn -= OnGlovesWorn;
            thermometer.Grabbed -= OnThermometerGrabbed;
            thermometer.Released -= OnThermometerReleased;
            probe.Moved -= OnProbeMoved;
            probe.Fixed -= OnProbeFixed;
            form.Recorded -= OnRecorded;
            oldFood.Cleaned -= OnEmptied;
            plate.Placed -= OnBucketPlaced;
            plate.Removed -= OnBucketRemoved;
            tareButton.Clicked -= OnTare;
            sackSpout.Pouring -= OnSackPouring;
            bucketSpout.Began -= OnBucketPoured;
            bucketSpout.Ended -= OnBucketPourEnded;
            thermometerDirt.Cleaned -= OnThermometerCleaned;
            kitPlace.Placed -= OnStored;
            calfSupply.Taken -= OnSupplyTaken;
            feederSupply.Taken -= OnSupplyTaken;
            if (glovesAssist != null) glovesAssist.Completed -= OnGlovesAssisted;
            if (probeAssist != null) probeAssist.Completed -= OnProbeAssisted;
            probe.Listen(false);
            EndSupplyWait();
            Conclude();
            foreach (SafeButton ring in CalfRings.Concat(ApproachRings).Concat(hazardPlaces)) SetMark(ring, false);
            RefreshAssist();
        }

        public override void ShowHint(string eventId) => hints.Show(eventId);

        /// <summary>Sale uno de los dos peligros, sin repetir el de la vez anterior en este visor; el otro sitio queda limpio.</summary>
        private void DrawHazard()
        {
            AnomalyDraw draw = new AnomalyDeck(Settings.hazards).Draw(SeededRandom.Derive(SeededRandom.NewSeed(), "PRO.T3"),
                LastInterferences.Load(CalfSettings.LastHazardKey));
            LastInterferences.Save(CalfSettings.LastHazardKey, draw.Variants);
            string id = draw.Variants.Count > 0 ? draw.Variants[0] : hazards[0].id;
            _hazard = Math.Max(0, Array.FindIndex(hazards, h => h.id == id));
            for (int i = 0; i < hazards.Length; i++) hazards[i].shown.SetActive(i == _hazard);
        }

        private void Buzz() => rig.Vibrate(Settings.buzzSeconds, Settings.buzzStrength);

        // ---------- Elegir al ternero ----------

        private void OnCalf(CalfPick pick)
        {
            if (Stage != CalfStage.Choose) return;
            hints.Hide();
            Context.ReportProgress();
            if (_job.Choose(pick) == CalfMistake.WrongCalf)
            {
                Buzz();
                if (Context.Fail(calfEventId, wrongCalfWarning) == FailOutcome.Warned) return;
                // Definitivo: se sigue con el débil, que es el que hay que atender.
                _job.Overrule();
            }
            else Context.Complete(calfEventId);
            Context.CheckStep(0);
            ShowMarks();
        }

        // ---------- Acercamiento ----------

        private void OnApproach(SafeButton ring)
        {
            if (Stage != CalfStage.Approach) return;
            hints.Hide();
            Context.ReportProgress();
            ApproachSide side = CalfApproach.Classify(calfHead, ring.transform.position - calfAxis.position, Settings.sideFrom, Settings.sideTo);
            CalfMistake mistake = _job.Approach(side);
            if (mistake != CalfMistake.None)
            {
                reaction.Startle();
                if (Context.Fail(approachEventId, mistake == CalfMistake.FromFront ? frontWarning : behindWarning) == FailOutcome.Warned) return;
                _job.Overrule();
            }
            else
            {
                reaction.Calm();
                Context.Notify(calmNotice);
                Context.Complete(approachEventId);
            }
            Context.CheckStep(1);
            ShowMarks();
        }

        // ---------- Peligro del corral ----------

        private void OnInspect(int place)
        {
            if (Stage != CalfStage.Hazard) return;
            hints.Hide();
            Context.ReportProgress();
            if (_job.Inspect(place == _hazard) == CalfMistake.ClearFloor)
            {
                if (Context.Fail(hazardEventId, clearFloorWarning) == FailOutcome.Warned) return;
                _job.Overrule();
            }
            else Context.Complete(hazardEventId);
            // Atendido o no, el peligro se resuelve para seguir: el vidrio se retira y el piso mojado queda señalado.
            CorralHazard hazard = hazards[_hazard];
            if (hazard.handled != null) hazard.handled.SetActive(true);
            else hazard.shown.SetActive(false);
            Context.Notify(hazard.notice);
            Context.CheckStep(2);
            ShowMarks();
            Reveal(calfSite);
            Context.MoveTo(calfSpots, ArriveAtCalf);
        }

        /// <summary>Junto al ternero: los guantes y el termómetro, si no entró el kit a la maleta, se reponen antes de medir.</summary>
        private void ArriveAtCalf()
        {
            probeGhost.SetActive(true);
            Offer(calfSupply, packed.Lacks(kitSource)
                ? new[] { (gloves.GetComponent<ToolItem>(), glovesHome), (thermometer, thermometerHome) }
                : Array.Empty<(ToolItem, Transform)>());
            RefreshAssist();
        }

        // ---------- Guantes y temperatura ----------

        private void OnGlovesWorn()
        {
            Context.ReportProgress();
            // Tomó el termómetro sin guantes: ponérselos después corrige.
            if (_job.WearGloves()) Context.Complete(glovesEventId);
            RefreshAssist();
        }

        private void OnThermometerGrabbed(ToolItem item)
        {
            if (Stage != CalfStage.Temperature) return;
            Context.ReportProgress();
            if (_job.TouchThermometer() == CalfMistake.NoGloves)
            {
                // Sin guantes no se toca al animal: el termómetro vuelve a la caja.
                thermometer.Drop();
                thermometer.GoHome();
                Context.Fail(glovesEventId, noGlovesWarning);
                RefreshAssist();
                return;
            }
            if (!Context.IsResolved(glovesEventId)) Context.Complete(glovesEventId);
            probe.Listen(true);
            RefreshAssist();
        }

        private void OnThermometerReleased(ToolItem item)
        {
            probe.Listen(false);
            RefreshAssist();
        }

        /// <summary>Moverlo no deja de pedir la lectura: el aviso cuenta, y hay que volver a esperar quieto.</summary>
        private void OnProbeMoved()
        {
            if (Stage != CalfStage.Temperature) return;
            Context.ReportProgress();
            if (!Context.IsResolved(temperatureEventId)) Context.Fail(temperatureEventId, movedWarning);
            else Context.Notify(movedWarning);
        }

        private void OnProbeFixed()
        {
            if (Stage != CalfStage.Temperature) return;
            hints.Hide();
            Context.ReportProgress();
            _job.Measured();
            if (!Context.IsResolved(temperatureEventId)) Context.Complete(temperatureEventId);
            foreach (GameObject stain in thermometerStains) stain.SetActive(true);
            thermometerDirt.gameObject.SetActive(true);
            probeGhost.SetActive(false);
            Context.Notify(appetiteNotice);
            Context.CheckStep(3);
            form.gameObject.SetActive(true);
            RefreshAssist();
        }

        // ---------- Planilla ----------

        private void OnRecorded()
        {
            if (Stage != CalfStage.Record) return;
            hints.Hide();
            Context.ReportProgress();
            if (_job.Record(form.IsCorrect) == CalfMistake.WrongRecord)
            {
                if (Context.Fail(recordEventId, recordWarning) == FailOutcome.Warned) return;
                _job.Overrule();
            }
            else Context.Complete(recordEventId);
            Context.CheckStep(4);
            form.gameObject.SetActive(false);
            // El termómetro sucio acompaña a la persona al comedero, donde se limpia al final.
            thermometer.SetHome(thermometerStoreHome);
            if (!thermometer.IsHeld) thermometer.GoHome();
            Reveal(feederSite);
            Context.MoveTo(feederSpots, ArriveAtFeeder);
        }

        /// <summary>En el comedero: si el palín no entró a la maleta, se repone antes de raspar.</summary>
        private void ArriveAtFeeder()
        {
            Offer(feederSupply, packed.Lacks(shovelSource) ? new[] { (shovel, shovelHome) } : Array.Empty<(ToolItem, Transform)>());
            RefreshAssist();
        }

        // ---------- Comedero y ración ----------

        private void OnEmptied(RubSurface surface)
        {
            if (Stage != CalfStage.Feed) return;
            hints.Hide();
            Context.ReportProgress();
            _job.Empty();
            if (!Context.IsResolved(emptyEventId)) Context.Complete(emptyEventId);
            Context.Notify(emptiedNotice);
            shovel.Drop();
            shovel.GoHome();
        }

        private void OnBucketPlaced(DropZone zone, ToolItem item)
        {
            _job.Scale.Place(true);
            ShowScale();
        }

        private void OnBucketRemoved(DropZone zone, ToolItem item)
        {
            _job.Scale.Place(false);
            ShowScale();
        }

        private void OnTare()
        {
            if (Stage != CalfStage.Feed) return;
            Context.ReportProgress();
            _job.Scale.Tare();
            ShowScale();
        }

        private void OnSackPouring(PourSpout spout, PourTarget target, float seconds)
        {
            if (Stage != CalfStage.Feed || !IsRunning) return;
            CalfMistake mistake = _job.PourIntoBucket(seconds * Settings.pourRate);
            ShowScale();
            if (mistake != CalfMistake.Waste) return;
            hints.Hide();
            Context.ReportProgress();
            spout.Stop();
            sackSpout.Item.Drop();
            sackSpout.Item.GoHome();
            if (Context.Fail(serveEventId, wasteWarning) == FailOutcome.Warned) return;
            _job.Overrule();
            ShowScale();
        }

        /// <summary>El balde se vacía en el comedero una vez por inclinación.</summary>
        private void OnBucketPoured(PourSpout spout, PourTarget target)
        {
            if (Stage != CalfStage.Feed || _bucketServed || !IsRunning) return;
            _bucketServed = true;
            hints.Hide();
            Context.ReportProgress();
            switch (_job.Serve())
            {
                case CalfMistake.NotEmptied:
                    // Encima de los restos no se sirve: lo servido sigue en el balde.
                    Buzz();
                    Context.Fail(emptyEventId, notEmptiedWarning);
                    return;
                case CalfMistake.NoTare:
                    if (Refused(noTareWarning)) return;
                    break;
                case CalfMistake.Short:
                    if (Refused(shortWarning)) return;
                    break;
                case CalfMistake.Waste:
                    if (Refused(wasteWarning)) return;
                    break;
                default:
                    Context.Complete(serveEventId);
                    break;
            }
            Served();
        }

        private void OnBucketPourEnded(PourSpout spout) => _bucketServed = false;

        /// <summary>Lo servido no era la ración: se vuelve a pesar desde cero con el balde en la báscula. Verdadero si es solo un aviso.</summary>
        private bool Refused(string warning)
        {
            if (Context.Fail(serveEventId, warning) != FailOutcome.Warned)
            {
                _job.Overrule();
                return false;
            }
            _job.Scale.Empty();
            bucket.Drop();
            if (!bucket.TryPlace(plate)) bucket.GoHome();
            ShowScale();
            return true;
        }

        /// <summary>Lo servido queda en el comedero; el palín y el bulto se van, y aparece lo del guardado.</summary>
        private void Served()
        {
            served.SetActive(true);
            ShowScale();
            Context.CheckStep(5);
            feederTarget.IsOpen = false;
            foreach (GameObject tool in feedTools) tool.SetActive(false);
            foreach (GameObject tool in storeTools) tool.SetActive(true);
            kitPlace.IsOpen = true;
            Context.Notify(storeNotice);
            RefreshAssist();
        }

        private void ShowScale()
        {
            FeedScale scale = _job?.Scale;
            double reading = scale?.Reading ?? 0.0;
            scaleScreen.text = string.Format(screenText, reading.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ','));
            if (bucketFill == null) return;
            double contents = scale?.Contents ?? 0.0;
            bucketFill.gameObject.SetActive(contents > 0.0);
            float share = Mathf.Clamp01((float)(contents / (Settings.ration * 1.5)));
            bucketFill.localScale = new Vector3(bucketFill.localScale.x, Mathf.Max(0.01f, share), bucketFill.localScale.z);
        }

        // ---------- Termómetro al kit ----------

        private void OnThermometerCleaned(RubSurface surface)
        {
            hints.Hide();
            Context.ReportProgress();
            _job.CleanThermometer();
            if (thermometerClean != null) thermometerClean.SetActive(true);
        }

        private void OnStored(DropZone zone, ToolItem item)
        {
            if (Stage != CalfStage.Store) return;
            hints.Hide();
            Context.ReportProgress();
            if (_job.Store() == CalfMistake.Dirty)
            {
                if (Context.Fail(storeEventId, dirtyWarning) == FailOutcome.Warned)
                {
                    item.GoHome();
                    return;
                }
                _job.Overrule();
            }
            else Context.Complete(storeEventId);
            item.SetGrabbable(false);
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

        /// <summary>El gesto vale como dejar el termómetro quieto en la silueta hasta que marca; sin guantes no mide.</summary>
        private void OnProbeAssisted(AssistTarget target)
        {
            target.Restart();
            if (Stage != CalfStage.Temperature) return;
            if (!_job.GlovesWorn)
            {
                OnThermometerGrabbed(thermometer);
                return;
            }
            if (!Context.IsResolved(glovesEventId)) Context.Complete(glovesEventId);
            probe.Complete();
        }

        /// <summary>Mientras se espera la reposición, el rayo solo escoge lo de la tabla: los gestos esperan.</summary>
        private void RefreshAssist()
        {
            if (_job == null) return;
            bool supplying = _waitingAt != null;
            if (glovesAssist != null) glovesAssist.enabled = !supplying && !gloves.IsWorn && gloves.gameObject.activeInHierarchy;
            if (probeAssist != null) probeAssist.enabled = !supplying && Stage == CalfStage.Temperature && thermometer.gameObject.activeInHierarchy;
        }

        // ---------- Cierre ----------

        /// <summary>Lo que quedó pendiente al terminar es definitivo. Los guantes cuentan si se los puso, aunque no midiera.</summary>
        private void Conclude()
        {
            if (_job == null) return;
            if (!Context.IsResolved(glovesEventId))
            {
                if (_job.GlovesWorn) Context.Complete(glovesEventId);
                else Miss(glovesEventId);
            }
            foreach (string eventId in new[] { calfEventId, approachEventId, hazardEventId, temperatureEventId, recordEventId, emptyEventId, serveEventId, storeEventId })
                Miss(eventId);
        }

        private void Miss(string eventId)
        {
            if (Context.IsResolved(eventId)) return;
            if (Context.Fail(eventId, null) == FailOutcome.Warned) Context.Fail(eventId, null);
        }
    }
}
