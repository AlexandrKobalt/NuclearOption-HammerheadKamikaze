using System;
using System.Collections.Generic;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Telemetry
{
    /// <summary>
    /// Turns real flight events into picture interference for the operator feed.
    /// Strong sources (full-strength glitching): high G load, a fast descent (especially close to the
    /// ground) and structural damage, scaled by how hard the hit was. Weak sources (cosmetic atmosphere,
    /// capped low so they never distract from the situation): an incoming missile warning and the
    /// terrain blocking the line of sight to the relay base.
    /// </summary>
    internal sealed class FeedInterference : IDisposable
    {
        public enum Cause
        {
            None,
            GLoad,
            Descent,
            Terrain,
            Damage,
            Threat,
            Relay
        }

        private const float GStart = 4.5f;
        private const float GFull = 10f;
        private const float SinkStart = 25f;
        private const float SinkFull = 90f;
        private const float WeakCap = 0.18f;
        private const float RiseRate = 7f;
        private const float FallRate = 1.4f;

        private readonly Aircraft _aircraft;
        private readonly List<UnitPart> _subscribed = new List<UnitPart>(64);

        private float _damagePulse;
        private bool _impulse;

        public FeedInterference(Aircraft aircraft)
        {
            _aircraft = aircraft;
            try
            {
                foreach (UnitPart part in aircraft.GetAllParts())
                {
                    if (part == null)
                    {
                        continue;
                    }

                    part.onApplyDamage += OnPartDamaged;
                    _subscribed.Add(part);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Operator feed: could not subscribe to part damage: {ex.Message}");
            }
        }

        /// <summary>Current picture degradation, 0 (clean) to 1 (almost gone).</summary>
        public float Level { get; private set; }

        /// <summary>Source with the largest contribution right now.</summary>
        public Cause Dominant { get; private set; }

        /// <summary>True when the dominant source is one of the strong ones, so a caption is worth showing.</summary>
        public bool IsStrong => Level > 0.3f && Dominant != Cause.None && Dominant != Cause.Threat && Dominant != Cause.Relay;

        public static string Label(Cause cause)
        {
            switch (cause)
            {
                case Cause.GLoad: return "G-LOAD";
                case Cause.Descent: return "RAPID DESCENT";
                case Cause.Terrain: return "TERRAIN PROXIMITY";
                case Cause.Damage: return "STRUCTURAL DAMAGE";
                case Cause.Threat: return "THREAT WARNING";
                case Cause.Relay: return "RELAY OBSTRUCTED";
                default: return "NOMINAL";
            }
        }

        /// <summary>Returns true once after a sudden jump in interference (used for a crackle sound).</summary>
        public bool ConsumeImpulse()
        {
            bool value = _impulse;
            _impulse = false;
            return value;
        }

        public void Update(FeedTelemetry tele, float dt)
        {
            float sensitivity = ModConfig.InterferenceSensitivity.Value;
            if (sensitivity <= 0f)
            {
                Level = 0f;
                Dominant = Cause.None;
                return;
            }

            // --- strong sources ---
            float gLevel = Smooth((tele.GLoad - GStart) / (GFull - GStart));

            float sink = Mathf.Max(0f, -tele.VerticalSpeed);
            float descent = Smooth((sink - SinkStart) / (SinkFull - SinkStart)) * 0.7f;
            float terrain = 0f;
            if (tele.TimeToGround >= 0f && tele.TimeToGround < 5f && sink > 15f)
            {
                terrain = Smooth((5f - tele.TimeToGround) / 5f) * Smooth((sink - 15f) / 40f);
            }

            _damagePulse = Mathf.MoveTowards(_damagePulse, 0f, dt / 1.6f);
            float damage = Mathf.Max(_damagePulse, (1f - tele.Structure) * 0.45f);

            // --- weak, cosmetic sources ---
            float threat = tele.IncomingMissile ? 0.14f : 0f;
            float relay = 0f;
            if (tele.HasBase && !tele.HasLineOfSight && tele.LineOfSightLostFor > 1f)
            {
                relay = 0.1f + 0.08f * Mathf.Clamp01((tele.BaseDistance - 6000f) / 10000f);
            }

            Cause best = Cause.None;
            float target = 0f;
            Consider(ref best, ref target, Cause.GLoad, gLevel);
            Consider(ref best, ref target, Cause.Descent, descent);
            Consider(ref best, ref target, Cause.Terrain, terrain);
            Consider(ref best, ref target, Cause.Damage, damage);
            Consider(ref best, ref target, Cause.Threat, Mathf.Min(threat, WeakCap));
            Consider(ref best, ref target, Cause.Relay, Mathf.Min(relay, WeakCap));

            target = Mathf.Clamp01(target * sensitivity);

            if (target - Level > 0.3f)
            {
                _impulse = true;
            }

            Level = target > Level
                ? Mathf.MoveTowards(Level, target, RiseRate * dt)
                : Mathf.MoveTowards(Level, target, FallRate * dt);

            Dominant = Level > 0.01f ? best : Cause.None;
        }

        public void Dispose()
        {
            foreach (UnitPart part in _subscribed)
            {
                if (part != null)
                {
                    part.onApplyDamage -= OnPartDamaged;
                }
            }

            _subscribed.Clear();
        }

        private void OnPartDamaged(UnitPart.OnApplyDamage info)
        {
            float total = info.pierceDamage + info.blastDamage + info.fireDamage + info.impactDamage;
            if (total < 0.5f && !info.detached)
            {
                return;
            }

            // Part hit points are 100, so 50+ in one hit is a heavy blow; losing a part is always severe.
            float severity = Mathf.Clamp01(total / 50f);
            if (info.detached)
            {
                severity = Mathf.Max(severity, 0.85f);
            }

            _damagePulse = Mathf.Max(_damagePulse, 0.2f + 0.8f * severity);
        }

        private static void Consider(ref Cause best, ref float bestValue, Cause cause, float value)
        {
            if (value > bestValue)
            {
                bestValue = value;
                best = cause;
            }
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
