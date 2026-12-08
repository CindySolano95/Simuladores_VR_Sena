using System.Collections;
using TMPro;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Panel que espera a que la persona pulse su botón.</summary>
    public abstract class ActionPanel : FloatingPanel
    {
        [SerializeField] private SafeButton button;
        [SerializeField] private TextMeshProUGUI buttonLabel;

        private bool _accepted;

        private void Awake() => button.Clicked += Accept;
        private void OnDestroy() => button.Clicked -= Accept;

        public void Accept() => _accepted = true;

        protected IEnumerator WaitForAction(string action)
        {
            buttonLabel.text = action;
            _accepted = false;
            Reveal();
            while (!_accepted) yield return null;
            Hide();
        }
    }
}
