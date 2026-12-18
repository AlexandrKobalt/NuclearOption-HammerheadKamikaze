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
        public const string WarheadMountKey = "ucav1_kamikaze_warhead";
        public const string CargoMountKey = "c75_ucav1_kamikaze";

        private static readonly FieldInfo MountedUnitLoadoutField =
            typeof(MountedUnit).GetField("loadout", BindingFlags.Instance | BindingFlags.NonPublic);

        private static GameObject _container;
        private static WeaponInfo _warheadInfo;
        private static WeaponMount _originalCargoMount;

        public static WeaponMount WarheadMount { get; private set; }
        public static WeaponMount CargoMount { get; private set; }

        /// <summary>Hardpoints in the set that carries the warhead (the game spawns one prefab per hardpoint).</summary>
        public static int WarheadHardpointCount { get; private set; } = 1;

        public static bool IsKamikazeMount(WeaponMount mount)
        {
            return mount != null && (mount == WarheadMount || mount == CargoMount);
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

        /// <summary>
        /// Assigns the warhead icon once GameAssets is loaded. Safe to call repeatedly.
        /// </summary>
        public static void TryAssignIcon()
        {
            if (_warheadInfo == null || _warheadInfo.weaponIcon != null)
            {
                return;
            }

            try
            {
                GameAssets assets = GameAssets.i;
                if (assets != null && assets.warheadSprite != null)
                {
                    _warheadInfo.weaponIcon = assets.warheadSprite;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Could not assign warhead icon yet: {ex.Message}");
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
            if (WarheadMount == null)
            {
                WarheadHardpointCount = Mathf.Max(primarySet.hardpoints.Count, 1);
                WarheadMount = CreateWarheadMount(WarheadHardpointCount);
            }

            if (!primarySet.weaponOptions.Contains(WarheadMount))
            {
                primarySet.weaponOptions.Add(WarheadMount);
            }

            RegisterInEncyclopedia(encyclopedia, WarheadMount);
            Plugin.Log.LogInfo($"Registered weapon mount '{WarheadMountKey}' in hardpoint set #{primaryIndex} '{primarySet.name}' of {drone.jsonKey}.");

            RegisterCargoMount(encyclopedia, drone, droneSets.Length, primaryIndex);
        }

        // ---------------------------------------------------------------- Q-4D warhead mount

        private static WeaponMount CreateWarheadMount(int hardpointCount)
        {
            float yield = ModConfig.BlastYieldKg.Value;

            _warheadInfo = ScriptableObject.CreateInstance<WeaponInfo>();
            _warheadInfo.name = WarheadMountKey + "_info";
            _warheadInfo.hideFlags = HideFlags.HideAndDontSave;
            _warheadInfo.weaponName = "Kamikaze Warhead";
            _warheadInfo.shortName = "WARHEAD";
            _warheadInfo.description =
                "Integrated high-explosive warhead. Turns the Q-4D into a one-way attack drone: " +
                "fire to toggle SAFE / ARMED, then crash into the target.";
            _warheadInfo.effectiveness = new RoleIdentity { antiSurface = 1f, antiAir = 0.5f };
            _warheadInfo.targetRequirements = new TargetRequirements
            {
                lineOfSight = false,
                minAltitude = 0f,
                maxAltitude = 100000f,
                minRange = 0f,
                maxRange = 45000f,
                maxSpeed = 2000f,
                minAlignment = 15f
            };
            _warheadInfo.pK = 0.9f;
            _warheadInfo.fireInterval = 1f;
            _warheadInfo.blastDamage = yield;
            _warheadInfo.armorTierEffectiveness = 3f;
            _warheadInfo.boresight = true;
            _warheadInfo.useWeaponDoors = false;
            // Cost and mass are carried by the mount (emptyCost / emptyMass), see KamikazeWarheadWeapon.
            _warheadInfo.costPerRound = 0f;
            _warheadInfo.massPerRound = 0f;

            GameObject prefab = new GameObject("KamikazeWarhead");
            prefab.transform.SetParent(GetContainer().transform, false);
            KamikazeWarheadWeapon weapon = prefab.AddComponent<KamikazeWarheadWeapon>();
            weapon.info = _warheadInfo;
            weapon.ammo = 1;
            weapon.Rearmable = false;

            WeaponMount mount = ScriptableObject.CreateInstance<WeaponMount>();
            mount.name = WarheadMountKey;
            mount.hideFlags = HideFlags.HideAndDontSave;
            mount.jsonKey = WarheadMountKey;
            mount.mountName = "Kamikaze Warhead";
            mount.description = _warheadInfo.description;
            mount.prefab = prefab;
            mount.info = _warheadInfo;
            mount.ammo = 1;
            // The game charges / weighs the mount once per hardpoint of the set; split so the total matches the config.
            mount.emptyCost = ModConfig.WarheadCost.Value / hardpointCount;
            mount.emptyMass = ModConfig.WarheadMassKg.Value / hardpointCount;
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
                info.costPerRound += ModConfig.WarheadCost.Value;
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
                mounts.Add(i == primaryIndex ? new Loadout.Mount(WarheadMount) : Loadout.Mount.Empty);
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
