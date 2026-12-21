using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HammerheadKamikaze.Content
{
    /// <summary>Low-level helpers for adding runtime-made definitions to the game's Encyclopedia.</summary>
    internal static class EncyclopediaContent
    {
        private static GameObject _prefabContainer;

        /// <summary>
        /// Inactive, persistent parent for prefabs made at runtime: they must not run or render themselves,
        /// and the game instantiates copies of them like any other prefab.
        /// </summary>
        public static Transform PrefabContainer
        {
            get
            {
                if (_prefabContainer == null)
                {
                    _prefabContainer = new GameObject("HammerheadKamikaze_Prefabs");
                    _prefabContainer.SetActive(false);
                    Object.DontDestroyOnLoad(_prefabContainer);
                }

                return _prefabContainer.transform;
            }
        }

        /// <summary>Makes a weapon mount known to the game: lists, key lookup and network index. Idempotent.</summary>
        public static void RegisterMount(Encyclopedia encyclopedia, WeaponMount mount)
        {
            if (!encyclopedia.weaponMounts.Contains(mount))
            {
                encyclopedia.weaponMounts.Add(mount);
            }

            if (Encyclopedia.WeaponLookup != null)
            {
                Encyclopedia.WeaponLookup[mount.jsonKey] = mount;
            }

            // Appended after all vanilla entries so vanilla network indices stay unchanged.
            List<INetworkDefinition> index = encyclopedia.IndexLookup;
            if (index != null && !index.Contains(mount))
            {
                ((INetworkDefinition)mount).LookupIndex = index.Count;
                index.Add(mount);
            }
        }

        public static AircraftDefinition FindAircraft(Encyclopedia encyclopedia, string jsonKey, string nameFallback)
        {
            foreach (AircraftDefinition aircraft in encyclopedia.aircraft)
            {
                if (aircraft != null && aircraft.jsonKey == jsonKey)
                {
                    return aircraft;
                }
            }

            foreach (AircraftDefinition aircraft in encyclopedia.aircraft)
            {
                if (aircraft != null && aircraft.unitName != null && aircraft.unitName.Contains(nameFallback))
                {
                    return aircraft;
                }
            }

            return null;
        }

        public static HardpointSet[] GetHardpointSets(AircraftDefinition definition)
        {
            if (definition == null || definition.unitPrefab == null)
            {
                return null;
            }

            Aircraft prefab = definition.unitPrefab.GetComponent<Aircraft>();
            return prefab != null && prefab.weaponManager != null ? prefab.weaponManager.hardpointSets : null;
        }

        public static void LogHardpointSets(AircraftDefinition aircraft, HardpointSet[] sets)
        {
            for (int i = 0; i < sets.Length; i++)
            {
                HardpointSet set = sets[i];
                Plugin.Log.LogInfo(
                    $"{aircraft.jsonKey} hardpoint set #{i} '{set?.name}': {set?.hardpoints?.Count ?? 0} hardpoint(s), " +
                    $"{set?.weaponOptions?.Count ?? 0} option(s), precluding [{(set?.precludingHardpointSets == null ? string.Empty : string.Join(",", set.precludingHardpointSets))}].");
            }
        }
    }
}
