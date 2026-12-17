using System;

namespace Sena.Core
{
    /// <summary>
    /// Encaje de una copa sobre un perno: solo encaja si la punta baja sobre él desde arriba, siguiendo su eje.
    /// Llegar de lado o apenas rozarlo no cuenta; al levantarla o salirse del eje se suelta.
    /// </summary>
    public sealed class SocketSeat
    {
        private enum Phase { Away, Lowering, Seated }

        private readonly float _depth;
        private readonly float _seatHeight;
        private Phase _phase = Phase.Away;
        private float _highest;

        /// <param name="depth">Cuánto debe bajar la punta, en metros, para encajar.</param>
        /// <param name="seatHeight">Altura sobre el perno a la que la copa ya lo cubre.</param>
        public SocketSeat(float depth, float seatHeight)
        {
            _depth = depth;
            _seatHeight = seatHeight;
        }

        public bool IsSeated => _phase == Phase.Seated;

        /// <param name="height">Altura de la punta sobre el perno, medida a lo largo de su eje.</param>
        /// <param name="aligned">La punta está sobre el eje del perno.</param>
        /// <returns>Si queda encajada.</returns>
        public bool Track(float height, bool aligned)
        {
            if (!aligned)
            {
                Release();
                return false;
            }
            switch (_phase)
            {
                case Phase.Away:
                    _phase = Phase.Lowering;
                    _highest = height;
                    break;
                case Phase.Lowering:
                    _highest = Math.Max(_highest, height);
                    if (height <= _seatHeight && _highest - height >= _depth) _phase = Phase.Seated;
                    break;
                case Phase.Seated:
                    // Levantarla la desencaja; desde ahí puede volver a bajar.
                    if (height > _seatHeight + _depth)
                    {
                        _phase = Phase.Lowering;
                        _highest = height;
                    }
                    break;
            }
            return IsSeated;
        }

        public void Release() => _phase = Phase.Away;
    }
}
