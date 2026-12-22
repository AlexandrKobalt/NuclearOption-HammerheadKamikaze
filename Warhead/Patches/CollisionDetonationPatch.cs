using HammerheadKamikaze.Core;
using HammerheadKamikaze.Warhead.Network;
using HarmonyLib;
using UnityEngine;

namespace HammerheadKamikaze.Warhead.Patches
{
    /// <summary>
    /// An armed warhead explodes when the drone hits anything: a unit, a building, a ship or the ground.
    /// A drone that was already shot down keeps its warhead live, but only the fuselage part that carries it
    /// (or the cockpit) triggers the blast, so falling debris does not.
    /// </summary>
    [HarmonyPatch(typeof(AeroPart), "OnCollisionEnter", typeof(Collision))]
    internal static class CollisionDetonationPatch
    {
        // Ignores resting contact and micro-jitter while the drone is parked or spawning.
        private const float MinImpactSpeedSqr = 4f;

        [HarmonyPostfix]
        private static void Postfix(AeroPart __instance, Collision collision)
        {
            Unit parent = __instance.parentUnit;
            if (!KamikazeWarheadWeapon.TryGet(parent, out KamikazeWarheadWeapon warhead) || !warhead.IsArmed || warhead.HasDetonated)
            {
                return;
            }

            // The machine that simulates the drone's physics is the authority for impacts: the server for AI drones and
            // the host's own drone, the owner's client for a player-flown drone (the server only has a network copy).
            if (!parent.LocalSim || __instance.IsDetached())
            {
                return;
            }

            if (collision.relativeVelocity.sqrMagnitude < MinImpactSpeedSqr)
            {
                return;
            }

            Collider other = collision.collider;
            Unit hitUnit = FindUnit(other);
            if (hitUnit == parent)
            {
                return;
            }

            Aircraft aircraft = parent as Aircraft;
            if (parent.disabled && aircraft != null && __instance != warhead.AttachedPart && __instance != aircraft.cockpit)
            {
                return;
            }

            ContactPoint contact = collision.GetContact(0);
            bool hitTerrain = hitUnit == null;
            if (NetworkRole.IsServer)
            {
                WarheadDetonator.Detonate(warhead, contact.point, contact.normal, hitArmor: !hitTerrain, hitTerrain: hitTerrain);
            }
            else
            {
                // Remote client: the server spawns the blast, the game replicates the effect to everyone.
                if (WarheadNetwork.RequestDetonation(contact.point, contact.normal, hitArmor: !hitTerrain, hitTerrain: hitTerrain))
                {
                    warhead.MarkDetonationRequested();
                }
            }
        }

        // Asked the way the game asks. An aircraft part that has its own physics is detached from the aircraft in
        // the scene, so only the part itself knows its unit.
        private static Unit FindUnit(Collider other)
        {
            if (other == null)
            {
                return null;
            }

            Unit unit = other.GetComponentInParent<IDamageable>()?.GetUnit();
            return unit != null ? unit : other.GetComponentInParent<Unit>();
        }
    }
}
