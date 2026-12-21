using System;
using System.Collections.Generic;
using System.Reflection;
using HammerheadKamikaze.Components;
using NuclearOption.SavedMission;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HammerheadKamikaze.Content
{
    /// <summary>
    /// Creates the kamikaze weapon mounts at runtime and injects them into the game's Encyclopedia:
    /// <list type="bullet">
    /// <item>the integrated warhead mount for the Q-4D Hammerhead (UCAV1);</item>
    /// <item>a C-75 Mercator drone cassette whose drones carry that warhead.</item>
    /// </list>
    /// All registration is idempotent: Encyclopedia.AfterLoad may run more than once.
    /// </summary>
    internal static class KamikazeContentRegistry
    {
        public const string DroneJsonKey = "UCAV1";
        public const string CargoMountKey = "c75_ucav1_kamikaze";

        private static readonly FieldInfo MountedUnitLoadoutField =
            typeof(MountedUnit).GetField("loadout", BindingFlags.Instance | BindingFlags.NonPublic);

        private static GameObject _container;
        private static WeaponMount _originalCargoMount;

        /// <summary>The original (light) warhead mount; the C-75 cassette carries this one.</summary>
        public static WeaponMount WarheadMount { get { return WarheadTiers.Original.Mount; } }
        public static WeaponMount CargoMount { get; private set; }

        /// <summary>Hardpoints in the set that carries the warhead (the game spawns one prefab per hardpoint).</summary>
        public static int WarheadHardpointCount { get; private set; } = 1;

        public static bool IsKamikazeMount(WeaponMount mount)
        {
            return mount != null && (WarheadTiers.IsWarheadMount(mount) || mount == CargoMount);
        }

        public static void Register(Encyclopedia encyclopedia)
        {
            if (encyclopedia == null)
            {
                return;
            }

            try
            {
                RegisterInternal(encyclopedia);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Kamikaze content registration failed: {ex}");
            }
        }

        /// <summary>Gives every warhead its icon: the yield written on a plate (see <see cref="WarheadIcons"/>). Safe to call repeatedly.</summary>
        public static void TryAssignIcon()
        {
            foreach (WarheadTier tier in WarheadTiers.All)
            {
                if (tier.Info != null)
                {
                    tier.Info.weaponIcon = WarheadIcons.Get(tier);
                }
            }
        }

        private static void RegisterInternal(Encyclopedia encyclopedia)
        {
            AircraftDefinition drone = FindDrone(encyclopedia);
            if (drone == null)
            {
                Plugin.Log.LogError($"Aircraft '{DroneJsonKey}' (Q-4D Hammerhead) was not found in the Encyclopedia. Kamikaze content is not registered.");
                return;
            }

            HardpointSet[] droneSets = GetHardpointSets(drone);
            if (droneSets == null || droneSets.Length == 0)
            {
                Plugin.Log.LogError($"'{drone.jsonKey}' has no hardpoint sets. Kamikaze content is not registered.");
                return;
            }

            LogHardpointSets(drone, droneSets);

            int primaryIndex = ChoosePrimarySetIndex(droneSets);
            if (primaryIndex < 0)
            {
                Plugin.Log.LogError($"No suitable hardpoint set on '{drone.jsonKey}' for the warhead mount.");
                return;
            }

            HardpointSet primarySet = droneSets[primaryIndex];
            WarheadHardpointCount = Mathf.Max(primarySet.hardpoints.Count, 1);

            foreach (WarheadTier tier in WarheadTiers.All)
            {
                if (tier.Mount == null)
                {
                    tier.Mount = CreateWarheadMount(tier, WarheadHardpointCount);
                }

                if (!primarySet.weaponOptions.Contains(tier.Mount))
                {
                    primarySet.weaponOptions.Add(tier.Mount);
                }

                RegisterInEncyclopedia(encyclopedia, tier.Mount);
                Plugin.Log.LogInfo($"Registered weapon mount '{tier.MountKey}' in hardpoint set #{primaryIndex} '{primarySet.name}' of {drone.jsonKey}.");
            }

            WarheadIcons.MatchVanillaSize(encyclopedia);
            TryAssignIcon();
            RegisterCargoMount(encyclopedia, drone, droneSets.Length, primaryIndex);
        }

        // ---------------------------------------------------------------- Q-4D warhead mounts

        private static WeaponMount CreateWarheadMount(WarheadTier tier, int hardpointCount)
        {
            float yield = tier.YieldKg;

            WeaponInfo warheadInfo = ScriptableObject.CreateInstance<WeaponInfo>();
            tier.Info = warheadInfo;
            warheadInfo.name = tier.MountKey + "_info";
            warheadInfo.hideFlags = HideFlags.HideAndDontSave;
            // The yield is written on the icon (WarheadIcons), so the name stays short enough for the HUD panel.
            warheadInfo.weaponName = tier.Name;
            warheadInfo.shortName = tier.ShortName;
            warheadInfo.description = tier.Description;
            warheadInfo.effectiveness = new RoleIdentity { antiSurface = 1f, antiAir = 0.5f };
            warheadInfo.targetRequirements = new TargetRequirements
            {
                lineOfSight = false,
                minAltitude = 0f,
                maxAltitude = 100000f,
                minRange = 0f,
                maxRange = 45000f,
                maxSpeed = 2000f,
                minAlignment = 15f
            };
            warheadInfo.pK = 0.9f;
            warheadInfo.fireInterval = 1f;
            warheadInfo.blastDamage = yield;
            warheadInfo.armorTierEffectiveness = tier.ArmorTierEffectiveness;
            warheadInfo.boresight = true;
            // The game's own tactical-weapon rules (mission permission, rank, airbase warhead stock, AI budget) hang on this flag.
            warheadInfo.nuclear = tier.Nuclear;
            warheadInfo.useWeaponDoors = false;
            // Cost and mass are carried by the mount (emptyCost / emptyMass), see KamikazeWarheadWeapon.
            warheadInfo.costPerRound = 0f;
            warheadInfo.massPerRound = 0f;

            GameObject prefab = new GameObject("KamikazeWarhead_" + tier.Index);
            prefab.transform.SetParent(GetContainer().transform, false);
            KamikazeWarheadWeapon weapon = prefab.AddComponent<KamikazeWarheadWeapon>();
            weapon.info = warheadInfo;
            weapon.ammo = 1;
            weapon.Rearmable = false;
            weapon.tierIndex = tier.Index;

            WeaponMount mount = ScriptableObject.CreateInstance<WeaponMount>();
            mount.name = tier.MountKey;
            mount.hideFlags = HideFlags.HideAndDontSave;
            mount.jsonKey = tier.MountKey;
            mount.mountName = warheadInfo.weaponName;
            mount.description = warheadInfo.description;
            mount.prefab = prefab;
            mount.info = warheadInfo;
            mount.ammo = 1;
            // The game charges / weighs the mount once per hardpoint of the set; split so the total matches the config.
            mount.emptyCost = tier.Cost / hardpointCount;
            mount.emptyMass = tier.MassKg / hardpointCount;
            mount.GearSafety = false;
            mount.GroundSafety = true;
            mount.sortWeapons = false;
            return mount;
        }

        // ---------------------------------------------------------------- C-75 cassette

        private static void RegisterCargoMount(Encyclopedia encyclopedia, AircraftDefinition drone, int droneSetCount, int primaryIndex)
        {
            if (CargoMount == null)
            {
                _originalCargoMount = FindOriginalCargoMount(encyclopedia, drone);
                if (_originalCargoMount == null)
                {
                    Plugin.Log.LogWarning("No existing weapon mount carrying UCAV1 drones was found; the C-75 kamikaze cassette is not registered.");
                    return;
                }

                CargoMount = CloneCargoMount(_originalCargoMount, drone, droneSetCount, primaryIndex);
                if (CargoMount == null)
                {
                    return;
                }
            }

            int added = 0;
            foreach (AircraftDefinition aircraft in encyclopedia.aircraft)
            {
                HardpointSet[] sets = GetHardpointSets(aircraft);
                if (sets == null)
                {
                    continue;
                }

                for (int i = 0; i < sets.Length; i++)
                {
                    HardpointSet set = sets[i];
                    if (set?.weaponOptions == null || !set.weaponOptions.Contains(_originalCargoMount) || set.weaponOptions.Contains(CargoMount))
                    {
                        continue;
                    }

                    set.weaponOptions.Add(CargoMount);
                    added++;
                    Plugin.Log.LogInfo($"Added '{CargoMountKey}' to hardpoint set #{i} '{set.name}' of {aircraft.jsonKey}.");
                }
            }

            RegisterInEncyclopedia(encyclopedia, CargoMount);
            if (added == 0)
            {
                Plugin.Log.LogWarning($"'{CargoMountKey}' was registered but no hardpoint set offers it.");
            }
        }

        private static WeaponMount FindOriginalCargoMount(Encyclopedia encyclopedia, AircraftDefinition drone)
        {
            WeaponMount best = null;
            int bestCount = 0;

            foreach (WeaponMount mount in encyclopedia.weaponMounts)
            {
                if (mount == null || mount.prefab == null || IsKamikazeMount(mount))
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

        private static WeaponMount CloneCargoMount(WeaponMount original, AircraftDefinition drone, int droneSetCount, int primaryIndex)
        {
            if (MountedUnitLoadoutField == null)
            {
                Plugin.Log.LogError("MountedUnit.loadout field not found; the C-75 kamikaze cassette is not registered.");
                return null;
            }

            WeaponInfo info = original.info != null ? Object.Instantiate(original.info) : null;
            if (info != null)
            {
                info.name = CargoMountKey + "_info";
                info.hideFlags = HideFlags.HideAndDontSave;
                info.costPerRound += WarheadTiers.Original.Cost;
                info.weaponName = "UCAV1 (Kamikaze)";
            }

            GameObject prefab = Object.Instantiate(original.prefab, GetContainer().transform);
            prefab.name = CargoMountKey;

            Loadout loadout = CreateKamikazeLoadout(droneSetCount, primaryIndex);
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
            clone.name = CargoMountKey;
            clone.hideFlags = HideFlags.HideAndDontSave;
            clone.jsonKey = CargoMountKey;
            clone.prefab = prefab;
            clone.info = info;
            clone.mountName = "UCAV1 (Kamikaze)";
            clone.description = (original.description ?? string.Empty) + "\n\nEach drone carries an integrated kamikaze warhead.";
            clone.emptyCost = original.emptyCost;
            Plugin.Log.LogInfo($"Cloned drone cassette '{original.jsonKey}' -> '{CargoMountKey}' ({patched} drones carry the warhead).");
            return clone;
        }

        private static Loadout CreateKamikazeLoadout(int setCount, int primaryIndex)
        {
            List<Loadout.Mount> mounts = new List<Loadout.Mount>(setCount);
            for (int i = 0; i < setCount; i++)
            {
                mounts.Add(i == primaryIndex ? new Loadout.Mount(WarheadTiers.Original.Mount) : Loadout.Mount.Empty);
            }

            return new Loadout(mounts);
        }

        // ---------------------------------------------------------------- helpers

        private static void RegisterInEncyclopedia(Encyclopedia encyclopedia, WeaponMount mount)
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

        private static AircraftDefinition FindDrone(Encyclopedia encyclopedia)
        {
            foreach (AircraftDefinition aircraft in encyclopedia.aircraft)
            {
                if (aircraft != null && aircraft.jsonKey == DroneJsonKey)
                {
                    return aircraft;
                }
            }

            foreach (AircraftDefinition aircraft in encyclopedia.aircraft)
            {
                if (aircraft != null && aircraft.unitName != null && aircraft.unitName.Contains("Hammerhead"))
                {
                    return aircraft;
                }
            }

            return null;
        }

        private static HardpointSet[] GetHardpointSets(AircraftDefinition definition)
        {
            if (definition == null || definition.unitPrefab == null)
            {
                return null;
            }

            Aircraft prefab = definition.unitPrefab.GetComponent<Aircraft>();
            return prefab != null && prefab.weaponManager != null ? prefab.weaponManager.hardpointSets : null;
        }

        /// <summary>
        /// The warhead goes into one hardpoint set. Preference: a set with a single hardpoint (one warhead, no
        /// duplicates) that offers real weapons; otherwise the first set that offers any non-cargo weapon.
        /// </summary>
        private static int ChoosePrimarySetIndex(HardpointSet[] sets)
        {
            int fallback = -1;
            for (int i = 0; i < sets.Length; i++)
            {
                HardpointSet set = sets[i];
                if (set?.weaponOptions == null || set.hardpoints == null || set.hardpoints.Count == 0)
                {
                    continue;
                }

                bool hasWeapon = false;
                foreach (WeaponMount option in set.weaponOptions)
                {
                    if (option != null && !option.Cargo && option.info != null)
                    {
                        hasWeapon = true;
                        break;
                    }
                }

                if (!hasWeapon)
                {
                    continue;
                }

                if (set.hardpoints.Count == 1)
                {
                    return i;
                }

                if (fallback < 0)
                {
                    fallback = i;
                }
            }

            return fallback;
        }

        private static void LogHardpointSets(AircraftDefinition drone, HardpointSet[] sets)
        {
            for (int i = 0; i < sets.Length; i++)
            {
                HardpointSet set = sets[i];
                Plugin.Log.LogInfo(
                    $"{drone.jsonKey} hardpoint set #{i} '{set?.name}': {set?.hardpoints?.Count ?? 0} hardpoint(s), " +
                    $"{set?.weaponOptions?.Count ?? 0} option(s), precluding [{(set?.precludingHardpointSets == null ? string.Empty : string.Join(",", set.precludingHardpointSets))}].");
            }
        }

        private static GameObject GetContainer()
        {
            if (_container == null)
            {
                _container = new GameObject("HammerheadKamikaze_Prefabs");
                _container.SetActive(false);
                Object.DontDestroyOnLoad(_container);
            }

            return _container;
        }
    }
}
