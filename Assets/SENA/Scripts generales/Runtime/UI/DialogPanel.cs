using System.Collections;
using TMPro;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Antetítulo, título, texto y un botón. Sirve para las instrucciones y los mensajes.</summary>
    public sealed class DialogPanel : ActionPanel
    {
        [SerializeField] private TextMeshProUGUI kicker;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI body;

        public IEnumerator ShowAndWait(string overline, string heading, string text, string action)
        {
            kicker.text = overline;
            title.text = heading;
            body.text = text;
            return WaitForAction(action);
        }
    }
}
