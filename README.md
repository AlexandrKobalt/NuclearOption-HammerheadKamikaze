# Hammerhead Kamikaze

[![Downloads](https://img.shields.io/github/downloads/AlexandrKobalt/NuclearOption-HammerheadKamikaze/total)](https://github.com/AlexandrKobalt/NuclearOption-HammerheadKamikaze/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A gameplay mod for **Nuclear Option** (0.35 "Cold Front", Unity 6) that turns the **Q-4D Hammerhead** drone into a one-way attack drone.

> **AI assistance declaration.** This mod was written with substantial help from a generative AI coding assistant (Claude Code). All code is in this repository, contains no obfuscation, and ships no assets taken from the game: sounds, textures and the operator-feed overlay are generated in code at runtime.

## Features

- **Kamikaze Warhead** - a new weapon option for the Q-4D Hammerhead (in the "Inner Weapon Bay" hardpoint set). With the warhead station selected, the fire button does not launch anything: each press toggles **SAFE / ARMED**. An armed drone detonates when it hits a unit, building, ship, the ground or water, or when the part carrying the warhead is shattered. The blast is a real game explosion (shockwave and fragmentation), so kills are credited to the drone's owner.
- **UCAV1 (Kamikaze) cassette** - a new drone cassette for the **C-75 Mercator** drop bays that carries Hammerheads already fitted with the warhead.
- **Drone operator view** - in first-person view from any drone (`Pilot.Category.Mechanical`) you see a simulated video-link feed: test card and connect sequence, scanlines, live telemetry that the vanilla HUD does not show (endurance and range estimate, relay base and line of sight, structure, wind, time to go, bingo) and interference driven by real events (high G, a hard dive, missile warning, damage). Everything can be switched off in the config.

## Installation

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx) (Mono, x64) into the game folder - or let **NOMM** (Nuclear Option Mod Manager) do it.
2. Put `HammerheadKamikaze.dll` into `Nuclear Option/BepInEx/plugins/HammerheadKamikaze/`.
3. Start the game. The log (`BepInEx/LogOutput.log`) should contain `Hammerhead Kamikaze 0.1.0 loaded successfully`.

### Multiplayer

The mod must be installed on the **host/server and on every player** in the lobby: it adds new weapon definitions that all machines must know about. The explosion is spawned by the server and replicated by the game itself; the pilot's client reports the SAFE/ARMED switch and impacts to the server through two small custom network messages (`Networking/WarheadNetwork.cs`).

## Configuration

`BepInEx/config/com.nuclearoption.hammerheadkamikaze.cfg` is created on first start. Main options:

| Section | Option | Default | Meaning |
|---|---|---|---|
| Warhead | `BlastYieldKg` | 400 | Explosive yield, kg TNT equivalent (> 200 gives a full shockwave) |
| Warhead | `WarheadMassKg` | 350 | Mass added to the drone |
| Warhead | `WarheadCost` | 0.4 | Cost in millions of dollars |
| AI | `AllowRandomAiLoadout` | false | Let airbase AI Hammerheads randomly pick the warhead |
| Presentation | `EnableOperatorFeedFx` | true | Operator video-link overlay |
| Presentation | `FeedIntro`, `FeedIntroSkipKey`, `FeedSounds`, `FeedTelemetry`, `FeedInterferenceSensitivity` | | Intro, skip key (Enter), sounds, telemetry panel, interference strength |

## Status and known limitations

- Tested in single player. The multiplayer synchronisation is implemented but **has not yet been tested with several players** - bug reports with a `LogOutput.log` are very welcome.
- The behaviour of the C-75 cassette in flight has not been tested separately.
- AI-controlled kamikaze behaviour is **not implemented yet**: an AI Hammerhead from the cassette flies like a normal Q-4D and does not arm the warhead. The `AiTerminalRangeMeters`, `AiIgnoreEvadeRangeMeters` and `AiAirProximityFuseMeters` options are reserved and currently do nothing.
- In multiplayer the visual size of the explosion on remote clients comes from the reference missile prefab; damage is computed by the server.

## Building from source

Requires the .NET SDK and an installed copy of the game with BepInEx.

```
dotnet build -c Release -p:GameDir="C:\path\to\Nuclear Option"
```

The project references the game's own assemblies from `GameDir` (they are not included in this repository). A successful build copies the DLL into `BepInEx/plugins/HammerheadKamikaze/`.

## License

[MIT](LICENSE). Nuclear Option is a game by Shockfront Studios; this is an unofficial community mod and is not affiliated with them.
