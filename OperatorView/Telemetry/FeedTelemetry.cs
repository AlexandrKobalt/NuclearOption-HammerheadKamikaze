using System;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Telemetry
{
    /// <summary>
    /// Collects real flight data for the operator feed that the vanilla HUD does not display
    /// (speed, altitude, climb rate, G, fuel gauge, throttle, heading are already on the HUD):
    /// endurance and range from the measured fuel burn, the nearest friendly airbase used as the
    /// "relay" with a terrain line-of-sight check, structural integrity, wind, time to ground,
    /// flight time and distance flown. Local player only; nothing is networked.
    /// </summary>
    internal sealed class FeedTelemetry
    {
        // Radio altitude above which the drone counts as flying, metres.
        private const float AirborneAltitude = 3f;

        private readonly Aircraft _aircraft;

        private readonly FuelFlowMeter _fuelFlow;
        private readonly RangeEstimator _range = new RangeEstimator();

        private float _baseTimer;
        private float _losTimer;
        private Airbase _base;

        private GlobalPosition _lastPosition;

        public FeedTelemetry(Aircraft aircraft)
        {
            _aircraft = aircraft;
            _fuelFlow = FuelFlowMeter.Watched = new FuelFlowMeter(aircraft);
            _lastPosition = aircraft.GlobalPosition();
            _baseTimer = 99f;
            _losTimer = 99f;
        }

        // ---- values refreshed by Update ----

        public float FuelFraction { get; private set; }
        /// <summary>Seconds the fuel lasts at the current fuel flow; negative if unknown.</summary>
        public float EnduranceSeconds { get; private set; } = -1f;
        /// <summary>Metres over the ground the fuel lasts, see <see cref="RangeEstimator"/>; negative if unknown or not flying.</summary>
        public float RangeMeters { get; private set; } = -1f;
        public bool Bingo { get; private set; }

        public bool HasBase { get; private set; }
        public string BaseName { get; private set; } = "NONE";
        public float BaseDistance { get; private set; }
        public bool HasLineOfSight { get; private set; } = true;
        /// <summary>How long the line of sight to the relay has been blocked, seconds.</summary>
        public float LineOfSightLostFor { get; private set; }

        /// <summary>1 = nothing detached, 0 = everything gone.</summary>
        public float Structure { get; private set; } = 1f;
        public bool IncomingMissile { get; private set; }

        /// <summary>Proper acceleration in g (about 1 in level flight).</summary>
        public float GLoad { get; private set; } = 1f;
        public float VerticalSpeed { get; private set; }
        public float RadarAlt { get; private set; }
        /// <summary>Seconds until ground contact at the current descent rate; negative if not descending.</summary>
        public float TimeToGround { get; private set; } = -1f;

        public float WindSpeed { get; private set; }
        /// <summary>Compass bearing the wind blows from, degrees.</summary>
        public float WindFrom { get; private set; }

        public float FlightTime { get; private set; }
        public float DistanceFlown { get; private set; }

        public void Update(float dt)
        {
            if (_aircraft == null)
            {
                return;
            }

            FlightTime += dt;

            // Global positions: the world is re-centred now and then, and transform positions jump with it.
            GlobalPosition position = _aircraft.GlobalPosition();
            DistanceFlown += (position - _lastPosition).magnitude;
            _lastPosition = position;

            UpdateMotion();
            UpdateFuel(dt);
            UpdateRelay(dt);
            UpdateMisc();
        }

        private void UpdateMotion()
        {
            Rigidbody rb = _aircraft.CockpitRB();
            VerticalSpeed = rb != null ? rb.linearVelocity.y : 0f;
            RadarAlt = _aircraft.radarAlt;

            if (VerticalSpeed < -3f && RadarAlt > 0f)
            {
                TimeToGround = RadarAlt / -VerticalSpeed;
            }
            else
            {
                TimeToGround = -1f;
            }

            try
            {
                if (_aircraft.pilots != null && _aircraft.pilots.Length > 0)
                {
                    // Same formula as the vanilla G indicator (GIndicators): acceleration plus gravity.
                    Vector3 proper = _aircraft.pilots[0].GetAccel() + Vector3.up;
                    GLoad = Mathf.Abs(Vector3.Dot(proper, _aircraft.transform.up));
                }
            }
            catch (Exception)
            {
                GLoad = 1f;
            }

            Vector3 wind = _aircraft.GetWindVelocity();
            wind.y = 0f;
            WindSpeed = wind.magnitude;
            WindFrom = WindSpeed > 0.05f
                ? Mathf.Repeat(Mathf.Atan2(wind.x, wind.z) * Mathf.Rad2Deg + 180f, 360f)
                : 0f;
        }

        private void UpdateFuel(float dt)
        {
            FuelFraction = Mathf.Clamp01(_aircraft.GetFuelLevel());

            Rigidbody body = _aircraft.CockpitRB();
            Vector3 velocity = body != null ? body.linearVelocity : Vector3.zero;
            velocity.y = 0f;

            float fuelLeft = SafeFuelQuantity();
            EnduranceSeconds = _fuelFlow.PerSecond > 1e-5f && fuelLeft > 0f ? fuelLeft / _fuelFlow.PerSecond : -1f;

            // On the ground there is no range to speak of.
            bool flying = _aircraft.radarAlt > AirborneAltitude;
            if (!flying)
            {
                _range.Reset();
            }
            else if (EnduranceSeconds > 0f)
            {
                _range.Update(dt, velocity.magnitude, _fuelFlow.PerSecond, fuelLeft);
            }

            RangeMeters = flying && EnduranceSeconds > 0f ? _range.Meters : -1f;

            // Bingo: not enough fuel to fly back to the relay base with a 25% reserve.
            Bingo = HasBase && RangeMeters >= 0f && RangeMeters < BaseDistance * 1.25f;
        }

        private void UpdateRelay(float dt)
        {
            _baseTimer += dt;
            if (_baseTimer >= 2f)
            {
                _baseTimer = 0f;
                _base = FindRelayBase();

                HasBase = _base != null;
                if (HasBase)
                {
                    string display = _base.SavedAirbase != null ? _base.SavedAirbase.DisplayName : null;
                    BaseName = string.IsNullOrEmpty(display) ? _base.name : display;
                }
                else
                {
                    BaseName = "NONE";
                }
            }

            if (!HasBase || _base == null)
            {
                HasLineOfSight = true;
                LineOfSightLostFor = 0f;
                return;
            }

            Vector3 basePosition = _base.center != null ? _base.center.position : _base.transform.position;
            BaseDistance = Vector3.Distance(_aircraft.transform.position, basePosition);

            _losTimer += dt;
            if (_losTimer >= 0.5f)
            {
                _losTimer = 0f;
                // Raise the base point a little so the runway surface itself does not block the ray.
                HasLineOfSight = !Physics.Linecast(_aircraft.transform.position, basePosition + Vector3.up * 15f, PhysicsLayers.StaticsMask);
            }

            LineOfSightLostFor = HasLineOfSight ? 0f : LineOfSightLostFor + dt;
        }

        /// <summary>
        /// The nearest friendly airbase. The game's own <c>TryGetNearestAirbase</c> also demands a suitable runway and
        /// reported nothing in practice; a relay needs no runway, so the airbases are scanned directly.
        /// </summary>
        private Airbase FindRelayBase()
        {
            Airbase best = null;
            int total = 0;
            int friendly = 0;
            var seen = new System.Text.StringBuilder();
            try
            {
                FactionHQ hq = _aircraft.NetworkHQ;
                float bestDistance = float.MaxValue;
                foreach (Airbase airbase in UnityEngine.Object.FindObjectsByType<Airbase>(FindObjectsSortMode.None))
                {
                    total++;
                    if (!_relayLogged && airbase != null)
                    {
                        seen.Append(' ').Append(airbase.name).Append('=')
                            .Append(airbase.CurrentHQ != null ? airbase.CurrentHQ.faction.factionName : "no faction")
                            .Append(airbase.disabled ? " (disabled);" : ";");
                    }

                    if (airbase == null || airbase.disabled || (hq != null && airbase.CurrentHQ != hq))
                    {
                        continue;
                    }

                    friendly++;
                    Vector3 position = airbase.center != null ? airbase.center.position : airbase.transform.position;
                    float distance = (position - _aircraft.transform.position).sqrMagnitude;
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = airbase;
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Relay base search failed: {ex.Message}");
            }

            if (!_relayLogged)
            {
                _relayLogged = true;
                Plugin.Log.LogInfo($"Relay base search: {total} airbases in the scene, {friendly} friendly to this drone, chosen '{(best != null ? best.name : "none")}'. Drone faction: {(_aircraft.NetworkHQ != null ? _aircraft.NetworkHQ.faction.factionName : "none")}. Airbases:{seen}");
            }

            return best;
        }

        private bool _relayLogged;

        private void UpdateMisc()
        {
            try
            {
                if (_aircraft.partDamageTracker != null)
                {
                    Structure = 1f - Mathf.Clamp01(_aircraft.partDamageTracker.GetDetachedRatio());
                }

                MissileWarning warningSystem = _aircraft.GetMissileWarningSystem();
                IncomingMissile = warningSystem != null && warningSystem.IsWarning();
            }
            catch (Exception)
            {
                IncomingMissile = false;
            }
        }

        private float SafeFuelQuantity()
        {
            try
            {
                return _aircraft.GetFuelQuantity();
            }
            catch (Exception)
            {
                return 0f;
            }
        }
    }
}
