using BepInEx.Configuration;

namespace HammerheadKamikaze
{
    /// <summary>Screen edge a panel is docked to.</summary>
    public enum ScreenEdge
    {
        Bottom,
        Top
    }

    /// <summary>
    /// Player settings. Section and key names are what players see in the .cfg file: they may be renamed when they
    /// no longer match what the setting does, but every such change goes to CHANGELOG.md (old name → new name).
    /// Sections follow the mod's features.
    /// </summary>
    public static class ModConfig
    {
        private const string AiSection = "AI";
        private const string OperatorViewSection = "OperatorView";

        public static ConfigEntry<bool> AllowRandomAiLoadout { get; private set; }

        public static ConfigEntry<bool> OperatorViewEnabled { get; private set; }
        public static ConfigEntry<bool> CustomFlightHud { get; private set; }
        public static ConfigEntry<bool> Intro { get; private set; }
        public static ConfigEntry<bool> IntroFirstConnectOnly { get; private set; }
        public static ConfigEntry<KeyboardShortcut> IntroSkipKey { get; private set; }
        public static ConfigEntry<bool> Sounds { get; private set; }
        public static ConfigEntry<float> InterferenceSensitivity { get; private set; }
        public static ConfigEntry<ScreenEdge> TelemetryStripPosition { get; private set; }
        public static ConfigEntry<bool> TelemetryStripDetails { get; private set; }

        public static void Initialize(ConfigFile config)
        {
            AllowRandomAiLoadout = config.Bind(
                AiSection,
                "AllowRandomAiLoadout",
                false,
                "Allow standard airbase-spawned AI Q-4D Hammerhead drones to randomly select the kamikaze warhead loadout.");

            OperatorViewEnabled = config.Bind(
                OperatorViewSection,
                "Enabled",
                true,
                "Turn the operator view on for any drone (Pilot.Category.Mechanical) flown in first-person view: the video-link look of the picture, the connect intro, the operator HUD and the \"link terminated\" screen. If false, drones are flown with the plain vanilla view and every other setting in this section is ignored.");

            CustomFlightHud = config.Bind(
                OperatorViewSection,
                "CustomFlightHud",
                true,
                "Replace the vanilla flight HUD (heading tape, pitch ladder, speed, altitude, G, fuel, throttle, clocks) with the operator HUD. Weapon panel, map and warnings stay vanilla. If false, the vanilla HUD is kept and the telemetry strip (TelemetryStripPosition, TelemetryStripDetails) adds the data it lacks.");

            Intro = config.Bind(
                OperatorViewSection,
                "Intro",
                true,
                "Play the connect sequence (CRT test card, then a boot console) when you take control of a drone. If false, only a short fade-in is used.");

            IntroFirstConnectOnly = config.Bind(
                OperatorViewSection,
                "IntroFirstConnectOnly",
                true,
                "Play the intro only the first time you connect to a given drone. Switching back from an external camera restores the live picture at once, without any intro.");

            IntroSkipKey = config.Bind(
                OperatorViewSection,
                "IntroSkipKey",
                new KeyboardShortcut(UnityEngine.KeyCode.Return),
                "Key that skips the intro while it plays.");

            Sounds = config.Bind(
                OperatorViewSection,
                "Sounds",
                true,
                "Play the test-card tone, console blips and interference crackle (all generated in code, no audio files).");

            InterferenceSensitivity = config.Bind(
                OperatorViewSection,
                "InterferenceSensitivity",
                1f,
                new ConfigDescription(
                    "How strongly real flight events disturb the picture: high G, a hard dive towards the ground, an incoming missile, structural damage, terrain blocking the line of sight to the relay base. 0 disables reactive interference.",
                    new AcceptableValueRange<float>(0f, 3f)));

            TelemetryStripPosition = config.Bind(
                OperatorViewSection,
                "TelemetryStripPosition",
                ScreenEdge.Bottom,
                "Only when CustomFlightHud is false. Screen edge of the telemetry strip shown over the vanilla HUD. Change it if the strip covers part of your HUD layout.");

            TelemetryStripDetails = config.Bind(
                OperatorViewSection,
                "TelemetryStripDetails",
                true,
                "Only when CustomFlightHud is false. Show the full telemetry in the strip (airframe, distance flown, endurance, range, relay link, structure, wind). If false, the strip shows only REC and the flight time.");
        }
    }
}
