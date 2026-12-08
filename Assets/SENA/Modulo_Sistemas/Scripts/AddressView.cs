using System;
using Sena.Runtime;
using TMPro;
using UnityEngine;

namespace Sena.Modulo.Sistemas
{
    /// <summary>Teclado numérico para escribir la dirección IP. El comienzo ya viene escrito.</summary>
    public sealed class AddressView : MonoBehaviour
    {
        private const int MaxLength = 15;

        [SerializeField] private TextMeshProUGUI display;
        [SerializeField] private SafeButton[] keys;
        [SerializeField] private string symbols = "123456789.0";
        [SerializeField] private SafeButton deleteButton;
        [SerializeField] private SafeButton confirmButton;
        [SerializeField] private string prefix = "192.168.";

        private Action[] _handlers;
        private string _typed = string.Empty;

        public event Action<string> Confirmed;

        private void Awake()
        {
            _handlers = new Action[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                char symbol = symbols[i];
                _handlers[i] = () => Type(symbol);
                keys[i].Clicked += _handlers[i];
            }
            deleteButton.Clicked += Delete;
            confirmButton.Clicked += Confirm;
            Refresh();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < keys.Length; i++) keys[i].Clicked -= _handlers[i];
            deleteButton.Clicked -= Delete;
            confirmButton.Clicked -= Confirm;
        }

        private void Type(char symbol)
        {
            if (prefix.Length + _typed.Length < MaxLength) _typed += symbol;
            Refresh();
        }

        private void Delete()
        {
            if (_typed.Length > 0) _typed = _typed.Substring(0, _typed.Length - 1);
            Refresh();
        }

        private void Confirm() => Confirmed?.Invoke(prefix + _typed);
        private void Refresh() => display.text = prefix + _typed + "_";
    }
}
