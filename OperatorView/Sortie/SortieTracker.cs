using System;
using HammerheadKamikaze.Core;
using HammerheadKamikaze.OperatorView.Ui;
using HammerheadKamikaze.Warhead;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Sortie
{
    /// <summary>
    /// The record of one drone's sortie, from the first time the player takes it over: flight figures, how the link
    /// was lost and what the drone damaged. It is its own object, so it keeps counting while the player looks from an
    /// external camera, and only the last drone flown is kept.
    /// </summary>
    internal sealed class SortieTracker : MonoBehaviour
    {
        private Aircraft _drone;
        private PersistentID _id;
        private FactionHQ _faction;
        private KamikazeWarheadWeapon _warhead;
        private FlightMeter _flight;
        private bool _started;
        private float _lostTime = -1f;
        private GlobalPosition _lostPosition;

        public static SortieTracker Current { get; private set; }

        public Aircraft Drone
        {
            get { return _drone; }
        }

        /// <summary>Since the first movement, seconds.</summary>
        public float FlightTime
        {
            get { return _flight.Time; }
        }

        public float Distance
        {
            get { return _flight.Distance; }
        }

        public float MaxSpeed { get; private set; }
        public float Fuel { get; private set; }
        /// <summary>Height above ground at the last moment of the link, metres.</summary>
        public float AltitudeAboveGround { get; private set; }
        public string Grid { get; private set; } = "--";
        /// <summary>Who shot the drone down, null if the game credits nobody.</summary>
        public string Killer { get; private set; }
        public SortieDamage Damage { get; } = new SortieDamage();

        public bool Detonated
        {
            get { return (object)_warhead != null && (_warhead.HasDetonated || _warhead.DetonationRequested); }
        }

        /// <summary>The warhead went off on a drone that was already shot down.</summary>
        public bool DetonatedAfterLoss
        {
            get { return (object)_warhead != null && _warhead.DetonatedAfterLoss; }
        }

        public string Yield
        {
            get { return (object)_warhead != null ? _warhead.Tier.YieldNumber + " " + _warhead.Tier.YieldUnit : null; }
        }

        /// <summary>The record of <paramref name="drone"/>: the running one, or a new one.</summary>
        public static SortieTracker For(Aircraft drone)
        {
            if (Current != null && Current._drone == drone)
            {
                return Current;
            }

            Discard();
            Current = new GameObject("HK_SortieTracker").AddComponent<SortieTracker>();
            Current.Initialize(drone);
            return Current;
        }

        /// <summary>Ends the running record, if any.</summary>
        public static void Discard()
        {
            SortieTracker tracker = Current;
            Current = null;
            if (tracker != null)
            {
                // Destroyed at the end of the frame, until then it must do nothing.
                tracker.enabled = false;
                Destroy(tracker.gameObject);
            }
        }

        private void Initialize(Aircraft drone)
        {
            _drone = drone;
            _id = drone.persistentID;
            _faction = drone.NetworkHQ;
            _flight = new FlightMeter(drone.GlobalPosition());
            Track();
        }

        private void Update()
        {
            try
            {
                Track();
            }
            catch (Exception ex)
            {
                OperatorViewSession.Fail(ex);
            }
        }

        private void Track()
        {
            if (_lostTime >= 0f)
            {
                return;
            }

            if (_warhead == null && KamikazeWarheadWeapon.TryGet(_drone, out KamikazeWarheadWeapon warhead))
            {
                _warhead = warhead;
            }

            if (_drone == null || _drone.disabled || Detonated)
            {
                Lose();
                return;
            }

            GlobalPosition position = _drone.GlobalPosition();
            // Flight time runs from the first movement, not from the wait on the ground.
            _flight.Update(position, _started ? Time.deltaTime : 0f);
            _started |= _drone.speed > 3f;
            MaxSpeed = Mathf.Max(MaxSpeed, _drone.speed);
            Fuel = Mathf.Clamp01(_drone.GetFuelLevel());
            AltitudeAboveGround = Mathf.Max(0f, _drone.radarAlt);
            _lostPosition = position;
        }

        private void Lose()
        {
            _lostTime = Time.time;
            try
            {
                Grid = SceneSingleton<DynamicMap>.i.gridLabels.GetGridPosition(_lostPosition) ?? "--";
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Sortie report: no map grid for the impact point: {ex.Message}");
            }
        }

        // ---- damage, from the patches ----

        /// <summary>Server (and single player): the game credits damage to <paramref name="dealer"/>.</summary>
        public void DamageCredited(Unit unit, PersistentID dealer)
        {
            if (dealer == _id && unit != null && unit.persistentID != _id)
            {
                Damage.Hit(unit, _faction);
            }
        }

        /// <summary>
        /// A remote client is not told who did the damage: what is damaged inside the blast while its shockwave
        /// travels is counted as the drone's.
        /// </summary>
        public void DamageSeen(Unit unit)
        {
            if (!NetworkRole.IsRemoteClient || !Detonated || unit == null || unit.persistentID == _id || (object)_warhead == null)
            {
                return;
            }

            // Cube-root scaling of blast reach, generous on purpose; the shockwave moves at 340 m/s.
            float radius = 40f * Mathf.Pow(_warhead.Tier.YieldKg, 1f / 3f);
            if ((_lostTime >= 0f && Time.time - _lostTime > radius / 340f + 3f)
                || (unit.GlobalPosition() - _lostPosition).sqrMagnitude > radius * radius)
            {
                return;
            }

            Damage.Hit(unit, _faction);
        }

        public void UnitKilled(PersistentID killer, PersistentID killed)
        {
            if (killed == _id)
            {
                if (killer != _id && UnitRegistry.TryGetPersistentUnit(killer, out PersistentUnit attacker))
                {
                    Killer = TextFormat.Truncate(TextFormat.Clean(attacker.unitName), 32);
                }

                return;
            }

            Damage.Destroyed(killed, killer == _id, _faction);
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }
    }
}
