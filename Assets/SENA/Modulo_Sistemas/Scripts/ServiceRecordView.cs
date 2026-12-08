using System;
using Sena.Runtime;
using TMPro;
using UnityEngine;

namespace Sena.Modulo.Sistemas
{
    /// <summary>Planilla digital: la fecha y la hora ya están; se eligen el equipo y su dirección IP.</summary>
    public sealed class ServiceRecordView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI dateLabel;
        [SerializeField] private TextMeshProUGUI timeLabel;
        [SerializeField] private ChoiceGroup device;
        [SerializeField] private ChoiceGroup address;
        [SerializeField] private SafeButton recordButton;

        public event Action<bool> Recorded;

        private void Awake()
        {
            device.Changed += Refresh;
            address.Changed += Refresh;
            recordButton.Clicked += Record;
        }

        private void OnEnable()
        {
            DateTime now = DateTime.Now;
            dateLabel.text = now.ToString("dd'/'MM'/'yyyy");
            timeLabel.text = now.ToString("HH':'mm");
            Refresh();
        }

        private void OnDestroy()
        {
            device.Changed -= Refresh;
            address.Changed -= Refresh;
            recordButton.Clicked -= Record;
        }

        private void Record() => Recorded?.Invoke(device.IsCorrect && address.IsCorrect);
        private void Refresh() => recordButton.Interactable = device.HasSelection && address.HasSelection;
    }
}
