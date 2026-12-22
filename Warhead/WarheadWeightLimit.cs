using HarmonyLib;
using TMPro;
using UnityEngine.UI;

namespace HammerheadKamikaze.Warhead
{
    /// <summary>
    /// The take-off weight limit in the loadout menu for a drone whose warhead raises it. The limit is a field of the
    /// definition shared by every Q-4D, so it stays untouched and only what the menu shows is corrected.
    /// </summary>
    internal static class WarheadWeightLimit
    {
        private static readonly AccessTools.FieldRef<AircraftSelectionMenu, Aircraft> PreviewAircraft =
            AccessTools.FieldRefAccess<AircraftSelectionMenu, Aircraft>("previewAircraft");

        private static readonly AccessTools.FieldRef<AircraftSelectionMenu, AircraftInfo> Info =
            AccessTools.FieldRefAccess<AircraftSelectionMenu, AircraftInfo>("aircraftInfo");

        private static readonly AccessTools.FieldRef<AircraftSelectionMenu, float> GrossWeight =
            AccessTools.FieldRefAccess<AircraftSelectionMenu, float>("cachedGrossWeight");

        private static readonly AccessTools.FieldRef<AircraftSelectionMenu, TMP_Text> GrossWeightText =
            AccessTools.FieldRefAccess<AircraftSelectionMenu, TMP_Text>("grossWeight");

        private static readonly AccessTools.FieldRef<AircraftSelectionMenu, Image> OverWeight =
            AccessTools.FieldRefAccess<AircraftSelectionMenu, Image>("overWeight");

        /// <summary>The overweight mark, which the menu sets every frame.</summary>
        public static void CorrectMark(AircraftSelectionMenu menu)
        {
            if (TryGetLimit(menu, out float limit))
            {
                OverWeight(menu).enabled = GrossWeight(menu) > limit;
            }
        }

        /// <summary>The "weight / limit" line, written when the loadout changes.</summary>
        public static void CorrectReadout(AircraftSelectionMenu menu)
        {
            if (TryGetLimit(menu, out float limit))
            {
                GrossWeightText(menu).text = UnitConverter.WeightReading(GrossWeight(menu)) + " / " + UnitConverter.WeightReading(limit);
            }
        }

        private static bool TryGetLimit(AircraftSelectionMenu menu, out float limit)
        {
            limit = 0f;
            AircraftInfo info = Info(menu);
            if (info == null
                || !KamikazeWarheadWeapon.TryGet(PreviewAircraft(menu), out KamikazeWarheadWeapon warhead)
                || warhead.Tier.ExtraWeightLimitKg <= 0f)
            {
                return false;
            }

            limit = info.maxWeight + warhead.Tier.ExtraWeightLimitKg;
            return true;
        }
    }
}
