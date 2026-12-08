using System.Collections;
using Sena.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sena.Runtime
{
    /// <summary>Resultado del módulo: afinidad, nivel, fortaleza y oportunidades, en lenguaje positivo.</summary>
    public sealed class ResultPanel : ActionPanel
    {
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private Image ring;
        [SerializeField] private TextMeshProUGUI percent;
        [SerializeField] private Image chip;
        [SerializeField] private TextMeshProUGUI level;
        [SerializeField] private TextMeshProUGUI strength;
        [SerializeField] private TextMeshProUGUI growth;
        [SerializeField] private TextMeshProUGUI note;
        [SerializeField] private Sprite high;
        [SerializeField] private Sprite medium;
        [SerializeField] private Sprite low;

        public IEnumerator ShowAndWait(ModuleDefinition module, ScoreReport report, string action)
        {
            title.text = "Tu jornada como " + char.ToLowerInvariant(module.role[0]) + module.role.Substring(1);
            ring.fillAmount = (float)report.Index / 100f;
            percent.text = ResultText.Number(report.Index) + " %";
            chip.sprite = report.Level == AffinityLevel.High ? high : report.Level == AffinityLevel.Medium ? medium : low;
            level.text = ResultText.LevelName(report.Level);
            strength.text = ResultText.Strength(report);
            growth.text = ResultText.Growth(report);
            note.text = module.closing;
            return WaitForAction(action);
        }
    }
}
