using System.Collections;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>
    /// Lleva a la persona por todas las paradas, una tras otra, para revisar el espacio y medir el rendimiento.
    /// No evalúa ni guarda resultados: cuando haya tareas, lo reemplaza el flujo común de los módulos.
    /// </summary>
    public sealed class StationTour : MonoBehaviour
    {
        [SerializeField] private StationStop[] stops;
        [SerializeField] private DialogPanel dialog;
        [SerializeField] private PlayerRig player;
        [SerializeField] private ScreenFader fader;

        private const float SettleSeconds = 1f;
        private const string NextLabel = "Siguiente";

        public StationStop Current { get; private set; }

        private void OnEnable() => player.Calibrated += PlacePanel;
        private void OnDisable() => player.Calibrated -= PlacePanel;

        private IEnumerator Start()
        {
            dialog.Hide();
            fader.SetBlack();
            // Deja que el seguimiento del visor se estabilice antes de ubicar a la persona.
            yield return new WaitForSeconds(SettleSeconds);
            for (int i = 0; ; i = (i + 1) % stops.Length)
            {
                Arrive(stops[i]);
                yield return fader.FadeIn();
                yield return dialog.ShowAndWait($"Tarea {Current.Station} de 5", Current.Place, Current.Purpose, NextLabel);
                yield return fader.FadeOut();
            }
        }

        private void Arrive(StationStop stop)
        {
            Current = stop;
            player.MoveTo(stop.PlayerSpot);
            PlacePanel();
        }

        private void PlacePanel()
        {
            if (Current != null) dialog.MoveTo(Current.PanelSpot, player.EyeHeight);
        }
    }
}
