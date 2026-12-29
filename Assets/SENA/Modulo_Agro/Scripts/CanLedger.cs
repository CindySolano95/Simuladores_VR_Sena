using System;

namespace Sena.Modulo.Agro
{
    /// <summary>Lo que pasa al dejar una cantina en la salida.</summary>
    public enum DispatchAnswer
    {
        /// <summary>Ya se registró: la salida la recibe.</summary>
        Accepted,
        /// <summary>Sin registrar y por primera vez: se avisa, vibra y cuenta el intento.</summary>
        Refused,
        /// <summary>Sin registrar, otra vez: la salida la sigue rechazando sin volver a contar el error.</summary>
        RefusedAgain
    }

    /// <summary>
    /// El pesaje de las cantinas, sin Unity: cuál está en la báscula, cuáles se registraron y cuáles ya se intentaron
    /// despachar sin registrar. Las cantinas se nombran por su número, de 0 en adelante.
    /// </summary>
    public sealed class CanLedger
    {
        private readonly bool[] _registered;
        private readonly bool[] _refused;

        public CanLedger(int cans)
        {
            if (cans <= 0) throw new ArgumentOutOfRangeException(nameof(cans));
            _registered = new bool[cans];
            _refused = new bool[cans];
        }

        public int Count => _registered.Length;
        /// <summary>La cantina sobre la báscula, o -1 si está vacía.</summary>
        public int OnScale { get; private set; } = -1;
        public bool AllRegistered => Array.TrueForAll(_registered, r => r);

        public bool IsRegistered(int can) => _registered[can];

        public void Weigh(int can) => OnScale = can;

        public void ClearScale(int can)
        {
            if (OnScale == can) OnScale = -1;
        }

        /// <summary>Registra la cantina de la báscula. Devuelve cuál, o -1 si no había ninguna o ya estaba registrada.</summary>
        public int Register()
        {
            if (OnScale < 0 || _registered[OnScale]) return -1;
            _registered[OnScale] = true;
            return OnScale;
        }

        public DispatchAnswer Dispatch(int can)
        {
            if (_registered[can]) return DispatchAnswer.Accepted;
            if (_refused[can]) return DispatchAnswer.RefusedAgain;
            _refused[can] = true;
            return DispatchAnswer.Refused;
        }
    }
}
