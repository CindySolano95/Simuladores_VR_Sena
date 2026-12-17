using System;
using System.Collections;
using System.Linq;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using TMPro;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>
    /// Tarea 3: elegir la llave, limpiar, soltar los pernos en orden y con la llave derecha, revisar la junta,
    /// guardar las piezas y etiquetarlas.
    /// </summary>
    public sealed class ValveCoverTask : TaskController
    {
        private const string ChooseWrench = "MOT.T3.E01";
        private const string Clean = "MOT.T3.E02";
        private const string Order = "MOT.T3.E03";
        private const string KeepVertical = "MOT.T3.E04";
        private const string CheckGasket = "MOT.T3.E05";
        private const string StoreParts = "MOT.T3.E06";
        private const string LabelParts = "MOT.T3.E07";

        [SerializeField] private DieselParameters parameters;
        [SerializeField] private HintLights hints;

        [Header("Llaves y limpieza")]
        [SerializeField] private ToolItem wrench;
        [SerializeField] private ToolItem wrongWrench;
        [Tooltip("Contacto de la llave de otra medida con los pernos. Nunca avanza.")]
        [SerializeField] private HoldTarget wrongContact;
        [SerializeField] private RubSurface dirt;
        [SerializeField] private ToolItem airGun;
        [SerializeField] private GameObject airJet;

        [Header("Pernos")]
        [Tooltip("Por posición: fila del frente de izquierda a derecha y luego la de atrás.")]
        [SerializeField] private HoldTarget[] bolts = Array.Empty<HoldTarget>();
        [SerializeField] private TextMeshProUGUI[] numbers = Array.Empty<TextMeshProUGUI>();
        [SerializeField] private GameObject[] storedBolts = Array.Empty<GameObject>();
        [Tooltip("Silueta de la llave que marca el perno que sigue y el giro.")]
        [SerializeField] private Transform guide;

        [Header("Tapa y junta")]
        [SerializeField] private ToolItem cover;
        [SerializeField] private DropZone tray;
        [SerializeField] private GameObject gasketRoot;
        [SerializeField] private SafeButton[] gasketSpots = Array.Empty<SafeButton>();
        [SerializeField, Min(0)] private int wornSpot;

        [Header("Cierre")]
        [SerializeField] private TouchTarget lid;
        [SerializeField] private Transform lidHinge;
        [SerializeField] private GameObject closingRoot;
        [SerializeField] private SafeButton labelButton;
        [SerializeField] private GameObject label;
        [SerializeField] private SafeButton finishButton;

        private HoldTarget[] _sequence = Array.Empty<HoldTarget>();
        private Action[] _pointed = Array.Empty<Action>();
        private bool _coverLifted;
        private bool _lidClosed;

        /// <summary>Perno que sigue en el orden indicado, o nada si ya salieron todos.</summary>
        private HoldTarget Next => Array.Find(_sequence, b => !b.IsComplete);

        private void Start()
        {
            _sequence = parameters.cover.looseningOrder.Select(i => bolts[i]).ToArray();
            for (int i = 0; i < _sequence.Length; i++) numbers[Array.IndexOf(bolts, _sequence[i])].text = (i + 1).ToString();
            foreach (GameObject bolt in storedBolts) bolt.SetActive(false);
            guide.gameObject.SetActive(false);
            airJet.SetActive(false);
            gasketRoot.SetActive(false);
            closingRoot.SetActive(false);
            label.SetActive(false);
            tray.IsOpen = false;
        }

        protected override void OnBegin()
        {
            cover.SetGrabbable(false);
            LetWrenchesReachBolts(true);
            wrench.Grabbed += OnWrenchGrabbed;
            wrongContact.Gate = RejectWrench;
            dirt.Cleaned += OnCleaned;
            airGun.Grabbed += OnAirGrabbed;
            airGun.Released += OnAirReleased;
            foreach (HoldTarget bolt in bolts)
            {
                bolt.Gate = CanLoosen;
                bolt.Completed += OnLoosened;
                bolt.Tilted += OnTilted;
            }
            cover.Grabbed += OnCoverGrabbed;
            tray.Placed += OnCoverStored;
            _pointed = gasketSpots.Select((_, i) => (Action)(() => OnGasketPointed(i))).ToArray();
            for (int i = 0; i < gasketSpots.Length; i++) gasketSpots[i].Clicked += _pointed[i];
            lid.Touched += OnLidTouched;
            labelButton.Clicked += OnLabelPressed;
            finishButton.Clicked += OnFinishPressed;
        }

        protected override void OnEnd(bool timeUp)
        {
            LetWrenchesReachBolts(false);
            wrench.Grabbed -= OnWrenchGrabbed;
            wrongContact.Gate = null;
            dirt.Cleaned -= OnCleaned;
            airGun.Grabbed -= OnAirGrabbed;
            airGun.Released -= OnAirReleased;
            foreach (HoldTarget bolt in bolts)
            {
                bolt.Gate = null;
                bolt.Completed -= OnLoosened;
                bolt.Tilted -= OnTilted;
            }
            cover.Grabbed -= OnCoverGrabbed;
            tray.Placed -= OnCoverStored;
            for (int i = 0; i < gasketSpots.Length; i++) gasketSpots[i].Clicked -= _pointed[i];
            lid.Touched -= OnLidTouched;
            labelButton.Clicked -= OnLabelPressed;
            finishButton.Clicked -= OnFinishPressed;
        }

        public override void ShowHint(string eventId) => hints.Show(eventId);

        /// <summary>
        /// Las cabezas de los pernos quedan por debajo del punto más alto de la tapa, dentro de su colisionador:
        /// mientras dura la tarea las llaves lo atraviesan para que el dado asiente sobre el perno.
        /// </summary>
        private void LetWrenchesReachBolts(bool reach)
        {
            Collider[] coverColliders = cover.GetComponentsInChildren<Collider>(true);
            foreach (ToolItem tool in new[] { wrench, wrongWrench })
                foreach (Collider own in tool.GetComponentsInChildren<Collider>(true))
                    foreach (Collider blocker in coverColliders)
                        Physics.IgnoreCollision(own, blocker, reach);
        }

        private void Advance()
        {
            hints.Hide();
            Context.ReportProgress();
        }

        /// <summary>Registra lo que falta. Verdadero si es el primer aviso y la persona todavía puede corregir.</summary>
        private bool MustCorrect(string eventId, string warning) =>
            !Context.IsResolved(eventId) && Context.Fail(eventId, warning) == FailOutcome.Warned;

        // ---------- Llave y limpieza ----------

        private void OnWrenchGrabbed(ToolItem item)
        {
            if (Context.IsResolved(ChooseWrench)) return;
            Advance();
            Context.Complete(ChooseWrench);
            ShowNext();
        }

        private bool RejectWrench(HoldTarget contact)
        {
            Context.Fail(ChooseWrench, "Medida incorrecta. Busca la llave milimétrica para no dañar la cabeza del perno.");
            StartCoroutine(TakeBack(wrongWrench));
            return false;
        }

        private static IEnumerator TakeBack(ToolItem item)
        {
            yield return null;
            item.Drop();
            item.GoHome();
        }

        private void OnAirGrabbed(ToolItem item) => airJet.SetActive(true);
        private void OnAirReleased(ToolItem item) => airJet.SetActive(false);

        private void OnCleaned(RubSurface surface)
        {
            Advance();
            Context.Complete(Clean);
        }

        // ---------- Pernos ----------

        /// <summary>Revisa la limpieza y el orden al apoyar la llave en un perno.</summary>
        private bool CanLoosen(HoldTarget bolt)
        {
            if (MustCorrect(Clean, "La suciedad externa puede contaminar el aceite y los componentes internos.")) return false;
            return bolt == Next || !MustCorrect(Order, "Sigue el orden de los números: la silueta marca el perno que sigue.");
        }

        private void OnTilted(HoldTarget bolt)
        {
            if (MustCorrect(KeepVertical, "¡Atención! Mantén la herramienta vertical y sigue el ritmo de giro indicado por la silueta " +
                                          "para asegurar la integridad de la rosca.")) return;
            foreach (HoldTarget item in bolts) item.RequireVertical = false;
        }

        private void OnLoosened(HoldTarget bolt)
        {
            Advance();
            bolt.gameObject.SetActive(false);
            storedBolts[Array.IndexOf(bolts, bolt)].SetActive(true);
            ShowNext();
            if (Next != null) return;

            Context.Complete(Order);
            Context.Complete(KeepVertical);
            cover.SetGrabbable(true);
            tray.IsOpen = true;
            Context.Notify("Retira la tapa con cuidado y llévala a la bandeja de piezas.");
        }

        private void ShowNext()
        {
            HoldTarget next = Next;
            guide.gameObject.SetActive(next != null);
            if (next != null) guide.SetPositionAndRotation(next.transform.position, next.transform.rotation);
        }

        // ---------- Tapa y junta ----------

        private void OnCoverGrabbed(ToolItem item)
        {
            if (_coverLifted) return;
            _coverLifted = true;
            Advance();
            gasketRoot.SetActive(true);
            Context.Notify("Verifica el estado de la junta: señala la zona con la marca roja.");
        }

        private void OnGasketPointed(int spot)
        {
            if (spot != wornSpot && MustCorrect(CheckGasket, "Esa zona de la junta está en buen estado. Busca la marca roja.")) return;
            Advance();
            gasketRoot.SetActive(false);
            Context.Complete(CheckGasket);
        }

        private void OnCoverStored(DropZone zone, ToolItem item)
        {
            Advance();
            Context.Complete(StoreParts);
            closingRoot.SetActive(true);
            labelButton.Interactable = false;
            Context.Notify("Baja la tapa de la bandeja con la mano para que las piezas no se mezclen.");
        }

        // ---------- Cierre ----------

        private void OnLidTouched()
        {
            if (_lidClosed || !tray.Contains(cover)) return;
            _lidClosed = true;
            Advance();
            StartCoroutine(CloseLid());
        }

        private IEnumerator CloseLid()
        {
            Quaternion open = lidHinge.localRotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
            {
                lidHinge.localRotation = Quaternion.Slerp(open, Quaternion.identity, t);
                yield return null;
            }
            lidHinge.localRotation = Quaternion.identity;
            labelButton.Interactable = true;
        }

        private void OnLabelPressed()
        {
            Advance();
            labelButton.Interactable = false;
            label.SetActive(true);
            Context.Complete(LabelParts);
        }

        private void OnFinishPressed()
        {
            if (MustCorrect(CheckGasket, "Falta verificar el estado de la junta: señala la marca roja.")) return;
            if (MustCorrect(LabelParts, "Falta el etiquetado: cierra la bandeja y etiqueta las piezas para no perder la trazabilidad.")) return;
            Finish();
        }
    }
}
