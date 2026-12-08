using System;
using System.Collections.Generic;
using Sena.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sena.Modulo.Sistemas
{
    /// <summary>Pantalla de arranque: cada renglón se mueve con una flecha hacia arriba o hacia abajo.</summary>
    public sealed class BootOrderView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI[] rows;
        [SerializeField] private Image[] frames;
        [SerializeField] private Sprite normalFrame;
        [Tooltip("Marca el renglón que se acaba de mover.")]
        [SerializeField] private Sprite movedFrame;
        [SerializeField] private SafeButton[] upButtons;
        [SerializeField] private SafeButton[] downButtons;
        [SerializeField] private SafeButton saveButton;
        [SerializeField] private string expectedFirst = "Memoria USB";

        private readonly List<string> _order = new List<string> { "Disco duro", "Red", "Memoria USB" };
        private Action[] _upHandlers;
        private Action[] _downHandlers;

        /// <summary>Entrega verdadero si el medio de instalación quedó de primero.</summary>
        public event Action<bool> Saved;

        private void Awake()
        {
            _upHandlers = new Action[rows.Length];
            _downHandlers = new Action[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                int row = i;
                upButtons[i].Clicked += _upHandlers[i] = () => Swap(row, row - 1);
                downButtons[i].Clicked += _downHandlers[i] = () => Swap(row, row + 1);
            }
            // El primero no puede subir más ni el último bajar más.
            upButtons[0].gameObject.SetActive(false);
            downButtons[rows.Length - 1].gameObject.SetActive(false);
            saveButton.Clicked += Save;
            Refresh();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                upButtons[i].Clicked -= _upHandlers[i];
                downButtons[i].Clicked -= _downHandlers[i];
            }
            saveButton.Clicked -= Save;
        }

        private void Swap(int from, int to)
        {
            (_order[to], _order[from]) = (_order[from], _order[to]);
            for (int i = 0; i < frames.Length; i++) frames[i].sprite = i == to ? movedFrame : normalFrame;
            Refresh();
        }

        private void Save() => Saved?.Invoke(_order[0] == expectedFirst);

        private void Refresh()
        {
            for (int i = 0; i < rows.Length; i++) rows[i].text = $"{i + 1}.  {_order[i]}";
        }
    }
}
