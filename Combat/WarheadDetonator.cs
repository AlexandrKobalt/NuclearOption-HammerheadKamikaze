using HammerheadKamikaze.Components;
using HarmonyLib;
using NuclearOption.Networking;
using UnityEngine;

namespace HammerheadKamikaze.Combat
{
    /// <summary>
    /// Server-side warhead detonation. The explosion is a real game <see cref="Missile"/> (a conventional bomb
    /// warhead) spawned at the impact point and detonated immediately: that gives the native networked effects,
    /// the shockwave and fragmentation, and credits every kill to the drone's owner.
    /// </summary>
    internal static class WarheadDetonator
    {
        private static readonly AccessTools.FieldRef<Missile, float> BlastYieldField =
            AccessTools.FieldRefAccess<Missile, float>("blastYield");

        private static MissileDefinition _referenceMissile;
        private static float _referenceForYield = -1f;
        private static bool _referenceLookupFailed;

        public static bool IsServer
        {
            get
            {
                return NetworkManagerNuclearOption.i != null && NetworkManagerNuclearOption.i.Server.Active;
            }
        }

        /// <summary>
        /// Detonates the warhead at <paramref name="position"/> and destroys the carrier.
        /// Returns false when nothing happened (not the server, already detonated, not armed).
        /// </summary>
        public static bool Detonate(KamikazeWarheadWeapon warhead, Vector3 position, Vector3 normal, bool hitArmor, bool hitTerrain)
        {
            if (warhead == null || warhead.HasDetonated || !warhead.IsArmed || !IsServer)
            {
                return false;
            }

            Aircraft aircraft = warhead.attachedUnit as Aircraft;
            if (aircraft == null)
            {
                return false;
            }

            // Mark first: the explosion below can trigger further collision / fragmentation callbacks.
            warhead.MarkDetonated();

            try
            {
                SpawnBlast(aircraft, position, normal, hitArmor, hitTerrain);
            }
            catch (System.Exception ex)
            {
                Plugin.Log.LogError($"Warhead blast failed: {ex}");
            }

            DestroyCarrier(aircraft);
            return true;
        }

        private static void SpawnBlast(Aircraft aircraft, Vector3 position, Vector3 normal, bool hitArmor, bool hitTerrain)
        {
            MissileDefinition reference = GetReferenceMissile();
            if (reference == null)
            {
                return;
            }

            if (normal.sqrMagnitude < 0.0001f)
            {
                normal = Vector3.up;
            }

            Missile blast = NetworkSceneSingleton<Spawner>.i.SpawnMissile(
                reference, position, Quaternion.LookRotation(normal), Vector3.zero, null, aircraft);

            BlastYieldField(blast) = ModConfig.BlastYieldKg.Value;
            blast.Arm();
            blast.Detonate(normal, hitArmor, hitTerrain);
        }

        private static void DestroyCarrier(Aircraft aircraft)
        {
            if (aircraft == null)
            {
                return;
            }

            if (aircraft.cockpit != null)
            {
                aircraft.cockpit.TakeDamage(0f, 1000000f, 1f, 0f, 0f, PersistentID.None);
            }

            aircraft.DisableUnit();
        }

        /// <summary>
        /// Picks the conventional missile / bomb whose blast yield is closest to the configured one, on the same
        /// side of the 200 kg threshold (above it the explosion effect carries a Shockwave component).
        /// </summary>
        private static MissileDefinition GetReferenceMissile()
        {
            float wanted = ModConfig.BlastYieldKg.Value;
            if (_referenceMissile != null && Mathf.Approximately(_referenceForYield, wanted))
            {
                return _referenceMissile;
            }

            if (_referenceLookupFailed && Mathf.Approximately(_referenceForYield, wanted))
            {
                return null;
            }

            _referenceForYield = wanted;
            _referenceMissile = null;
            _referenceLookupFailed = false;

            bool wantShockwave = wanted > 200f;
            float bestDelta = float.MaxValue;
            foreach (MissileDefinition definition in Encyclopedia.i.missiles)
            {
                if (definition == null || definition.unitPrefab == null)
                {
                    continue;
                }

                Missile prefab = definition.unitPrefab.GetComponent<Missile>();
                if (prefab == null || definition.unitPrefab.GetComponent<Rigidbody>() == null)
                {
                    continue;
                }

                WeaponInfo info = prefab.GetWeaponInfo();
                if (info != null && info.nuclear)
                {
                    continue;
                }

                float yield = prefab.GetYield();
                if (yield <= 0f || (yield > 200f) != wantShockwave)
                {
                    continue;
                }

                float delta = Mathf.Abs(yield - wanted);
                if (delta < bestDelta)
                {
                    bestDelta = delta;
                    _referenceMissile = definition;
                }
            }

            if (_referenceMissile == null)
            {
                _referenceLookupFailed = true;
                Plugin.Log.LogError($"No reference missile found for a {wanted} kg blast; warheads will not explode.");
            }
            else
            {
                Plugin.Log.LogInfo($"Warhead blast reference: '{_referenceMissile.jsonKey}' (yield {_referenceMissile.unitPrefab.GetComponent<Missile>().GetYield()} kg, configured {wanted} kg).");
            }

            return _referenceMissile;
        }
    }
}
