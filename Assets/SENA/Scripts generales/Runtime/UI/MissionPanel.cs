using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Llegada al módulo: rol, misión y recorrido de estaciones.</summary>
    public sealed class MissionPanel : ActionPanel
    {
        [SerializeField] private TextMeshProUGUI kicker;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI body;
        [SerializeField] private TextMeshProUGUI controls;
        [SerializeField] private TextMeshProUGUI[] places;
        [SerializeField] private TextMeshProUGUI[] details;

        public IEnumerator ShowAndWait(ModuleDefinition module, IReadOnlyList<TaskDefinition> stations)
        {
            kicker.text = "Módulo · " + module.title;
            title.text = "Tu rol: " + module.role;
            body.text = module.mission;
            controls.text = module.controls;
            for (int i = 0; i < places.Length; i++)
            {
                places[i].text = stations[i].place;
                details[i].text = stations[i].placeDetail;
            }
            return WaitForAction(module.startLabel);
        }
    }
}
