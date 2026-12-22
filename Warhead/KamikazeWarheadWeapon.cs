using System.Collections.Generic;
using HammerheadKamikaze.Core;
using HarmonyLib;
using UnityEngine;

namespace HammerheadKamikaze.Warhead
{
    /// <summary>
    /// Integrated warhead of the Q-4D Hammerhead. Registered as a normal <see cref="Weapon"/> so the
    /// game builds a <see cref="WeaponStation"/> for it (HUD, loadout menu, cost and mass accounting).
    /// Holds the SAFE / ARMED state and the one-shot ammo bookkeeping; on the server it also watches for the
    /// impacts that raise no collision (water, the carrying part shattered in the air).
    /// The explosion itself is <see cref="WarheadDetonator"/>.
    /// </summary>
    public sealed class KamikazeWarheadWeapon : Weapon
    {
        /// <summary>Index into <see cref="WarheadTiers"/>; a public field so Unity copies it when the prefab is instantiated.</summary>
        public int tierIndex;

        internal WarheadTier Tier
        {
            get { return WarheadTiers.Get(tierIndex); }
        }

        public bool IsArmed { get; private set; }
        public bool HasDetonated { get; private set; }
        /// <summary>A remote client saw the impact and asked the server to detonate.</summary>
        public bool DetonationRequested { get; private set; }
        /// <summary>The drone had already been shot down when the warhead went off.</summary>
        public bool DetonatedAfterLoss { get; private set; }

        /// <summary>
        /// The hardpoint set holding the warhead may have several hardpoints (a symmetric pair), and the game spawns
        /// one prefab per hardpoint. Only the instance on the first hardpoint is the real warhead; the rest are inert
        /// placeholders that exist only to carry their share of mass and cost.
        /// </summary>
        public bool IsPrimary { get; private set; }

        private static readonly Dictionary<Unit, KamikazeWarheadWeapon> Primaries = new Dictionary<Unit, KamikazeWarheadWeapon>();

        private static readonly AccessTools.FieldRef<UnitPart, bool> FragmentedField =
            AccessTools.FieldRefAccess<UnitPart, bool>("fragmented");

        /// <summary>The part the warhead is mounted on (null before it is attached).</summary>
        public UnitPart AttachedPart
        {
            get { return hardpoint != null ? hardpoint.part : null; }
        }

        /// <summary>Returns the real (primary) warhead of a unit, if it carries one.</summary>
        public static bool TryGet(Unit unit, out KamikazeWarheadWeapon warhead)
        {
            warhead = null;
            return unit != null && Primaries.TryGetValue(unit, out warhead) && warhead != null;
        }

        private void Awake()
        {
            ammo = 1;
            Rearmable = false;
        }

        private void OnDestroy()
        {
            CarrierSignature.Release(attachedUnit, this);

            // By reference: the aircraft may be destroyed before its parts, and Unity then calls it null.
            if (!ReferenceEquals(attachedUnit, null) && Primaries.TryGetValue(attachedUnit, out KamikazeWarheadWeapon registered) && ReferenceEquals(registered, this))
            {
                Primaries.Remove(attachedUnit);
            }
        }

        private void FixedUpdate()
        {
            if (!IsPrimary || !IsArmed || HasDetonated || !NetworkRole.IsServer || attachedUnit == null)
            {
                return;
            }

            UnitPart part = AttachedPart;
            if (part == null)
            {
                return;
            }

            Vector3 position = part.xform.position;

            // Water is a trigger volume on its own layer, so it never raises OnCollisionEnter.
            if (WaterManager.IsUnderWater(position))
            {
                WarheadDetonator.Detonate(this, position, Vector3.up, hitArmor: false, hitTerrain: false);
                return;
            }

            // Backup for the fragmentation patch: the mounting part has been shattered in the air.
            if (FragmentedField(part))
            {
                WarheadDetonator.Detonate(this, position, Vector3.up, hitArmor: false, hitTerrain: false);
            }
        }

        public override void AttachToHardpoint(Aircraft aircraft, Hardpoint hardpoint, WeaponMount weaponMount)
        {
            base.AttachToHardpoint(aircraft, hardpoint, weaponMount);

            // Mass and cost are carried by WeaponMount.emptyMass / emptyCost (already divided per hardpoint):
            // Hardpoint.SpawnMount adds the mass, Hardpoint.RemoveMount takes it back,
            // WeaponManager.GetCurrentMass/GetCurrentValue count them.
            IsPrimary = IsFirstHardpointOfItsSet(aircraft, hardpoint);
            ammo = IsPrimary ? 1 : 0;
            IsArmed = false;
            HasDetonated = false;
            DetonationRequested = false;
            DetonatedAfterLoss = false;

            if (IsPrimary)
            {
                Primaries[aircraft] = this;
                CarrierSignature.Apply(aircraft, this);
            }

            // GameAssets may not be loaded yet while the content is registered, so the icon is assigned lazily.
            WarheadIcons.EnsureAssigned();
        }

        private static bool IsFirstHardpointOfItsSet(Aircraft aircraft, Hardpoint hardpoint)
        {
            HardpointSet[] sets = aircraft.weaponManager != null ? aircraft.weaponManager.hardpointSets : null;
            if (sets == null)
            {
                return true;
            }

            foreach (HardpointSet set in sets)
            {
                if (set?.hardpoints != null && set.hardpoints.Contains(hardpoint))
                {
                    return set.hardpoints[0] == hardpoint;
                }
            }

            return true;
        }

        public void SetArmed(bool armed)
        {
            if (HasDetonated || !IsPrimary)
            {
                return;
            }

            IsArmed = armed;
        }

        public void ToggleArmed()
        {
            SetArmed(!IsArmed);
        }

        public void MarkDetonationRequested()
        {
            DetonationRequested = true;
            DetonatedAfterLoss = attachedUnit != null && attachedUnit.disabled;
        }

        public void MarkDetonated()
        {
            DetonatedAfterLoss = attachedUnit != null && attachedUnit.disabled;
            HasDetonated = true;
            IsArmed = false;
            ammo = 0;
        }

        public override int GetAmmoLoaded()
        {
            return IsPrimary && !HasDetonated ? 1 : 0;
        }

        public override int GetAmmoTotal()
        {
            return GetAmmoLoaded();
        }

        public override int GetFullAmmo()
        {
            return IsPrimary ? 1 : 0;
        }

        public override void SetAmmoLevel(float ratio)
        {
            // One-shot weapon: nothing to scale.
        }

        public override void Rearm(int ammoToRearm, WeaponStation weaponStation)
        {
            // Not rearmable: the drone is consumed together with the warhead.
        }
    }
}
