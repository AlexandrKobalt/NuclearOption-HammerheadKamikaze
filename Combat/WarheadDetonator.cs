using System.Collections.Generic;
using HammerheadKamikaze.Components;
using HammerheadKamikaze.Content;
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

        private sealed class Reference
        {
            public MissileDefinition Missile;
            public float ForYield = -1f;
            public bool Failed;
        }

        private static readonly Dictionary<int, Reference> References = new Dictionary<int, Reference>();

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
                SpawnBlast(aircraft, warhead.Tier, position, normal, hitArmor, hitTerrain);
            }
            catch (System.Exception ex)
            {
                Plugin.Log.LogError($"Warhead blast failed: {ex}");
            }

            DestroyCarrier(aircraft);
            return true;
        }

        private static void SpawnBlast(Aircraft aircraft, WarheadTier tier, Vector3 position, Vector3 normal, bool hitArmor, bool hitTerrain)
        {
            MissileDefinition reference = GetReferenceMissile(tier);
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
        private static MissileDefinition GetReferenceMissile(WarheadTier tier)
        {
            float wanted = tier.YieldKg;
            if (!References.TryGetValue(tier.Index, out Reference reference))
            {
                reference = new Reference();
                References[tier.Index] = reference;
            }

            if (Mathf.Approximately(reference.ForYield, wanted))
            {
                return reference.Failed ? null : reference.Missile;
            }

            reference.ForYield = wanted;
            reference.Missile = null;
            reference.Failed = false;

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

                // A nuclear warhead takes the explosion effect of a vanilla tactical weapon, a conventional one never does.
                WeaponInfo info = prefab.GetWeaponInfo();
                bool referenceNuclear = info != null && info.nuclear;
                float yield = prefab.GetYield();
                if (referenceNuclear && tier.Nuclear)
                {
                    Plugin.Log.LogInfo($"Vanilla nuclear weapon: '{definition.jsonKey}', yield {yield} kg, strategic {info.strategic}.");
                }

                if (referenceNuclear != tier.Nuclear || (referenceNuclear && info.strategic))
                {
                    continue;
                }

                if (yield <= 0f || (yield > 200f) != wantShockwave)
                {
                    continue;
                }

                float delta = Mathf.Abs(yield - wanted);
                if (delta < bestDelta)
                {
                    bestDelta = delta;
                    reference.Missile = definition;
                }
            }

            if (reference.Missile == null)
            {
                reference.Failed = true;
                Plugin.Log.LogError($"No reference missile found for a {wanted} kg blast ({tier.MountKey}); this warhead will not explode.");
            }
            else
            {
                Plugin.Log.LogInfo($"Warhead blast reference for '{tier.MountKey}': '{reference.Missile.jsonKey}' (yield {reference.Missile.unitPrefab.GetComponent<Missile>().GetYield()} kg, configured {wanted} kg).");
            }

            return reference.Missile;
        }
    }
}
