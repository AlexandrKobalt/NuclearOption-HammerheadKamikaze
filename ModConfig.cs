using BepInEx.Configuration;

namespace HammerheadKamikaze
{
    /// <summary>Where the operator-feed telemetry panel is docked.</summary>
    public enum FeedHudPosition
    {
        Bottom,
        Top
    }

    public static class ModConfig
    {
        public static ConfigEntry<FeedHudPosition> FeedHudPlacement { get; private set; }
        public static ConfigEntry<bool> AllowRandomAiLoadout { get; private set; }
        public static ConfigEntry<float> AiTerminalRangeMeters { get; private set; }
        public static ConfigEntry<float> AiIgnoreEvadeRangeMeters { get; private set; }
        public static ConfigEntry<float> AiAirProximityFuseMeters { get; private set; }
        public static ConfigEntry<bool> EnableOperatorFeedFx { get; private set; }
        public static ConfigEntry<bool> CustomFlightHud { get; private set; }
        public static ConfigEntry<bool> FeedIntro { get; private set; }
        public static ConfigEntry<bool> FeedIntroFirstConnectOnly { get; private set; }
        public static ConfigEntry<KeyboardShortcut> FeedIntroSkipKey { get; private set; }
        public static ConfigEntry<bool> FeedSounds { get; private set; }
        public static ConfigEntry<bool> FeedTelemetry { get; private set; }
        public static ConfigEntry<float> FeedInterferenceSensitivity { get; private set; }

        public static void Initialize(ConfigFile config)
        {
            AllowRandomAiLoadout = config.Bind(
                "AI",
                "AllowRandomAiLoadout",
                false,
                "Allow standard airbase-spawned AI Q-4D Hammerhead drones to randomly select the kamikaze warhead loadout.");

            AiTerminalRangeMeters = config.Bind(
                "AI",
                "AiTerminalRangeMeters",
                2800f,
                new ConfigDescription(
                    "Slant range in meters at which a kamikaze AI Q-4D arms the warhead and commits to its terminal dive.",
                    new AcceptableValueRange<float>(500f, 15000f)));

            AiIgnoreEvadeRangeMeters = config.Bind(
                "AI",
                "AiIgnoreEvadeRangeMeters",
                1000f,
                new ConfigDescription(
                    "Range to target in meters below which a kamikaze AI ignores incoming SAM/AAM evasion maneuvers and flies straight into the target.",
                    new AcceptableValueRange<float>(0f, 10000f)));

            AiAirProximityFuseMeters = config.Bind(
                "AI",
                "AiAirProximityFuseMeters",
                7f,
                new ConfigDescription(
                    "Proximity fuse trigger radius in meters for kamikaze AI engaging airborne targets.",
                    new AcceptableValueRange<float>(1f, 50f)));

            EnableOperatorFeedFx = config.Bind(
                "Presentation",
                "EnableOperatorFeedFx",
                true,
                "Show the simulated operator video-link feed (connect animation, scanline overlay, telemetry, reactive interference) when piloting any drone (Pilot.Category.Mechanical) in first-person view.");

            CustomFlightHud = config.Bind(
                "Presentation",
                "CustomFlightHud",
                true,
                "Replace the vanilla flight HUD (heading tape, pitch ladder, speed, altitude, G, fuel, throttle, clocks) with the operator HUD while flying a drone in first-person view. Weapon panel, map and warnings stay vanilla. If false, the vanilla HUD is left untouched.");

            FeedIntro = config.Bind(
                "Presentation",
                "FeedIntro",
                true,
                "Play the cinematic connect sequence (CRT test card, then a boot console) when you take control of a drone. If false, only a short fade-in is used.");

            FeedIntroFirstConnectOnly = config.Bind(
                "Presentation",
                "FeedIntroFirstConnectOnly",
                true,
                "Play the intro only the first time you connect to a given drone. Switching back from an external camera restores the live feed instantly, without any intro.");

            FeedIntroSkipKey = config.Bind(
                "Presentation",
                "FeedIntroSkipKey",
                new KeyboardShortcut(UnityEngine.KeyCode.Return),
                "Key that skips the intro while it plays.");

            FeedSounds = config.Bind(
                "Presentation",
                "FeedSounds",
                true,
                "Play the test-card tone, console blips and interference crackle (all generated in code, no audio files).");

            FeedTelemetry = config.Bind(
                "Presentation",
                "FeedTelemetry",
                true,
                "Show the live telemetry panel (endurance, range, relay link, structure, wind, threat) that is not shown on the vanilla HUD.");

            FeedHudPlacement = config.Bind(
                "Presentation",
                "FeedHudPosition",
                FeedHudPosition.Bottom,
                "Screen edge where the operator telemetry panel (REC, link, range, relay, structure, wind) is docked. Change it if it covers part of your HUD layout.");

            FeedInterferenceSensitivity = config.Bind(
                "Presentation",
                "FeedInterferenceSensitivity",
                1f,
                new ConfigDescription(
                    "How strongly real flight events disturb the picture: high G, a hard dive towards the ground, an incoming missile, structural damage, terrain blocking the line of sight to the relay base. 0 disables reactive interference.",
                    new AcceptableValueRange<float>(0f, 3f)));
        }
    }
}
