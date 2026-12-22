# Hammerhead Kamikaze

[![Downloads](https://img.shields.io/github/downloads/AlexandrKobalt/NuclearOption-HammerheadKamikaze/total)](https://github.com/AlexandrKobalt/NuclearOption-HammerheadKamikaze/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A gameplay mod for **Nuclear Option** (0.35 "Cold Front", Unity 6) that turns the **Q-4D Hammerhead** drone into a one-way attack drone.

## Features

- **Kamikaze Warhead 400 kg / 2000 kg / 1.5 kt** - three new weapon options for the Q-4D Hammerhead (in the "Inner Weapon Bay" hardpoint set), named and labelled by their yield: a cheap conventional warhead, a heavier and pricier one with a much wider blast, and a tactical nuclear one. The nuclear option uses the game's own tactical-weapon rules: the mission must allow tactical weapons and the airbase must have warheads in stock. With the warhead station selected, the fire button does not launch anything: each press toggles **SAFE / ARMED**. An armed drone detonates when it hits a unit, building, ship, the ground or water, or when the part carrying the warhead is shattered. An armed warhead can also be set off in the air: select `DETONATE` and press fire. The blast is a real game explosion (shockwave and fragmentation), so kills are credited to the drone's owner.
- **UCAV1 (Kamikaze)** - a new weapon option for the **C-75 Mercator** drop bays that carries Hammerheads already fitted with the warhead.
- **Drone operator view** - in first-person view from any drone (`Pilot.Category.Mechanical`) you see a simulated video-link feed. Everything can be switched off in the config.

| | 400 kg | 2000 kg | 1.5 kt |
|---|---|---|---|
| Mass | 200 kg | 500 kg | 600 kg |
| Price | $0.3M | $1.5M | $12M |
| RCS | 0.0003 | 0.0005 | 0.0010 |
| Visual detection range | 70% | 85% | 100% |
| IR signature | 50% | 70% | 100% |

100% is a drone without a warhead.

## Drone operator view

**Connection screens.** On the ground: the ground station waits for throttle input and boots the drone, with a log in the style of the game's cockpits; then the onboard camera connects through colour bars. The log is cut short once the drone starts moving. In the air: a short window over the live picture. `Enter` skips.

**Drone HUD.** Replaces the vanilla flight HUD:

- heading, pitch ladder with flight-path marker, speed, G, angle of attack;
- altitude above sea level, radio altitude, vertical speed;
- fuel, throttle, endurance, range;
- relay base and line of sight, hull, wind, distance flown, position and time;
- warhead SAFE / ARMED;
- alerts: bingo fuel, time to ground, missile warning, signal interference.

The target camera window is moved to the right.

**Interference** follows what happens to the drone: high G, a fast descent, structural damage, a missile warning, lost line of sight to the relay base.

**Sortie report.** Shown after the drone is lost: how it was lost, flight time, maximum speed, distance, fuel left, impact grid and altitude, enemy and friendly losses with their cost and the net result, and turning models of the units destroyed. A long list scrolls with the `Up` / `Down` arrows or the mouse wheel. `Enter` shows the whole report at once, the next press closes it.

## Installation

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx) (Mono, x64) into the game folder - or let **NOMM** (Nuclear Option Mod Manager) do it.
2. Put `HammerheadKamikaze.dll` into `Nuclear Option/BepInEx/plugins/HammerheadKamikaze/`.
3. Start the game. The log (`BepInEx/LogOutput.log`) should contain `Hammerhead Kamikaze 0.5.0 loaded successfully`.

### Multiplayer

The mod must be installed on the **host/server and on every player** in the lobby: it adds new weapon definitions that all machines must know about. The explosion is spawned by the server and replicated by the game itself; the pilot's client reports the SAFE/ARMED switch and impacts to the server through two small custom network messages (`Warhead/Network/WarheadNetwork.cs`).

## Configuration

`BepInEx/config/com.nuclearoption.hammerheadkamikaze.cfg` is created on first start. Main options:

| Section | Option | Default | Meaning |
|---|---|---|---|
| AI | `AllowRandomAiLoadout` | false | Let airbase AI Hammerheads randomly pick the warhead |
| OperatorView | `Enabled` | true | Operator view for drones in first-person view (picture effects, connection screens, drone HUD, sortie report) |
| OperatorView | `CustomFlightHud` | true | Replace the vanilla flight HUD with the operator HUD and its warnings. If false, drones keep the plain vanilla HUD |
| OperatorView | `Intro`, `IntroFirstConnectOnly`, `IntroSkipKey` | | Connection screens, only on the first connect, key that skips them and closes the sortie report (Enter) |
| OperatorView | `Sounds`, `InterferenceSensitivity` | | Feed sounds, strength of the reactive interference |

## Status and known limitations

- Dropping Hammerheads from the C-75 has not been tested separately.
- AI-controlled kamikaze behaviour is **not implemented yet**: an AI Hammerhead dropped by a C-75 flies like a normal Q-4D and does not arm the warhead.
- Bug reports with a `LogOutput.log` are very welcome.

## Building from source

Requires the .NET SDK and an installed copy of the game with BepInEx.

```
dotnet build -c Release -p:GameDir="C:\path\to\Nuclear Option"
```

The project references the game's own assemblies from `GameDir` (they are not included in this repository). A successful build copies the DLL into `BepInEx/plugins/HammerheadKamikaze/`.

## License

[MIT](LICENSE). The mod ships no assets taken from the game: sounds, textures and the operator-feed overlay are generated in code at runtime. Nuclear Option is a game by Shockfront Studios; this is an unofficial community mod and is not affiliated with them.
