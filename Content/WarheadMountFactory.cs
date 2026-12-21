using HammerheadKamikaze.Warhead;
using UnityEngine;

namespace HammerheadKamikaze.Content
{
    /// <summary>Builds the weapon mount of one warhead tier: its <see cref="WeaponInfo"/>, prefab and <see cref="WeaponMount"/>.</summary>
    internal static class WarheadMountFactory
    {
        public static WeaponMount Create(WarheadTier tier, int hardpointCount)
        {
            WeaponInfo info = CreateInfo(tier);
            tier.Info = info;

            GameObject prefab = new GameObject("KamikazeWarhead_" + tier.Index);
            prefab.transform.SetParent(EncyclopediaContent.PrefabContainer, false);
            KamikazeWarheadWeapon weapon = prefab.AddComponent<KamikazeWarheadWeapon>();
            weapon.info = info;
            weapon.ammo = 1;
            weapon.Rearmable = false;
            weapon.tierIndex = tier.Index;

            WeaponMount mount = ScriptableObject.CreateInstance<WeaponMount>();
            mount.name = tier.MountKey;
            mount.hideFlags = HideFlags.HideAndDontSave;
            mount.jsonKey = tier.MountKey;
            mount.mountName = info.weaponName;
            mount.description = info.description;
            mount.prefab = prefab;
            mount.info = info;
            mount.ammo = 1;
            // The game charges / weighs the mount once per hardpoint of the set; split so the total matches the tier.
            // Cost and mass live on the mount (emptyCost / emptyMass), see KamikazeWarheadWeapon.AttachToHardpoint.
            mount.emptyCost = tier.Cost / hardpointCount;
            mount.emptyMass = tier.MassKg / hardpointCount;
            mount.GearSafety = false;
            mount.GroundSafety = true;
            mount.sortWeapons = false;
            return mount;
        }

        private static WeaponInfo CreateInfo(WarheadTier tier)
        {
            WeaponInfo info = ScriptableObject.CreateInstance<WeaponInfo>();
            info.name = tier.MountKey + "_info";
            info.hideFlags = HideFlags.HideAndDontSave;
            // The yield is written on the icon (WarheadIcons), so the name stays short enough for the HUD panel.
            info.weaponName = tier.Name;
            info.shortName = tier.ShortName;
            info.description = tier.Description;
            info.effectiveness = new RoleIdentity { antiSurface = 1f, antiAir = 0.5f };
            info.targetRequirements = new TargetRequirements
            {
                lineOfSight = false,
                minAltitude = 0f,
                maxAltitude = 100000f,
                minRange = 0f,
                maxRange = 45000f,
                maxSpeed = 2000f,
                minAlignment = 15f
            };
            info.pK = 0.9f;
            info.fireInterval = 1f;
            info.blastDamage = tier.YieldKg;
            info.armorTierEffectiveness = tier.ArmorTierEffectiveness;
            info.boresight = true;
            // The game's own tactical-weapon rules (mission permission, rank, airbase warhead stock, AI budget) hang on this flag.
            info.nuclear = tier.Nuclear;
            info.useWeaponDoors = false;
            info.costPerRound = 0f;
            info.massPerRound = 0f;
            return info;
        }
    }
}
