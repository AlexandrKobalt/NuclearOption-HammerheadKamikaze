using System.Collections.Generic;
using System.Reflection;
using HammerheadKamikaze.Warhead;
using NuclearOption.SavedMission;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HammerheadKamikaze.Content
{
    /// <summary>
    /// The C-75 Mercator drone cassette whose drones carry the warhead: a copy of the vanilla cassette with the
    /// warhead loadout put on every drone it holds.
    /// </summary>
    internal static class DroneCassetteFactory
    {
        public const string MountKey = "c75_ucav1_kamikaze";
        private const string DisplayName = "UCAV1 (Kamikaze)";

        private static readonly FieldInfo MountedUnitLoadoutField =
            typeof(MountedUnit).GetField("loadout", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>The vanilla mount that carries the most drones of the given type, or null if none does.</summary>
        public static WeaponMount FindVanillaCassette(Encyclopedia encyclopedia, AircraftDefinition drone)
        {
            WeaponMount best = null;
            int bestCount = 0;

            foreach (WeaponMount mount in encyclopedia.weaponMounts)
            {
                if (mount == null || mount.prefab == null || KamikazeContentRegistry.IsKamikazeMount(mount))
                {
                    continue;
                }

                int count = 0;
                foreach (MountedUnit unit in mount.prefab.GetComponentsInChildren<MountedUnit>(true))
                {
                    if (unit.definition == drone)
                    {
                        count++;
                    }
                }

                if (count == 0)
                {
                    continue;
                }

                Plugin.Log.LogInfo($"Drone cassette candidate: mount '{mount.jsonKey}' ('{mount.mountName}'), {count} x {drone.jsonKey}.");
                if (count > bestCount)
                {
                    best = mount;
                    bestCount = count;
                }
            }

            return best;
        }

        /// <summary>
        /// Copies the vanilla cassette; each drone gets a loadout with the original warhead on
        /// <paramref name="warheadSetIndex"/> and nothing elsewhere. Returns null on failure.
        /// </summary>
        public static WeaponMount Create(WeaponMount original, AircraftDefinition drone, int droneSetCount, int warheadSetIndex)
        {
            if (MountedUnitLoadoutField == null)
            {
                Plugin.Log.LogError("MountedUnit.loadout field not found; the C-75 kamikaze cassette is not registered.");
                return null;
            }

            WeaponInfo info = original.info != null ? Object.Instantiate(original.info) : null;
            if (info != null)
            {
                info.name = MountKey + "_info";
                info.hideFlags = HideFlags.HideAndDontSave;
                info.costPerRound += WarheadTiers.Original.Cost;
                info.weaponName = DisplayName;
            }

            GameObject prefab = Object.Instantiate(original.prefab, EncyclopediaContent.PrefabContainer);
            prefab.name = MountKey;

            Loadout loadout = CreateDroneLoadout(droneSetCount, warheadSetIndex);
            int patched = 0;
            foreach (MountedUnit unit in prefab.GetComponentsInChildren<MountedUnit>(true))
            {
                if (unit.definition != drone)
                {
                    continue;
                }

                MountedUnitLoadoutField.SetValue(unit, loadout);
                if (info != null)
                {
                    unit.info = info;
                }

                patched++;
            }

            if (patched == 0)
            {
                Object.Destroy(prefab);
                Plugin.Log.LogError("The cloned cassette has no UCAV1 mounted units; the C-75 kamikaze cassette is not registered.");
                return null;
            }

            WeaponMount clone = Object.Instantiate(original);
            clone.name = MountKey;
            clone.hideFlags = HideFlags.HideAndDontSave;
            clone.jsonKey = MountKey;
            clone.prefab = prefab;
            clone.info = info;
            clone.mountName = DisplayName;
            clone.description = (original.description ?? string.Empty) + "\n\nEach drone carries an integrated kamikaze warhead.";
            clone.emptyCost = original.emptyCost;
            Plugin.Log.LogInfo($"Cloned drone cassette '{original.jsonKey}' -> '{MountKey}' ({patched} drones carry the warhead).");
            return clone;
        }

        private static Loadout CreateDroneLoadout(int setCount, int warheadSetIndex)
        {
            List<Loadout.Mount> mounts = new List<Loadout.Mount>(setCount);
            for (int i = 0; i < setCount; i++)
            {
                mounts.Add(i == warheadSetIndex ? new Loadout.Mount(WarheadTiers.Original.Mount) : Loadout.Mount.Empty);
            }

            return new Loadout(mounts);
        }
    }
}
