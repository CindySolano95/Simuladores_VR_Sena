using System.Collections;
using TMPro;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Primer contacto: bienvenida, código del aspirante (solo lectura) e idioma.</summary>
    public sealed class WelcomePanel : ActionPanel
    {
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI body;
        [SerializeField] private TextMeshProUGUI code;
        [SerializeField] private SafeButton languageButton;
        [SerializeField] private TextMeshProUGUI languageLabel;
        [SerializeField] private TextMeshProUGUI languageNote;

        private void OnEnable() => languageButton.Clicked += ShowLanguageNote;
        private void OnDisable() => languageButton.Clicked -= ShowLanguageNote;

        public IEnumerator ShowAndWait(InductionDefinition data, string candidate, string action)
        {
            title.text = data.welcomeTitle;
            body.text = data.welcomeText;
            code.text = candidate;
            languageLabel.text = data.language;
            languageNote.text = data.languageNote;
            languageNote.gameObject.SetActive(false);
            return WaitForAction(action);
        }

        private void ShowLanguageNote() => languageNote.gameObject.SetActive(true);
    }
}
