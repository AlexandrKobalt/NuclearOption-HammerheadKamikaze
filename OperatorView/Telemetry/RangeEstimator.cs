using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Telemetry
{
    /// <summary>
    /// How far the fuel lasts, from ground speed and fuel flow averaged over the same stretch of flight.
    /// The momentary values make the number jump in every dive, climb and turn.
    /// </summary>
    internal sealed class RangeEstimator
    {
        // Time constant of the average, seconds.
        private const float Window = 20f;

        private float _elapsed;
        private float _speed;
        private float _flow;

        /// <summary>Metres over the ground; negative if unknown.</summary>
        public float Meters { get; private set; } = -1f;

        public void Reset()
        {
            _elapsed = 0f;
            _speed = 0f;
            _flow = 0f;
            Meters = -1f;
        }

        /// <param name="groundSpeed">Metres per second.</param>
        /// <param name="fuelFlow">Fuel per second, same units as <paramref name="fuelLeft"/>.</param>
        public void Update(float dt, float groundSpeed, float fuelFlow, float fuelLeft)
        {
            if (dt > 0f)
            {
                // A plain mean until the window fills, so the first readings do not start from zero.
                _elapsed = Mathf.Min(_elapsed + dt, Window);
                float weight = Mathf.Min(dt / _elapsed, 1f);
                _speed += (groundSpeed - _speed) * weight;
                _flow += (fuelFlow - _flow) * weight;
            }

            Meters = _flow > 1e-5f ? fuelLeft / _flow * _speed : -1f;
        }
    }
}
