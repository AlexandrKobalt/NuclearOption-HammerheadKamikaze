# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.5.1] - 2026-12-22

### Changed
- The sortie report puts less load on the game.

### Fixed
- The armed warhead of a drone that was shot down did not go off on impact if the drone was flown by a client.

## [0.5.0] - 2026-12-22

### Changed
- New look of the connection and signal loss screens.
- New look of the sortie report: enemy and friendly losses are listed separately, friendly losses are subtracted from the total, and destroyed units are shown as models.

### Removed
- The `REC` indicator on the HUD.

### Fixed
- `RANGE` no longer jumps during maneuvers.

## [0.4.0] - 2026-12-22

### Added
- Detonating the warhead on command.

### Changed
- Warheads have been rebalanced: mass, price and drone signature.

### Fixed
- Ramming an aircraft is no longer treated as hitting the ground.

## [0.3.0] - 2026-12-22

### Added
- New drone HUD.
- New connection screens.
- Sortie report. It replaces the previous screen shown after the drone is lost.

### Changed
- With `CustomFlightHud = false` you get the standard HUD without the telemetry strip.

### Removed
- The `TelemetryStripPosition` and `TelemetryStripDetails` settings.

### Fixed
- Distance flown is no longer overstated.
- `RANGE` is more accurate and is not shown on the ground.

## [0.2.1] - 2026-12-21

### Fixed
- The drone HUD is no longer drawn over the map and the pause menu: it now shows and hides exactly like the standard HUD.

### Changed
- **Settings were renamed** so that each name says what the setting does. If you changed any of them, set the values again under the new names. The old `[Presentation]` section can be deleted.
  - Section `[Presentation]` → `[OperatorView]`.
  - `EnableOperatorFeedFx` → `Enabled` (turns the whole operator view on or off).
  - `FeedIntro` → `Intro`, `FeedIntroFirstConnectOnly` → `IntroFirstConnectOnly`, `FeedIntroSkipKey` → `IntroSkipKey`.
  - `FeedSounds` → `Sounds`, `FeedInterferenceSensitivity` → `InterferenceSensitivity`.
  - `FeedHudPosition` → `TelemetryStripPosition`, `FeedTelemetry` → `TelemetryStripDetails`. Both only apply when `CustomFlightHud = false`.

### Removed
- `AiTerminalRangeMeters`, `AiIgnoreEvadeRangeMeters` and `AiAirProximityFuseMeters` from the `[AI]` section: they had no effect. Those lines can be deleted from the file.

## [0.2.0] - 2026-12-21

### Added
- **Three warheads:** 400 kg, 2000 kg and a tactical nuclear 1.5 kt. Each one is named after its yield, and the yield is also written on the weapon icon.
- **The nuclear warhead follows the same rules as the game's other tactical weapons:** the mission must allow them, you need the required rank, and the airbase must have warheads in stock.
- **New HUD when flying a drone in first-person view.** It replaces the standard HUD and is styled as a camera feed overlay: speed and altitude on the sides, heading at the bottom, a targeting reticle with a flight-path marker in the centre, and fuel, throttle, endurance, range, position, relay link, structure and wind in the corners. The weapon panel, map and warnings are unchanged.
  Don't like it? Open `BepInEx/config/com.nuclearoption.hammerheadkamikaze.cfg`, set `CustomFlightHud = false` under `[Presentation]` and restart the game to get the standard HUD back.

### Changed
- The yield, weight and price of the warheads can no longer be changed in the config. If you edited the `[Warhead]` section, those values are now ignored and the section can be deleted.
- Switching back to the drone from an external camera no longer shows the "LINK RESTORED" screen: you go straight to the live picture.

## [0.1.0] - 2026-12-18

### Added
- First release.

[0.5.1]: https://github.com/AlexandrKobalt/NuclearOption-HammerheadKamikaze/compare/v0.5.0...v0.5.1
[0.5.0]: https://github.com/AlexandrKobalt/NuclearOption-HammerheadKamikaze/compare/v0.4.0...v0.5.0
[0.4.0]: https://github.com/AlexandrKobalt/NuclearOption-HammerheadKamikaze/compare/v0.3.0...v0.4.0
[0.3.0]: https://github.com/AlexandrKobalt/NuclearOption-HammerheadKamikaze/compare/v0.2.1...v0.3.0
[0.2.1]: https://github.com/AlexandrKobalt/NuclearOption-HammerheadKamikaze/compare/v0.2.0...v0.2.1
[0.2.0]: https://github.com/AlexandrKobalt/NuclearOption-HammerheadKamikaze/compare/v0.1.0...v0.2.0
[0.1.0]: https://github.com/AlexandrKobalt/NuclearOption-HammerheadKamikaze/releases/tag/v0.1.0
