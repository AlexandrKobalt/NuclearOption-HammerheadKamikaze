using System;
using HammerheadKamikaze.Core;
using HarmonyLib;
using UnityEngine;

namespace HammerheadKamikaze.Warhead
{
    /// <summary>
    /// Server-side warhead detonation. The explosion is a real game <see cref="Missile"/> spawned at the impact point
    /// and detonated immediately: that gives the native networked effects, the shockwave and fragmentation, and
    /// credits every kill to the drone's owner. Which vanilla missile lends its effect is <see cref="BlastReferenceCatalog"/>.
    /// </summary>
    internal static class WarheadDetonator
    {
        private static readonly AccessTools.FieldRef<Missile, float> BlastYieldField =
            AccessTools.FieldRefAccess<Missile, float>("blastYield");

        /// <summary>
        /// Detonates the warhead at <paramref name="position"/> and destroys the carrier.
        /// Returns false when nothing happened (not the server, already detonated, not armed).
        /// </summary>
        public static bool Detonate(KamikazeWarheadWeapon warhead, Vector3 position, Vector3 normal, bool hitArmor, bool hitTerrain)
        {
            if (warhead == null || warhead.HasDetonated || !warhead.IsArmed || !NetworkRole.IsServer)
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
                SpawnBlast(aircraft, warhead.Tier, position, normal, hitArmor, hitTerrain);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Warhead blast failed: {ex}");
            }

            DestroyCarrier(aircraft);
            return true;
        }

        private static void SpawnBlast(Aircraft aircraft, WarheadTier tier, Vector3 position, Vector3 normal, bool hitArmor, bool hitTerrain)
        {
            MissileDefinition reference = BlastReferenceCatalog.Get(tier);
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

            BlastYieldField(blast) = tier.YieldKg;
            blast.Arm();
            blast.Detonate(normal, hitArmor, hitTerrain);
        }

        private static void DestroyCarrier(Aircraft aircraft)
        {
            if (aircraft.cockpit != null)
            {
                aircraft.cockpit.TakeDamage(0f, 1000000f, 1f, 0f, 0f, PersistentID.None);
            }

            aircraft.DisableUnit();
        }
    }
}
