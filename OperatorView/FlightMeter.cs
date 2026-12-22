namespace HammerheadKamikaze.OperatorView
{
    /// <summary>
    /// Time and distance of a flight. The HUD counts from the connection, the sortie report from the first movement: each
    /// has its own meter.
    /// </summary>
    internal sealed class FlightMeter
    {
        // Global positions: the world is re-centred on the camera now and then, transform positions jump with it.
        private GlobalPosition _last;

        public FlightMeter(GlobalPosition start)
        {
            _last = start;
        }

        /// <summary>Seconds.</summary>
        public float Time { get; private set; }
        /// <summary>Metres.</summary>
        public float Distance { get; private set; }

        /// <param name="dt">Seconds to add, 0 while the clock does not run.</param>
        public void Update(GlobalPosition position, float dt)
        {
            Time += dt;
            Distance += (position - _last).magnitude;
            _last = position;
        }
    }
}
