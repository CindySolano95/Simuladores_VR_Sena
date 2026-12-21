using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>Un sitio donde se detiene la persona: dónde queda ella, dónde el panel y qué se dice al llegar.</summary>
    public sealed class StationStop : MonoBehaviour
    {
        [SerializeField, Range(1, 5)] private int station = 1;
        [SerializeField] private string place;
        [SerializeField, TextArea] private string purpose;
        [SerializeField] private Transform playerSpot;
        [SerializeField] private Transform panelSpot;

        /// <summary>Tarea del módulo a la que pertenece, de 1 a 5.</summary>
        public int Station => station;
        public string Place => place;
        public string Purpose => purpose;
        public Transform PlayerSpot => playerSpot;
        public Transform PanelSpot => panelSpot;
    }
}
