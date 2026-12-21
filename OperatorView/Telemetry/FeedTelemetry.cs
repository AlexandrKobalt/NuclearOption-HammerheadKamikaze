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
        private readonly Aircraft _aircraft;

        private float _fuelSampleTimer;
        private float _fuelPrevQuantity;
        private float _burnRate;
        private float _smoothedSpeed;

        private float _baseTimer;
        private float _losTimer;
        private Airbase _base;

        private Vector3 _lastPosition;

        public FeedTelemetry(Aircraft aircraft)
        {
            _aircraft = aircraft;
            _fuelPrevQuantity = SafeFuelQuantity();
            _lastPosition = aircraft.transform.position;
            _smoothedSpeed = Mathf.Max(aircraft.speed, 0f);
            _baseTimer = 99f;
            _losTimer = 99f;
        }

        // ---- values refreshed by Update ----

        public float FuelFraction { get; private set; }
        /// <summary>Seconds of flight left at the current burn rate; negative if unknown.</summary>
        public float EnduranceSeconds { get; private set; } = -1f;
        /// <summary>Metres that can still be flown at the current speed; negative if unknown.</summary>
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

            Vector3 position = _aircraft.transform.position;
            DistanceFlown += Vector3.Distance(position, _lastPosition);
            _lastPosition = position;

            _smoothedSpeed = Mathf.Lerp(_smoothedSpeed, Mathf.Max(_aircraft.speed, 0f), 1f - Mathf.Exp(-dt * 0.5f));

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

            _fuelSampleTimer += dt;
            if (_fuelSampleTimer >= 1f)
            {
                float quantity = SafeFuelQuantity();
                float burned = (_fuelPrevQuantity - quantity) / _fuelSampleTimer;
                _fuelPrevQuantity = quantity;
                _fuelSampleTimer = 0f;

                // Negative means refuelling; ignore. Smooth so throttle changes do not make the number jump.
                if (burned >= 0f)
                {
                    _burnRate = _burnRate <= 0f ? burned : Mathf.Lerp(_burnRate, burned, 0.25f);
                }
            }

            float fuelLeft = SafeFuelQuantity();
            if (_burnRate > 1e-5f && fuelLeft > 0f)
            {
                EnduranceSeconds = fuelLeft / _burnRate;
                RangeMeters = EnduranceSeconds * _smoothedSpeed;
            }
            else
            {
                EnduranceSeconds = -1f;
                RangeMeters = -1f;
            }

            // Bingo: not enough fuel to fly back to the relay base with a 25% reserve.
            Bingo = false;
            if (HasBase && EnduranceSeconds > 0f && _smoothedSpeed > 15f)
            {
                float timeHome = BaseDistance / _smoothedSpeed;
                Bingo = EnduranceSeconds < timeHome * 1.25f;
            }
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
            try
            {
                FactionHQ hq = _aircraft.NetworkHQ;
                float bestDistance = float.MaxValue;
                foreach (Airbase airbase in UnityEngine.Object.FindObjectsByType<Airbase>(FindObjectsSortMode.None))
                {
                    total++;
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
                Plugin.Log.LogInfo($"Relay base search: {total} airbases in the scene, {friendly} friendly to this drone, chosen '{(best != null ? best.name : "none")}'.");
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
