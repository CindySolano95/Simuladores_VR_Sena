using System;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Modulo.Sistemas
{
    /// <summary>
    /// Una de las fallas posibles dentro del equipo. La persona la señala y luego la resuelve;
    /// cada tipo define su propia solución.
    /// </summary>
    public abstract class HardwareAnomaly : MonoBehaviour
    {
        [SerializeField] private SafeButton pointButton;
        [Tooltip("Se ve solo cuando esta falla fue la elegida.")]
        [SerializeField] private GameObject faultVisual;
        [Tooltip("Se ve cuando el componente está bien.")]
        [SerializeField] private GameObject healthyVisual;
        [SerializeField] private GameObject repairContent;
        [SerializeField, TextArea] private string repairInstruction;

        public event Action<HardwareAnomaly> Pointed;
        public event Action Solved;

        public string RepairInstruction => repairInstruction;

        private void Awake() => pointButton.Clicked += Point;
        private void OnDestroy() => pointButton.Clicked -= Point;

        public void Prepare(bool faulty)
        {
            faultVisual.SetActive(faulty);
            if (healthyVisual != null) healthyVisual.SetActive(!faulty);
            SetPointable(false);
            repairContent.SetActive(false);
        }

        public void SetPointable(bool value) => pointButton.gameObject.SetActive(value);

        public void BeginRepair()
        {
            repairContent.SetActive(true);
            OnRepair();
        }

        protected abstract void OnRepair();

        protected void MarkSolved()
        {
            faultVisual.SetActive(false);
            if (healthyVisual != null) healthyVisual.SetActive(true);
            repairContent.SetActive(false);
            Solved?.Invoke();
        }

        private void Point() => Pointed?.Invoke(this);
    }
}
