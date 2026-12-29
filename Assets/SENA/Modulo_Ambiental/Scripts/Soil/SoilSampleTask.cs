using System;
using System.Linq;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>En qué parte de la muestra de suelo va la persona.</summary>
    public enum SoilStage { Terrain, Rock, Clear, Drill, Extract, Bag, Seal, Label, Done }

    /// <summary>
    /// Tarea 3: elegir dónde perforar, quitar la hojarasca, clavar el barreno y girarlo derecho hasta la marca de 20 cm,
    /// sacarlo, pasar la tierra a la bolsa, cerrarla y etiquetarla. En el suelo rocoso el barreno golpea la piedra: suena,
    /// vibra y la persona vuelve a elegir. No mira nada cuadro a cuadro: el mango sigue las manos solo mientras lo sostienen.
    /// </summary>
    public sealed class SoilSampleTask : TaskController
    {
        [SerializeField] private AmbientalParameters parameters;
        [SerializeField] private HintLights hints;

        [Header("Terreno")]
        [SerializeField] private SafeButton softRing;
        [SerializeField] private SafeButton rockyRing;
        [Tooltip("Donde se elige el terreno: adonde se vuelve después del golpe en la roca.")]
        [SerializeField] private TaskSpots terrainSpots = new TaskSpots();
        [SerializeField] private TaskSpots softSpots = new TaskSpots();
        [SerializeField] private TaskSpots rockySpots = new TaskSpots();
        [SerializeField] private string siteEventId;
        [SerializeField, TextArea] private string rockWarning;

        [Header("Sitios")]
        [Tooltip("Lo del suelo blando: hojarasca sobre el punto, base del barreno y bolsa. Aparece al elegirlo.")]
        [SerializeField] private GameObject softSite;
        [Tooltip("Lo del suelo rocoso: base y punto frente a la piedra. Aparece al elegirlo.")]
        [SerializeField] private GameObject rockySite;
        [Tooltip("El barreno, que va al sitio elegido: no cuelga de ninguno de los dos.")]
        [SerializeField] private GameObject augerSite;

        [Header("Barreno")]
        [SerializeField] private ToolItem auger;
        [Tooltip("Donde espera el barreno en cada sitio.")]
        [SerializeField] private Transform softHome;
        [SerializeField] private Transform rockyHome;
        [Tooltip("Punto de perforación en el suelo blando. Su espacio deja el barreno clavado 2 cm.")]
        [SerializeField] private DropZone hole;
        [Tooltip("Punto de perforación en el suelo rocoso: ahí el barreno golpea la piedra.")]
        [SerializeField] private DropZone rockPoint;
        [SerializeField] private AugerHandle handle;
        [Tooltip("La tierra que sale pegada a la hélice.")]
        [SerializeField] private GameObject augerSoil;
        [SerializeField] private GameObject holeMark;
        [SerializeField] private AudioSource thud;
        [SerializeField] private AudioSource drill;
        [SerializeField] private string uprightEventId;
        [SerializeField] private string depthEventId;
        [SerializeField, TextArea] private string tiltWarning;

        [Header("Hojarasca")]
        [SerializeField] private LeafPile[] leaves = Array.Empty<LeafPile>();
        [SerializeField] private string leavesEventId;
        [SerializeField, TextArea] private string leavesWarning;

        [Header("Bolsa")]
        [Tooltip("Sobre la boca de la bolsa: se sostiene ahí la punta del barreno para pasar la tierra.")]
        [SerializeField] private HoldTarget bagFill;
        [SerializeField] private GameObject bagSoil;
        [Tooltip("El cierre de la bolsa: se toca con la mano para cerrarla.")]
        [SerializeField] private TouchTarget seal;
        [SerializeField] private GameObject sealedMark;
        [SerializeField] private SafeButton labelButton;
        [SerializeField] private GameObject label;
        [SerializeField] private string labelEventId;

        [Header("Asistencia")]
        [Tooltip("Con la asistencia: se sostiene el gatillo sobre la hojarasca para apartarla toda.")]
        [SerializeField] private AssistTarget sweepAssist;
        [Tooltip("Con la asistencia: se sostiene el gatillo sobre el barreno clavado para girarlo derecho hasta la marca.")]
        [SerializeField] private AssistTarget drillAssist;
        [Tooltip("Con la asistencia: se sostiene el gatillo sobre la bolsa para sacar el barreno, pasar la tierra y cerrarla.")]
        [SerializeField] private AssistTarget bagAssist;

        private AugerBoring _boring;
        private Vector3 _plantedTip;
        private Quaternion _plantedRotation;
        private Vector3 _tipLocal;
        private Vector3 _lean;
        private float _tilt;
        private SoilSettings Settings => parameters.soil;

        public SoilStage Stage { get; private set; } = SoilStage.Terrain;
        public float Depth => _boring?.Depth ?? 0f;

        private void Start()
        {
            foreach (GameObject part in new[] { augerSoil, holeMark, bagSoil, sealedMark, label, labelButton.gameObject }) part.SetActive(false);
            handle.enabled = false;
            SetTouchable(false, false);
        }

        protected override void OnBegin()
        {
            Stage = SoilStage.Terrain;
            _boring = new AugerBoring(Settings.depth, Settings.turnDegrees, Settings.maxTilt);
            _boring.Tilted += OnTilted;
            _boring.Reached += OnReached;
            softRing.Clicked += OnSoftChosen;
            rockyRing.Clicked += OnRockyChosen;
            rockPoint.Placed += OnRockHit;
            hole.Placed += OnPlanted;
            foreach (LeafPile pile in leaves) pile.Swept += OnSwept;
            handle.Turned += OnTurned;
            auger.Grabbed += OnAugerGrabbed;
            bagFill.Completed += OnBagFilled;
            seal.Touched += OnSealTouched;
            labelButton.Clicked += OnLabeled;
            if (sweepAssist != null) sweepAssist.Completed += OnSweepAssisted;
            if (drillAssist != null) drillAssist.Completed += OnDrillAssisted;
            if (bagAssist != null) bagAssist.Completed += OnBagAssisted;
            hole.IsOpen = false;
            rockPoint.IsOpen = false;
            RefreshAssist();
        }

        protected override void OnEnd(bool timeUp)
        {
            _boring.Tilted -= OnTilted;
            _boring.Reached -= OnReached;
            softRing.Clicked -= OnSoftChosen;
            rockyRing.Clicked -= OnRockyChosen;
            rockPoint.Placed -= OnRockHit;
            hole.Placed -= OnPlanted;
            foreach (LeafPile pile in leaves) pile.Swept -= OnSwept;
            handle.Turned -= OnTurned;
            auger.Grabbed -= OnAugerGrabbed;
            bagFill.Completed -= OnBagFilled;
            seal.Touched -= OnSealTouched;
            labelButton.Clicked -= OnLabeled;
            if (sweepAssist != null) sweepAssist.Completed -= OnSweepAssisted;
            if (drillAssist != null) drillAssist.Completed -= OnDrillAssisted;
            if (bagAssist != null) bagAssist.Completed -= OnBagAssisted;
            handle.enabled = false;
            drill.Stop();
            SetTouchable(false, false);
            Stage = SoilStage.Done;
            RefreshAssist();
        }

        public override void ShowHint(string eventId) => hints.Show(eventId);

        // ---------- Terreno ----------

        private void OnSoftChosen()
        {
            if (Stage != SoilStage.Terrain) return;
            hints.Hide();
            Context.ReportProgress();
            // Elegirlo después de golpear la roca corrige la elección.
            Context.Complete(siteEventId);
            Stage = SoilStage.Clear;
            Reveal(softSite);
            Reveal(augerSite);
            hole.IsOpen = true;
            Context.MoveTo(softSpots, RefreshAssist);
        }

        private void OnRockyChosen()
        {
            if (Stage != SoilStage.Terrain) return;
            hints.Hide();
            Context.ReportProgress();
            Stage = SoilStage.Rock;
            Reveal(rockySite);
            Reveal(augerSite);
            auger.SetHome(rockyHome);
            auger.GoHome();
            rockPoint.IsOpen = true;
            Context.MoveTo(rockySpots, RefreshAssist);
        }

        /// <summary>El barreno no entra en la roca: suena el golpe, el control vibra con el aviso y se vuelve a elegir el sitio.</summary>
        private void OnRockHit(DropZone zone, ToolItem item)
        {
            if (Stage != SoilStage.Rock) return;
            Context.ReportProgress();
            thud.Play();
            Context.Fail(siteEventId, rockWarning);
            rockPoint.IsOpen = false;
            // Se vuelve a elegir al llegar: durante el fundido los anillos no responden, y un segundo traslado se ignoraría.
            Context.MoveTo(terrainSpots, () =>
            {
                auger.SetHome(softHome);
                auger.GoHome();
                // Se elige otra vez sin pistas: el barreno y la roca se apagan antes de que se vean.
                HideSites();
                Stage = SoilStage.Terrain;
                RefreshAssist();
            });
        }

        // ---------- Hojarasca y perforación ----------

        private bool LeavesLeft => leaves.Any(p => !p.IsSwept);

        private void OnSwept(LeafPile pile)
        {
            Context.ReportProgress();
            if (LeavesLeft) return;
            hints.Hide();
            // Quitarlas después de clavar el barreno sobre ellas corrige el error.
            if (!Context.IsResolved(leavesEventId)) Context.Complete(leavesEventId);
            RefreshAssist();
        }

        private void OnPlanted(DropZone zone, ToolItem item)
        {
            if (Stage != SoilStage.Clear) return;
            hints.Hide();
            Context.ReportProgress();
            if (LeavesLeft)
            {
                Context.Fail(leavesEventId, leavesWarning);
                auger.GoHome();
                return;
            }
            auger.SetGrabbable(false);
            holeMark.SetActive(true);
            _plantedTip = auger.Tip.position;
            _plantedRotation = auger.transform.rotation;
            _tipLocal = auger.transform.InverseTransformPoint(_plantedTip);
            Stage = SoilStage.Drill;
            handle.enabled = true;
            RefreshAssist();
        }

        private void OnTurned(float degrees, Vector3 lean)
        {
            // Con el menú abierto la mano puede seguir en el mango: ni perfora ni cuenta como ladearlo.
            if (Stage != SoilStage.Drill || !IsRunning) return;
            float tilt = AugerBoring.TiltOf(lean.magnitude, Settings.leanDeadZone, Settings.lever - _boring.Depth);
            bool advanced = _boring.Turn(degrees, tilt);
            // Al llegar a la marca, el barreno ya quedó derecho y quieto.
            if (Stage != SoilStage.Drill) return;
            (_tilt, _lean) = (tilt, lean);
            if (advanced)
            {
                Context.ReportProgress();
                if (!drill.isPlaying) drill.Play();
            }
            Pose();
        }

        private void OnTilted() => Context.Fail(uprightEventId, tiltWarning);

        private void OnReached()
        {
            hints.Hide();
            Context.ReportProgress();
            // Inclinarlo y enderezarlo antes de llegar corrige el error.
            Context.Complete(uprightEventId);
            Context.Complete(depthEventId);
            drill.Stop();
            (_tilt, _lean) = (0f, Vector3.zero);
            Pose();
            augerSoil.SetActive(true);
            handle.enabled = false;
            hole.IsOpen = false;
            auger.SetGrabbable(true);
            Stage = SoilStage.Extract;
            RefreshAssist();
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

        // ---------- Bolsa ----------

        private void OnAugerGrabbed(ToolItem item)
        {
            Context.ReportProgress();
            if (Stage != SoilStage.Extract) return;
            Stage = SoilStage.Bag;
            SetTouchable(true, false);
            RefreshAssist();
        }

        private void OnBagFilled(HoldTarget target)
        {
            if (Stage != SoilStage.Bag) return;
            Context.ReportProgress();
            augerSoil.SetActive(false);
            bagSoil.SetActive(true);
            Stage = SoilStage.Seal;
            SetTouchable(false, true);
            RefreshAssist();
        }

        private void OnSealTouched()
        {
            if (Stage != SoilStage.Seal) return;
            Context.ReportProgress();
            sealedMark.SetActive(true);
            labelButton.gameObject.SetActive(true);
            Stage = SoilStage.Label;
            SetTouchable(false, false);
            RefreshAssist();
        }

        private void OnLabeled()
        {
            if (Stage != SoilStage.Label) return;
            hints.Hide();
            Context.ReportProgress();
            Context.Complete(labelEventId);
            labelButton.gameObject.SetActive(false);
            label.SetActive(true);
            Stage = SoilStage.Done;
            Finish();
        }

        /// <summary>
        /// Los disparadores de la bolsa solo existen en su paso: la física los avisa aunque el componente esté apagado, y
        /// acercar la punta antes de tiempo no debe llenarla.
        /// </summary>
        private void SetTouchable(bool fill, bool close)
        {
            bagFill.GetComponent<Collider>().enabled = fill;
            seal.GetComponent<Collider>().enabled = close;
        }

        // ---------- Asistencia ----------

        private void OnSweepAssisted(AssistTarget target)
        {
            target.Restart();
            if (Stage != SoilStage.Clear) return;
            foreach (LeafPile pile in leaves) pile.Sweep();
        }

        /// <summary>El gesto vale como girarlo derecho hasta la marca; se gira con una sola mano.</summary>
        private void OnDrillAssisted(AssistTarget target)
        {
            target.Restart();
            if (Stage == SoilStage.Drill) _boring.Finish();
        }

        /// <summary>El gesto saca el barreno, pasa la tierra a la bolsa y la cierra; queda pulsar «Etiquetado rápido».</summary>
        private void OnBagAssisted(AssistTarget target)
        {
            target.Restart();
            if (Stage == SoilStage.Extract)
            {
                auger.GoHome();
                OnAugerGrabbed(auger);
            }
            OnBagFilled(bagFill);
            OnSealTouched();
        }

        private void RefreshAssist()
        {
            // Las hojas que faltan brillan solo mientras toca despejar el punto.
            foreach (LeafPile pile in leaves) pile.SetMarked(Stage == SoilStage.Clear);
            if (sweepAssist != null) sweepAssist.enabled = Stage == SoilStage.Clear && LeavesLeft;
            if (drillAssist != null) drillAssist.enabled = Stage == SoilStage.Drill;
            if (bagAssist != null) bagAssist.enabled = Stage is SoilStage.Extract or SoilStage.Bag or SoilStage.Seal;
        }
    }
}
