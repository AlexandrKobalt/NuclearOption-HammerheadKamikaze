using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Telemetry
{
    /// <summary>
    /// The drone's fuel flow, taken from the draws the engines make (see <c>Patches.FuelDrawPatch</c>): about once a
    /// second each engine takes its current consumption from the tanks. Sampling the tank level instead would now and
    /// then catch no draw or two of them and make the number jump.
    /// </summary>
    internal sealed class FuelFlowMeter
    {
        private readonly Aircraft _aircraft;
        private float _drawTime = -1f;
        private float _previousDrawTime = -1f;
        private float _drawn;

        public FuelFlowMeter(Aircraft aircraft)
        {
            _aircraft = aircraft;
        }

        /// <summary>The meter the patch reports to: the one of the drone being flown.</summary>
        public static FuelFlowMeter Watched { get; set; }

        /// <summary>Fuel per second, in tank units; negative until two draws have been seen.</summary>
        public float PerSecond { get; private set; } = -1f;

        public void Record(Aircraft aircraft, float amount)
        {
            if (aircraft != _aircraft)
            {
                return;
            }

            // Engines of one aircraft draw in the same physics step: their amounts add up to one batch.
            float time = Time.timeSinceLevelLoad;
            if (time != _drawTime)
            {
                _previousDrawTime = _drawTime;
                _drawTime = time;
                _drawn = 0f;
            }

            _drawn += amount;
            if (_previousDrawTime >= 0f)
            {
                PerSecond = _drawn / (_drawTime - _previousDrawTime);
            }
        }
    }
}
