using System;
using System.Collections;
using Autohand;
using Sena.Interaction;
using Sena.Runtime;
using TMPro;
using UnityEngine;

namespace Sena.Modulo.Agro
{
    /// <summary>
    /// Tarea 5: pesar cada cantina en la báscula de plataforma y pulsar «REGISTRAR»; la salida solo recibe las registradas.
    /// Con las tres registradas, la persona pasa a la mesa de lavado para el cierre común: guantes al contenedor rojo, lavar y
    /// dejar cada elemento en su silueta, y «Finalizar jornada».
    /// Una cantina sin registrar que se lleva a la salida suena, vibra en la mano y vuelve a su lugar; el error cuenta una vez.
    /// </summary>
    public sealed class MilkDispatchTask : WasteClosingTask
    {
        [SerializeField] private AgroParameters parameters;
        [Tooltip("Las tres cantinas, en el orden de sus eventos.")]
        [SerializeField] private MilkCan[] cans = Array.Empty<MilkCan>();
        [SerializeField] private DropZone scale;
        [SerializeField] private TMP_Text scaleScreen;
        [SerializeField] private SafeButton registerButton;
        [Tooltip("La salida: solo recibe las cantinas registradas.")]
        [SerializeField] private DropZone exit;
        [Tooltip("Dónde queda cada cantina despachada, en el orden de las cantinas. Así la salida queda libre para la siguiente.")]
        [SerializeField] private Transform[] dispatched = Array.Empty<Transform>();
        [Tooltip("Segundos que la cantina se ve en la salida antes de quedar despachada.")]
        [SerializeField, Min(0f)] private float dispatchDelay = 0.5f;
        [Tooltip("Opcional: el pitido de la báscula al registrar.")]
        [SerializeField] private AudioSource beep;
        [Tooltip("Opcional: el aviso sonoro de la salida. Sin sonido, el aviso igual se ve en el tablero.")]
        [SerializeField] private AudioSource refusal;
        [Tooltip("Dónde queda la persona para el cierre, junto a la mesa de lavado.")]
        [SerializeField] private TaskSpots closingSpots = new TaskSpots();
        [Tooltip("Lo que solo aparece al llegar a la mesa de lavado, como «Finalizar jornada».")]
        [SerializeField] private GameObject closingControls;
        [Tooltip("Segundos entre el último registro y el paso a la mesa de lavado, para ver el peso en la pantalla.")]
        [SerializeField, Min(0f)] private float closingDelay = 1.5f;

        [Header("Textos")]
        [SerializeField] private string emptyScreen = "0,0 kg";
        [SerializeField] private string weighedScreen = "{0:0.0} kg\nPeso detectado: pulsa REGISTRAR";
        [SerializeField] private string registeredScreen = "{0:0.0} kg\nRegistrado";
        [SerializeField, TextArea] private string refusalWarning = "Registra el peso antes de llevar la cantina a la salida.";

        private CanLedger _ledger;
        private Hand[] _holders;

        protected override bool IsDone => base.IsDone && _ledger.AllRegistered;

        protected override void OnBegin()
        {
            base.OnBegin();
            _ledger = new CanLedger(cans.Length);
            _holders = new Hand[cans.Length];
            scale.Placed += OnWeighed;
            scale.Removed += OnLifted;
            registerButton.Clicked += Register;
            exit.Placed += OnDispatched;
            if (closingControls != null) closingControls.SetActive(false);
            exit.Admits = item => IndexOf(item) is int can && can >= 0 && _ledger.IsRegistered(can);
            foreach (MilkCan can in cans)
            {
                can.item.Grabbed += OnCanGrabbed;
                can.item.Released += OnCanReleased;
            }
            Show(emptyScreen, 0f);
        }

        protected override void OnEnd(bool timeUp)
        {
            scale.Placed -= OnWeighed;
            scale.Removed -= OnLifted;
            registerButton.Clicked -= Register;
            exit.Placed -= OnDispatched;
            exit.Admits = null;
            foreach (MilkCan can in cans)
            {
                can.item.Grabbed -= OnCanGrabbed;
                can.item.Released -= OnCanReleased;
            }
            base.OnEnd(timeUp);
        }

        protected override void MarkPending()
        {
            base.MarkPending();
            for (int can = 0; can < cans.Length; can++)
                if (!_ledger.IsRegistered(can) && !Context.IsResolved(cans[can].eventId)) Context.Fail(cans[can].eventId, null);
        }

        protected override void Conclude()
        {
            base.Conclude();
            for (int can = 0; can < cans.Length; can++)
                if (!Context.IsResolved(cans[can].eventId)) Miss(cans[can].eventId, final: true);
        }

        private int IndexOf(ToolItem item) => Array.FindIndex(cans, c => c.item == item);

        private void OnWeighed(DropZone zone, ToolItem item)
        {
            int can = IndexOf(item);
            if (can < 0) return;
            Advance();
            _ledger.Weigh(can);
            Show(_ledger.IsRegistered(can) ? registeredScreen : weighedScreen, parameters.dispatch.KilogramsOf(can));
        }

        private void OnLifted(DropZone zone, ToolItem item)
        {
            int can = IndexOf(item);
            if (can < 0) return;
            _ledger.ClearScale(can);
            Show(emptyScreen, 0f);
        }

        private void Register()
        {
            int can = _ledger.Register();
            if (can < 0) return;
            Advance();
            if (beep != null && beep.clip != null) beep.Play();
            if (!Context.IsResolved(cans[can].eventId)) Context.Complete(cans[can].eventId);
            Show(registeredScreen, parameters.dispatch.KilogramsOf(can));
            if (_ledger.AllRegistered) StartCoroutine(GoToClosing());
        }

        private IEnumerator GoToClosing()
        {
            yield return Wait(closingDelay);
            if (closingControls != null) closingControls.SetActive(true);
            Context.MoveTo(closingSpots, null);
        }

        private void OnDispatched(DropZone zone, ToolItem item)
        {
            int can = IndexOf(item);
            if (can >= 0 && can < dispatched.Length) StartCoroutine(Dispatch(item, dispatched[can]));
        }

        /// <summary>La cantina registrada se ve un momento en la salida y pasa a su lugar de despacho, ya sin poder tomarla.</summary>
        private IEnumerator Dispatch(ToolItem item, Transform place)
        {
            yield return Wait(dispatchDelay);
            if (item.Zone != exit) yield break;
            item.SetGrabbable(false);
            item.SetHome(place);
            item.GoHome();
        }

        private void OnCanGrabbed(ToolItem item)
        {
            int can = IndexOf(item);
            if (can >= 0) _holders[can] = item.HoldingHand;
        }

        /// <summary>
        /// La salida misma no la recibe (ver <see cref="DropZone.Admits"/>); aquí se avisa si la soltó en ella sin registrar.
        /// El intento cuenta una sola vez por cantina.
        /// </summary>
        private void OnCanReleased(ToolItem item)
        {
            int can = IndexOf(item);
            if (can < 0 || !IsOverExit(item)) return;
            DispatchAnswer answer = _ledger.Dispatch(can);
            if (answer == DispatchAnswer.Accepted) return;
            if (refusal != null && refusal.clip != null) refusal.Play();
            Hand hand = _holders[can];
            if (hand != null) hand.PlayHapticVibration(parameters.dispatch.refusalBuzzSeconds, parameters.dispatch.refusalBuzzStrength);
            if (answer == DispatchAnswer.Refused) Context.Fail(cans[can].eventId, refusalWarning);
            else Context.Notify(refusalWarning);
        }

        private bool IsOverExit(ToolItem item)
        {
            // La caja de la salida puede estar girada con la parada: se mide contra su forma, no contra su caja del mundo.
            Vector3 point = item.transform.position;
            foreach (Collider area in exit.GetComponents<Collider>())
                if ((area.ClosestPoint(point) - point).sqrMagnitude < 0.0001f) return true;
            return false;
        }

        private void Show(string format, float kilograms)
        {
            if (scaleScreen != null) scaleScreen.text = string.Format(format, kilograms);
        }
    }

    /// <summary>Cantina de leche y el evento de su peso registrado.</summary>
    [Serializable]
    public sealed class MilkCan
    {
        public ToolItem item;
        public string eventId;
    }
}
