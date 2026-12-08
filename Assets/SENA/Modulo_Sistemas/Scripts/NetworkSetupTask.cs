using System.Collections;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sena.Modulo.Sistemas
{
    /// <summary>Tarea 2: energía segura, pulsera al chasis, USB, arranque, dirección IP, planilla y orden.</summary>
    public sealed class NetworkSetupTask : TaskController
    {
        private const float AnimationStep = 0.03f;
        private const float ConnectedSeconds = 1f;

        private const string SafeOutlet = "SIS.T2.E01";
        private const string ConnectPower = "SIS.T2.E02";
        private const string GroundStrap = "SIS.T2.E03";
        private const string StaticRisk = "SIS.T2.E04";
        private const string InsertUsb = "SIS.T2.E05";
        private const string BootOrder = "SIS.T2.E06";
        private const string TypeAddress = "SIS.T2.E07";
        private const string FillRecord = "SIS.T2.E08";
        private const string StoreTools = "SIS.T2.E09";

        [Header("Objetos")]
        [SerializeField] private ToolItem plug;
        [SerializeField] private ToolItem strapClip;
        [SerializeField] private ToolItem usb;
        [SerializeField] private DropZone safeOutlet;
        [SerializeField] private DropZone[] unsafeOutlets;
        [SerializeField] private DropZone chassisGround;
        [SerializeField] private DropZone usbPort;
        [SerializeField] private DropZone toolbox;
        [SerializeField] private int toolsToStore = 3;
        [SerializeField] private Highlighter toolboxHighlight;
        [SerializeField] private Highlighter plugHighlight;
        [SerializeField] private Highlighter clipHighlight;
        [SerializeField] private Highlighter usbHighlight;

        [Header("Pantalla del equipo")]
        [SerializeField] private TextMeshProUGUI screenMessage;
        [SerializeField] private Image networkStatus;
        [SerializeField] private Sprite validatingIcon;
        [SerializeField] private Sprite connectedIcon;
        [SerializeField] private GameObject progressRoot;
        [SerializeField] private Image progress;
        [SerializeField] private BootOrderView bootView;
        [SerializeField] private AddressView addressView;
        [SerializeField] private ServiceRecordView recordView;
        [SerializeField] private SafeButton finishButton;
        [SerializeField] private string expectedAddress = "192.168.1.10";
        [SerializeField] private float installSeconds = 5f;
        [SerializeField] private float validationSeconds = 2.5f;

        private bool _powered;
        private bool _usbReady;
        private bool _bootShown;

        private void Start()
        {
            finishButton.gameObject.SetActive(false);
            ShowOnly(null, "Equipo sin energía.");
        }

        protected override void OnBegin()
        {
            safeOutlet.Placed += OnSafeOutlet;
            foreach (DropZone outlet in unsafeOutlets) outlet.Placed += OnUnsafeOutlet;
            chassisGround.Placed += OnGrounded;
            usbPort.Placed += OnUsbPlaced;
            toolbox.Placed += OnToolStored;
            bootView.Saved += OnBootSaved;
            addressView.Confirmed += OnAddressConfirmed;
            recordView.Recorded += OnRecorded;
            finishButton.Clicked += OnFinishPressed;
            toolbox.IsOpen = false;
            ShowOnly(null, "Equipo sin energía.\nConecta el enchufe en la toma más segura.");
        }

        protected override void OnEnd(bool timeUp)
        {
            safeOutlet.Placed -= OnSafeOutlet;
            foreach (DropZone outlet in unsafeOutlets) outlet.Placed -= OnUnsafeOutlet;
            chassisGround.Placed -= OnGrounded;
            usbPort.Placed -= OnUsbPlaced;
            toolbox.Placed -= OnToolStored;
            bootView.Saved -= OnBootSaved;
            addressView.Confirmed -= OnAddressConfirmed;
            recordView.Recorded -= OnRecorded;
            finishButton.Clicked -= OnFinishPressed;
        }

        public override void ShowHint(string eventId)
        {
            switch (eventId)
            {
                case SafeOutlet: plugHighlight.Show(true); break;
                case GroundStrap: clipHighlight.Show(true); break;
                case InsertUsb: usbHighlight.Show(true); break;
                case StoreTools: toolboxHighlight.Show(true); break;
            }
        }

        private void OnSafeOutlet(DropZone zone, ToolItem item)
        {
            plugHighlight.Show(false);
            Context.Complete(SafeOutlet);
            Context.Complete(ConnectPower);
            _powered = true;
            screenMessage.text = "Equipo con energía.\nConecta la pulsera al chasis e inserta la memoria USB.";
            ShowBootWhenReady();
        }

        private void OnUnsafeOutlet(DropZone zone, ToolItem item)
        {
            Context.Fail(SafeOutlet, null);
            Context.Fail(ConnectPower, "El equipo no enciende. Busca una toma más segura.");
            StartCoroutine(Return(item));
        }

        private static IEnumerator Return(ToolItem item)
        {
            yield return new WaitForSeconds(0.8f);
            if (!item.IsHeld) item.GoHome();
        }

        private void OnGrounded(DropZone zone, ToolItem item)
        {
            clipHighlight.Show(false);
            Context.Complete(GroundStrap);
            Context.Complete(StaticRisk);
        }

        private void OnUsbPlaced(DropZone zone, ToolItem item)
        {
            if (_usbReady) return;
            if (!Context.IsResolved(GroundStrap))
            {
                Context.Fail(StaticRisk, null);
                FailOutcome outcome = Context.Fail(GroundStrap,
                    "Se detecta riesgo de descarga estática; esto podría dañar los circuitos.");
                if (outcome == FailOutcome.Warned)
                {
                    StartCoroutine(Return(item));
                    return;
                }
            }
            usbHighlight.Show(false);
            item.SetGrabbable(false);
            _usbReady = true;
            Context.Complete(InsertUsb);
            ShowBootWhenReady();
        }

        private void ShowBootWhenReady()
        {
            if (!_powered || !_usbReady || _bootShown) return;
            _bootShown = true;
            ShowOnly(bootView.gameObject, "BIOS · Orden de arranque\nEl equipo debe iniciar desde la memoria USB.");
        }

        private void OnBootSaved(bool correct)
        {
            if (correct) Context.Complete(BootOrder);
            else if (Context.Fail(BootOrder, "El equipo no encontró el instalador. Revisa cuál va de primero.") == FailOutcome.Warned) return;
            StartCoroutine(Install());
        }

        private IEnumerator Install()
        {
            ShowOnly(progressRoot, "Instalando el sistema operativo…");
            for (float time = 0f; time < installSeconds; time += AnimationStep)
            {
                progress.fillAmount = time / installSeconds;
                yield return Wait(AnimationStep);
            }
            Context.ReportProgress();
            ShowOnly(addressView.gameObject, string.Empty);
        }

        private void OnAddressConfirmed(string address)
        {
            if (address == expectedAddress) Context.Complete(TypeAddress);
            else if (Context.Fail(TypeAddress, "La dirección no coincide con la orden de servicio.") == FailOutcome.Warned) return;
            StartCoroutine(Validate());
        }

        private IEnumerator Validate()
        {
            ShowOnly(null, "Validando conexión…");
            networkStatus.sprite = validatingIcon;
            networkStatus.gameObject.SetActive(true);
            for (float time = 0f; time < validationSeconds; time += AnimationStep)
            {
                networkStatus.transform.Rotate(0f, 0f, -360f * AnimationStep);
                yield return Wait(AnimationStep);
            }
            networkStatus.transform.localRotation = Quaternion.identity;
            networkStatus.sprite = connectedIcon;
            screenMessage.text = "Conectado";
            Context.ReportProgress();
            yield return Wait(ConnectedSeconds);
            ShowOnly(recordView.gameObject, string.Empty);
        }

        private void OnRecorded(bool correct)
        {
            if (correct) Context.Complete(FillRecord);
            else if (Context.Fail(FillRecord, "Compara la planilla con la orden de servicio.") == FailOutcome.Warned) return;
            ShowOnly(null, "Servicio registrado.\nGuarda el material en la caja de herramientas.");
            usb.SetGrabbable(true);
            toolbox.IsOpen = true;
            finishButton.gameObject.SetActive(true);
        }

        private void OnToolStored(DropZone zone, ToolItem item)
        {
            if (zone.Count < toolsToStore)
            {
                Context.ReportProgress();
                return;
            }
            toolboxHighlight.Show(false);
            Context.Complete(StoreTools);
            Finish();
        }

        private void OnFinishPressed()
        {
            FailOutcome outcome = Context.Fail(StoreTools, "Aún hay material sobre el escritorio del cliente.");
            if (outcome == FailOutcome.Warned) toolboxHighlight.Show(true);
            else Finish();
        }

        private void ShowOnly(GameObject view, string message)
        {
            screenMessage.text = message;
            networkStatus.gameObject.SetActive(false);
            progressRoot.SetActive(view == progressRoot);
            bootView.gameObject.SetActive(view == bootView.gameObject);
            addressView.gameObject.SetActive(view == addressView.gameObject);
            recordView.gameObject.SetActive(view == recordView.gameObject);
        }
    }
}
