using System.Collections.Generic;
using UnityEngine;

namespace HammerheadKamikaze.Warhead
{
    /// <summary>
    /// For each warhead, the vanilla missile or bomb whose explosion is spawned in its place (see <see cref="WarheadDetonator"/>).
    /// The damage is ours (the yield is overwritten), only the visual and sound effect come from the reference.
    /// </summary>
    internal static class BlastReferenceCatalog
    {
        // Above this yield the game's explosion effect carries a Shockwave component.
        private const float ShockwaveYieldKg = 200f;

        private sealed class Entry
        {
            public MissileDefinition Missile;
            public float ForYield = -1f;
            public bool Failed;
        }

        private static readonly Dictionary<int, Entry> Entries = new Dictionary<int, Entry>();

        /// <summary>The reference missile for the tier, or null if none fits (the warhead then does not explode).</summary>
        public static MissileDefinition Get(WarheadTier tier)
        {
            float wanted = tier.YieldKg;
            if (!Entries.TryGetValue(tier.Index, out Entry entry))
            {
                entry = new Entry();
                Entries[tier.Index] = entry;
            }

            if (Mathf.Approximately(entry.ForYield, wanted))
            {
                return entry.Failed ? null : entry.Missile;
            }

            entry.ForYield = wanted;
            entry.Missile = FindClosest(tier);
            entry.Failed = entry.Missile == null;

            if (entry.Failed)
            {
                Plugin.Log.LogError($"No reference missile found for a {wanted} kg blast ({tier.MountKey}); this warhead will not explode.");
            }
            else
            {
                Plugin.Log.LogInfo($"Warhead blast reference for '{tier.MountKey}': '{entry.Missile.jsonKey}' (yield {entry.Missile.unitPrefab.GetComponent<Missile>().GetYield()} kg, configured {wanted} kg).");
            }

            return entry.Missile;
        }

        /// <summary>
        /// The missile whose yield is closest to the tier's, on the same side of the shockwave threshold.
        /// A nuclear warhead takes the effect of a vanilla tactical nuclear weapon, a conventional one never does.
        /// </summary>
        private static MissileDefinition FindClosest(WarheadTier tier)
        {
            float wanted = tier.YieldKg;
            bool wantShockwave = wanted > ShockwaveYieldKg;
            MissileDefinition best = null;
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

                if (yield <= 0f || (yield > ShockwaveYieldKg) != wantShockwave)
                {
                    continue;
                }

                float delta = Mathf.Abs(yield - wanted);
                if (delta < bestDelta)
                {
                    bestDelta = delta;
                    best = definition;
                }
            }

            return best;
        }
    }
}
