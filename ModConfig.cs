using BepInEx.Configuration;

namespace HammerheadKamikaze
{
    public static class ModConfig
    {
        public static ConfigEntry<float> BlastYieldKg { get; private set; }
        public static ConfigEntry<float> WarheadMassKg { get; private set; }
        public static ConfigEntry<float> WarheadCost { get; private set; }
        public static ConfigEntry<bool> AllowRandomAiLoadout { get; private set; }
        public static ConfigEntry<float> AiTerminalRangeMeters { get; private set; }
        public static ConfigEntry<float> AiIgnoreEvadeRangeMeters { get; private set; }
        public static ConfigEntry<float> AiAirProximityFuseMeters { get; private set; }
        public static ConfigEntry<bool> EnableOperatorFeedFx { get; private set; }
        public static ConfigEntry<bool> FeedIntro { get; private set; }
        public static ConfigEntry<bool> FeedIntroFirstConnectOnly { get; private set; }
        public static ConfigEntry<KeyboardShortcut> FeedIntroSkipKey { get; private set; }
        public static ConfigEntry<bool> FeedSounds { get; private set; }
        public static ConfigEntry<bool> FeedTelemetry { get; private set; }
        public static ConfigEntry<float> FeedInterferenceSensitivity { get; private set; }

        public static void Initialize(ConfigFile config)
        {
            BlastYieldKg = config.Bind(
                "Warhead",
                "BlastYieldKg",
                400f,
                new ConfigDescription(
                    "Explosive yield of the integrated warhead in kg TNT equivalent. " +
                    "Values > 200 kg produce a full Shockwave blast (~96 m shockwave radius and ~147 m fragmentation radius at 400 kg, comparable to a 500 kg bomb / cruise missile warhead).",
                    new AcceptableValueRange<float>(25f, 5000f)));

            WarheadMassKg = config.Bind(
                "Warhead",
                "WarheadMassKg",
                350f,
                new ConfigDescription(
                    "Added mass of the integrated HE-400 warhead in kilograms.",
                    new AcceptableValueRange<float>(10f, 2000f)));

            WarheadCost = config.Bind(
                "Warhead",
                "WarheadCost",
                0.4f,
                new ConfigDescription(
                    "Cost of the integrated warhead in millions of dollars (UnitConverter.ValueReading uses $M: 0.4 = $400k).",
                    new AcceptableValueRange<float>(0f, 20f)));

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

            FeedIntro = config.Bind(
                "Presentation",
                "FeedIntro",
                true,
                "Play the cinematic connect sequence (CRT test card, then a boot console) when you take control of a drone. If false, only a short fade-in is used.");

            FeedIntroFirstConnectOnly = config.Bind(
                "Presentation",
                "FeedIntroFirstConnectOnly",
                true,
                "Play the full intro only the first time you connect to a given drone. Switching back from an external camera shows a short 'LINK RESTORED' instead.");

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
