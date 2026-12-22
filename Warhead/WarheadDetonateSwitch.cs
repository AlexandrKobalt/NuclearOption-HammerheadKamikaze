using UnityEngine;

namespace HammerheadKamikaze.Warhead
{
    /// <summary>
    /// The second selector entry of the warhead: with it selected, the fire button sets off an armed warhead in place.
    /// The game builds one <see cref="WeaponStation"/> per <see cref="WeaponInfo"/>, so the entry is a weapon of its
    /// own, on a child object of the warhead prefab. It holds no state: everything is read from
    /// <see cref="KamikazeWarheadWeapon"/>, and the button itself is handled by <see cref="WarheadControls"/>.
    /// Its info is not marked nuclear, otherwise the game would count a second airbase warhead for the same drone.
    /// </summary>
    public sealed class WarheadDetonateSwitch : Weapon
    {
        private KamikazeWarheadWeapon _warhead;

        /// <summary>The warhead this switch belongs to.</summary>
        public KamikazeWarheadWeapon Warhead
        {
            get
            {
                if (_warhead == null)
                {
                    _warhead = GetComponentInParent<KamikazeWarheadWeapon>();
                }

                return _warhead;
            }
        }

        private void Awake()
        {
            ammo = 1;
            Rearmable = false;
        }

        public override void AttachToHardpoint(Aircraft aircraft, Hardpoint hardpoint, WeaponMount weaponMount)
        {
            base.AttachToHardpoint(aircraft, hardpoint, weaponMount);

            // The warhead component is on the parent object, so the game has attached it already.
            ammo = IsLive ? 1 : 0;
        }

        private bool IsLive
        {
            get { return Warhead != null && Warhead.IsPrimary && !Warhead.HasDetonated; }
        }

        public override int GetAmmoLoaded()
        {
            return IsLive ? 1 : 0;
        }

        public override int GetAmmoTotal()
        {
            return GetAmmoLoaded();
        }

        public override int GetFullAmmo()
        {
            return Warhead != null && Warhead.IsPrimary ? 1 : 0;
        }
    }
}
