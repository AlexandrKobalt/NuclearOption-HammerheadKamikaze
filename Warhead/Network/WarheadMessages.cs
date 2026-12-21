using UnityEngine;

namespace HammerheadKamikaze.Warhead.Network
{
    /// <summary>Owner client -> server: the pilot switched the warhead to ARMED or back to SAFE.</summary>
    internal struct WarheadArmMessage
    {
        public bool Armed;
    }

    /// <summary>Owner client -> server: the owner's physics simulation saw the armed drone hit something.</summary>
    internal struct WarheadDetonateMessage
    {
        public GlobalPosition Position;
        public Vector3 Normal;
        public bool HitArmor;
        public bool HitTerrain;
    }
}
