using System;
using HammerheadKamikaze.Warhead;
using UnityEngine;

namespace HammerheadKamikaze.Content
{
    /// <summary>
    /// Puts the mod's content into the game's Encyclopedia once it is loaded (see <c>Patches.EncyclopediaPatch</c>):
    /// <list type="bullet">
    /// <item>a warhead mount per <see cref="WarheadTiers"/> entry for the Q-4D Hammerhead (UCAV1);</item>
    /// <item>a C-75 Mercator drone cassette whose drones carry the original warhead.</item>
    /// </list>
    /// Registration is idempotent: <c>Encyclopedia.AfterLoad</c> may run more than once.
    /// </summary>
    internal static class KamikazeContentRegistry
    {
        public const string DroneJsonKey = "UCAV1";
        private const string DroneNameFallback = "Hammerhead";

        private static WeaponMount _vanillaCassette;

        /// <summary>The original (light) warhead mount; null until the content is registered.</summary>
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
                RegisterAll(encyclopedia);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Kamikaze content registration failed: {ex}");
            }
        }

        private static void RegisterAll(Encyclopedia encyclopedia)
        {
            AircraftDefinition drone = EncyclopediaContent.FindAircraft(encyclopedia, DroneJsonKey, DroneNameFallback);
            if (drone == null)
            {
                Plugin.Log.LogError($"Aircraft '{DroneJsonKey}' (Q-4D Hammerhead) was not found in the Encyclopedia. Kamikaze content is not registered.");
                return;
            }

            HardpointSet[] droneSets = EncyclopediaContent.GetHardpointSets(drone);
            if (droneSets == null || droneSets.Length == 0)
            {
                Plugin.Log.LogError($"'{drone.jsonKey}' has no hardpoint sets. Kamikaze content is not registered.");
                return;
            }

            EncyclopediaContent.LogHardpointSets(drone, droneSets);

            int warheadSetIndex = ChooseWarheadSetIndex(droneSets);
            if (warheadSetIndex < 0)
            {
                Plugin.Log.LogError($"No suitable hardpoint set on '{drone.jsonKey}' for the warhead mount.");
                return;
            }

            RegisterWarheads(encyclopedia, drone, droneSets[warheadSetIndex], warheadSetIndex);
            WarheadIcons.MatchVanillaSize(encyclopedia);
            WarheadIcons.EnsureAssigned();
            RegisterCassette(encyclopedia, drone, droneSets.Length, warheadSetIndex);
        }

        private static void RegisterWarheads(Encyclopedia encyclopedia, AircraftDefinition drone, HardpointSet set, int setIndex)
        {
            WarheadHardpointCount = Mathf.Max(set.hardpoints.Count, 1);

            foreach (WarheadTier tier in WarheadTiers.All)
            {
                if (tier.Mount == null)
                {
                    tier.Mount = WarheadMountFactory.Create(tier, WarheadHardpointCount, drone.radarSize);
                }

                if (!set.weaponOptions.Contains(tier.Mount))
                {
                    set.weaponOptions.Add(tier.Mount);
                }

                EncyclopediaContent.RegisterMount(encyclopedia, tier.Mount);
                Plugin.Log.LogInfo($"Registered weapon mount '{tier.MountKey}' in hardpoint set #{setIndex} '{set.name}' of {drone.jsonKey}.");
            }
        }

        /// <summary>Creates the kamikaze cassette once and offers it wherever the vanilla drone cassette is offered.</summary>
        private static void RegisterCassette(Encyclopedia encyclopedia, AircraftDefinition drone, int droneSetCount, int warheadSetIndex)
        {
            if (CargoMount == null)
            {
                _vanillaCassette = DroneCassetteFactory.FindVanillaCassette(encyclopedia, drone);
                if (_vanillaCassette == null)
                {
                    Plugin.Log.LogWarning("No existing weapon mount carrying UCAV1 drones was found; the C-75 kamikaze cassette is not registered.");
                    return;
                }

                CargoMount = DroneCassetteFactory.Create(_vanillaCassette, drone, droneSetCount, warheadSetIndex);
                if (CargoMount == null)
                {
                    return;
                }
            }

            int added = 0;
            foreach (AircraftDefinition aircraft in encyclopedia.aircraft)
            {
                HardpointSet[] sets = EncyclopediaContent.GetHardpointSets(aircraft);
                if (sets == null)
                {
                    continue;
                }

                for (int i = 0; i < sets.Length; i++)
                {
                    HardpointSet set = sets[i];
                    if (set?.weaponOptions == null || !set.weaponOptions.Contains(_vanillaCassette) || set.weaponOptions.Contains(CargoMount))
                    {
                        continue;
                    }

                    set.weaponOptions.Add(CargoMount);
                    added++;
                    Plugin.Log.LogInfo($"Added '{DroneCassetteFactory.MountKey}' to hardpoint set #{i} '{set.name}' of {aircraft.jsonKey}.");
                }
            }

            EncyclopediaContent.RegisterMount(encyclopedia, CargoMount);
            if (added == 0)
            {
                Plugin.Log.LogWarning($"'{DroneCassetteFactory.MountKey}' was registered but no hardpoint set offers it.");
            }
        }

        /// <summary>
        /// The warhead goes into one hardpoint set. Preference: a set with a single hardpoint (one warhead, no
        /// duplicates) that offers real weapons; otherwise the first set that offers any non-cargo weapon.
        /// </summary>
        private static int ChooseWarheadSetIndex(HardpointSet[] sets)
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
    }
}
