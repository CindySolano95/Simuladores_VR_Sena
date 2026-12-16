using System;
using Sena.Runtime;
using TMPro;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>Planilla de selección, sin teclado. El botón se habilita al llenar todos los campos; fecha y hora se llenan solas.</summary>
    public sealed class RecordForm : MonoBehaviour
    {
        [SerializeField] private ChoiceGroup[] fields = Array.Empty<ChoiceGroup>();
        [Tooltip("Opcional: muestra la fecha y la hora del registro.")]
        [SerializeField] private TextMeshProUGUI stampLabel;
        [Tooltip("Opcional: si está vacío, la tarea decide cuándo usar la planilla.")]
        [SerializeField] private SafeButton recordButton;

        public event Action Changed;
        public event Action Recorded;

        public bool IsComplete => Array.TrueForAll(fields, f => f.HasSelection);
        public bool IsCorrect => Array.TrueForAll(fields, f => f.IsCorrect);

        private void Awake()
        {
            foreach (ChoiceGroup field in fields) field.Changed += OnChanged;
            if (recordButton != null) recordButton.Clicked += Record;
        }

        private void OnDestroy()
        {
            foreach (ChoiceGroup field in fields) field.Changed -= OnChanged;
            if (recordButton != null) recordButton.Clicked -= Record;
        }

        private void OnEnable()
        {
            if (stampLabel != null) stampLabel.text = DateTime.Now.ToString("dd'/'MM'/'yyyy   HH':'mm");
            Refresh();
        }

        private void OnChanged()
        {
            Refresh();
            Changed?.Invoke();
        }

        private void Refresh()
        {
            if (recordButton != null) recordButton.Interactable = IsComplete;
        }

        private void Record() => Recorded?.Invoke();
    }
}
