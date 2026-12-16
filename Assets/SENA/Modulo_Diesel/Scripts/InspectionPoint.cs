using System;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>Manguera o conexión que se revisa señalándola con el puntero. Al hacerlo queda marcada como «Revisado».</summary>
    public sealed class InspectionPoint : MonoBehaviour
    {
        [SerializeField] private SafeButton button;
        [SerializeField] private GameObject checkedMark;

        public event Action Checked;

        public bool IsChecked { get; private set; }

        private void Awake()
        {
            button.Clicked += Check;
            checkedMark.SetActive(false);
        }

        private void OnDestroy() => button.Clicked -= Check;

        private void Check()
        {
            if (IsChecked) return;
            IsChecked = true;
            button.gameObject.SetActive(false);
            checkedMark.SetActive(true);
            Checked?.Invoke();
        }
    }
}
