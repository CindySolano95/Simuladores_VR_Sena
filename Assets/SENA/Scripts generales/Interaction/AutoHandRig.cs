using System;
using System.Collections;
using System.Collections.Generic;
using Autohand;
using Sena.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using Hand = Autohand.Hand;

namespace Sena.Interaction
{
    /// <summary>Conecta el flujo común con el jugador de Auto Hand.</summary>
    public sealed class AutoHandRig : PlayerRig
    {
        [SerializeField] private AutoHandPlayer player;

        [Header("Altura y calibración")]
        [Tooltip("Altura de ojos, sobre el piso virtual, con la que la mesa queda cómoda de pie o sentado.")]
        [SerializeField] private float comfortableEyes = 1.4f;
        [Tooltip("Segundos que se sostienen los botones A y X para calibrar.")]
        [SerializeField] private float calibrationHold = 3f;
        [Tooltip("Por debajo de esta altura de ojos se sube a la persona hasta la altura cómoda: el piso del visor no es creíble o, en estaciones de pie, la persona está sentada.")]
        [SerializeField] private float lowestCredibleEyes = 1f;
        [Tooltip("Cuánto debe subir la altura reportada para retirar el ajuste; evita saltos por movimientos normales.")]
        [SerializeField] private float recoveryRise = 0.15f;

        [Header("Frente")]
        [Tooltip("Todas las estaciones quedan hacia el mismo lado del cuarto real. Apagado: cada una queda hacia donde la persona esté mirando al llegar.")]
        [SerializeField] private bool keepRealFront;

        private static readonly WaitForSeconds CheckInterval = new WaitForSeconds(0.5f);
        private static readonly WaitForSeconds SettleTime = new WaitForSeconds(1f);
        private readonly List<XRInputSubsystem> _tracking = new List<XRInputSubsystem>();
        private InputAction _menu;
        private Coroutine _check;
        private Coroutine _arrival;
        private HeldChord _calibration;
        private Transform _spot;
        private float _lift;

        public override event Action MenuPressed;
        public override event Action Calibrated;

        public override float EyeHeight => ReportedEyes + _lift;
        public Transform Head => player.headCamera.transform;

        private static bool IsCalibrated => VisitSession.HeightOffset.HasValue;

        /// <summary>Al abrir una escena el visor tarda en decir dónde está la cabeza: mientras tanto queda en el origen.</summary>
        private bool IsTracked => Mathf.Abs(ReportedEyes) > 0.01f;

        private float ReportedEyes => player.headCamera.transform.position.y - player.trackingContainer.position.y;

        private void OnEnable()
        {
            _menu = new InputAction("Menu", InputActionType.Button, "<XRController>{LeftHand}/menuButton");
            _menu.performed += OnMenu;
            _menu.Enable();
            _calibration = new HeldChord(this, calibrationHold, "<XRController>{LeftHand}/primaryButton", "<XRController>{RightHand}/primaryButton");
            _calibration.Started += OnCalibrationStarted;
            _calibration.Completed += Calibrate;
            SubsystemManager.GetSubsystems(_tracking);
            foreach (XRInputSubsystem tracking in _tracking) tracking.trackingOriginUpdated += OnRecentered;
        }

        private void OnDisable()
        {
            _menu.performed -= OnMenu;
            _menu.Dispose();
            _calibration.Dispose();
            foreach (XRInputSubsystem tracking in _tracking) tracking.trackingOriginUpdated -= OnRecentered;
            _check = null;
            _arrival = null;
        }

        /// <summary>Al volver a ponerse el visor, el origen o el piso pueden haber cambiado.</summary>
        private void OnApplicationFocus(bool focused)
        {
            if (focused && isActiveAndEnabled) StartCoroutine(AdjustWhenSettled());
        }

        private IEnumerator AdjustWhenSettled()
        {
            RequestFloorOrigin();
            yield return SettleTime;
            AdjustHeight();
        }

        private void OnCalibrationStarted() => Vibrate(0.08f, 0.3f);

        /// <summary>Centra a la persona frente a la estación y deja sus ojos a la altura cómoda. Vale durante toda la visita.</summary>
        private void Calibrate()
        {
            if (_spot == null) return;
            VisitSession.HeightOffset = comfortableEyes - ReportedEyes;
            VisitSession.RealFront = null;
            MoveTo(_spot);
            Vibrate(0.3f, 0.8f);
            Calibrated?.Invoke();
        }

        /// <summary>La persona centró la vista con el botón del visor: su frente es el nuevo.</summary>
        private void OnRecentered(XRInputSubsystem tracking)
        {
            VisitSession.RealFront = null;
            if (keepRealFront && _spot != null) _arrival ??= StartCoroutine(PlaceWhenTracked());
        }

        private void OnMenu(InputAction.CallbackContext context) => MenuPressed?.Invoke();

        private void Start()
        {
            // Las zonas invisibles no deben tapar los objetos que la mano intenta tomar.
            player.handLeft.highlighter.highlightQuery = QueryTriggerInteraction.Ignore;
            player.handRight.highlighter.highlightQuery = QueryTriggerInteraction.Ignore;
            // El puntero de Auto Hand solo registra los lienzos la primera vez; al reiniciar la escena hay que repetirlo.
            foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
                if (canvas.renderMode == RenderMode.WorldSpace) canvas.worldCamera = HandCanvasPointer.UICamera;
        }

        /// <summary>Ubica a la persona en la estación, con su altura real y sin importar hacia dónde incline la cabeza.</summary>
        public override void MoveTo(Transform target)
        {
            Transform head = player.headCamera.transform;
            // Sin desplazamiento artificial, el cuerpo físico no debe caer ni ser empujado.
            player.body.isKinematic = true;
            player.SetPosition(target.position, head.rotation);
            player.AddRotation(Quaternion.Euler(0f, TurnTo(target), 0f));
            _spot = target;
            if (IsTracked) VisitSession.RealFront = Mathf.DeltaAngle(player.trackingContainer.eulerAngles.y, target.eulerAngles.y);
            else if (keepRealFront) _arrival ??= StartCoroutine(PlaceWhenTracked());
            AdjustHeight();
        }

        /// <summary>Giro que deja la estación al frente: el frente real ya conocido o, si no hay, hacia donde mira la persona.</summary>
        private float TurnTo(Transform target)
        {
            float front = keepRealFront && VisitSession.RealFront.HasValue
                ? player.trackingContainer.eulerAngles.y + VisitSession.RealFront.Value
                : HeadYaw(player.headCamera.transform);
            return target.eulerAngles.y - front;
        }

        private IEnumerator PlaceWhenTracked()
        {
            // Un cuadro de espera deja que el visor entregue la postura que corresponde al nuevo origen.
            do yield return null; while (!IsTracked);
            _arrival = null;
            MoveTo(_spot);
            // Los paneles se ubican con la altura de la persona, que recién ahora se conoce.
            Calibrated?.Invoke();
        }

        private void AdjustHeight()
        {
            if (_spot == null) return;
            RequestFloorOrigin();
            if (IsCalibrated) SetLift(VisitSession.HeightOffset.Value);
            else SetLift(ReportedEyes < lowestCredibleEyes ? comfortableEyes - ReportedEyes : 0f);
            Debug.Log($"Altura de ojos reportada: {ReportedEyes:0.00} m; ajuste: {_lift:0.00} m; origen: {OriginName()}");
        }

        /// <summary>Sube o baja a la persona sin mover la escena. El ajuste automático se retira cuando el visor reporta un piso creíble.</summary>
        private void SetLift(float lift)
        {
            _lift = lift;
            Vector3 origin = player.trackingContainer.position;
            player.trackingContainer.position = new Vector3(origin.x, _spot.position.y + lift, origin.z);
            if (lift != 0f && !IsCalibrated) _check ??= StartCoroutine(WaitForCredibleFloor());
        }

        private IEnumerator WaitForCredibleFloor()
        {
            while (_lift != 0f && !IsCalibrated)
            {
                yield return CheckInterval;
                // Al ajustar, la altura reportada era la cómoda menos lo que se subió.
                float before = comfortableEyes - _lift;
                if (!IsCalibrated && ReportedEyes >= Mathf.Max(lowestCredibleEyes, before + recoveryRise)) SetLift(0f);
            }
            _check = null;
        }

        private void RequestFloorOrigin()
        {
            SubsystemManager.GetSubsystems(_tracking);
            foreach (XRInputSubsystem tracking in _tracking)
                if (tracking.running && tracking.GetTrackingOriginMode() != TrackingOriginModeFlags.Floor)
                    tracking.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
        }

        private string OriginName() => _tracking.Count > 0 ? _tracking[0].GetTrackingOriginMode().ToString() : "sin visor";

        private static float HeadYaw(Transform head)
        {
            Vector3 forward = head.forward;
            // Al mirar casi vertical, la coronilla indica mejor el frente.
            if (Mathf.Abs(forward.y) > 0.9f) forward = forward.y > 0f ? -head.up : head.up;
            return Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        }

        public override void Vibrate(float seconds = 0.15f, float amplitude = 0.6f)
        {
            player.handLeft.PlayHapticVibration(seconds, amplitude);
            player.handRight.PlayHapticVibration(seconds, amplitude);
        }

        public Hand OtherHand(Hand hand) => hand == player.handLeft ? player.handRight : player.handLeft;
    }
}
