namespace Sena.Core
{
    /// <summary>
    /// Recuerda qué se señalaba al empezar a pulsar y solo deja trabajar sobre eso hasta soltar:
    /// pasar el rayo por otro objeto con el gatillo sostenido no lo elige.
    /// </summary>
    public sealed class PressOwner<T> where T : class
    {
        private T _owner;
        private bool _wasPressed;

        /// <summary>Lo que siga pulsado desde antes no cuenta: hay que soltar y volver a pulsar.</summary>
        public void Forget()
        {
            _owner = null;
            _wasPressed = true;
        }

        /// <summary>Devuelve el objeto sobre el que se trabaja en este momento, o nulo.</summary>
        public T Track(T pointed, bool pressed)
        {
            if (!pressed) _owner = null;
            else if (!_wasPressed) _owner = pointed;
            _wasPressed = pressed;
            return _owner != null && ReferenceEquals(_owner, pointed) ? _owner : null;
        }
    }
}
