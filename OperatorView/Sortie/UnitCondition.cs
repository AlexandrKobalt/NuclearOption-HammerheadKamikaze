using HarmonyLib;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Sortie
{
    /// <summary>How badly a unit is damaged, from the hit points of its parts.</summary>
    internal static class UnitCondition
    {
        private const float FullHitPoints = 100f;

        private static readonly AccessTools.FieldRef<UnitPart, bool> CriticalPart =
            AccessTools.FieldRefAccess<UnitPart, bool>("criticalPart");

        /// <summary>
        /// 0 = intact, 1 = gone: the average loss over the parts, or the loss of the worst critical part if that is
        /// higher (the unit dies with that part). -1 if the unit has no parts to judge by.
        /// </summary>
        public static float Damage(Unit unit)
        {
            if (unit == null || unit.damageables == null)
            {
                return -1f;
            }

            float total = 0f;
            float worstCritical = 0f;
            int count = 0;
            foreach (DamageablePart damageable in unit.damageables)
            {
                if (damageable.Damageable is UnitPart part && part != null)
                {
                    float loss = Mathf.Clamp01(1f - part.hitPoints / FullHitPoints);
                    total += loss;
                    count++;
                    if (CriticalPart(part))
                    {
                        worstCritical = Mathf.Max(worstCritical, loss);
                    }
                }
            }

            return count > 0 ? Mathf.Max(total / count, worstCritical) : -1f;
        }
    }
}
