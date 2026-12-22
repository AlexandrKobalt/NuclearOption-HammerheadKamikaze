# Changelog

## 0.4.0

### New
- Detonating the warhead on command.

### Changed
- Warheads have been rebalanced: mass, price and drone signature.

### Fixed
- Ramming an aircraft is no longer treated as hitting the ground.

## 0.3.0

### New
- New drone HUD.
- New connection screens.
- Sortie report. It replaces the previous screen shown after the drone is lost.

### Changed
- With `CustomFlightHud = false` you get the standard HUD without the telemetry strip. The `TelemetryStripPosition` and `TelemetryStripDetails` settings have been removed.

### Fixed
- Distance flown is no longer overstated.
- `RANGE` is more accurate and is not shown on the ground.

## 0.2.1

### Fixed
- The drone HUD is no longer drawn over the map and the pause menu: it now shows and hides exactly like the standard HUD.

### Changed
- **Settings were renamed** so that each name says what the setting does. If you changed any of them, set the values again under the new names. The old `[Presentation]` section can be deleted.
  - Section `[Presentation]` → `[OperatorView]`.
  - `EnableOperatorFeedFx` → `Enabled` (turns the whole operator view on or off).
  - `FeedIntro` → `Intro`, `FeedIntroFirstConnectOnly` → `IntroFirstConnectOnly`, `FeedIntroSkipKey` → `IntroSkipKey`.
  - `FeedSounds` → `Sounds`, `FeedInterferenceSensitivity` → `InterferenceSensitivity`.
  - `FeedHudPosition` → `TelemetryStripPosition`, `FeedTelemetry` → `TelemetryStripDetails`. Both only apply when `CustomFlightHud = false`.
- `AiTerminalRangeMeters`, `AiIgnoreEvadeRangeMeters` and `AiAirProximityFuseMeters` were removed from the `[AI]` section: they had no effect. Those lines can be deleted from the file.

## 0.2.0

### New
- **Three warheads:** 400 kg, 2000 kg and a tactical nuclear 1.5 kt. Each one is named after its yield, and the yield is also written on the weapon icon.
- **The nuclear warhead follows the same rules as the game's other tactical weapons:** the mission must allow them, you need the required rank, and the airbase must have warheads in stock.
- **New HUD when flying a drone in first-person view.** It replaces the standard HUD and is styled as a camera feed overlay: speed and altitude on the sides, heading at the bottom, a targeting reticle with a flight-path marker in the centre, and fuel, throttle, endurance, range, position, relay link, structure and wind in the corners. The weapon panel, map and warnings are unchanged.
  Don't like it? Open `BepInEx/config/com.nuclearoption.hammerheadkamikaze.cfg`, set `CustomFlightHud = false` under `[Presentation]` and restart the game to get the standard HUD back.

### Changed
- The yield, weight and price of the warheads can no longer be changed in the config. If you edited the `[Warhead]` section, those values are now ignored and the section can be deleted.
- Switching back to the drone from an external camera no longer shows the "LINK RESTORED" screen: you go straight to the live picture.

## 0.1.0
First release.
