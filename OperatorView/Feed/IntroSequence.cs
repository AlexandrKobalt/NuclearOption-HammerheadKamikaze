using System;
using System.Collections.Generic;
using HammerheadKamikaze.OperatorView.Feed.Model;
using HammerheadKamikaze.OperatorView.Telemetry;
using HammerheadKamikaze.OperatorView.Terminal;
using HammerheadKamikaze.OperatorView.Ui;
using HammerheadKamikaze.Warhead;
using NuclearOption.Networking;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// The connect sequence on <see cref="FeedOverlay"/>. Full (drone on the ground): the ground station
    /// (<see cref="StationScreen"/>) waits for the throttle or the engine start, then the drone boots and the station
    /// prints its log; once the camera on board is up, colour bars stand in until the video link holds, and the picture
    /// fades in. A drone that starts moving ends the log early. Quick (already flying, e.g. launched from a transport): a
    /// small window over the live picture. Restore (back from an external camera): nothing. Minimal (intro switched off):
    /// a short fade from black.
    /// </summary>
    internal sealed class IntroSequence
    {
        private enum Phase
        {
            Waiting,
            Station,
            Bars,
            Window,
            LinkUp,
            Live
        }

        private enum Mode
        {
            Full,
            Quick,
            Restore,
            Minimal
        }

        // The station gives way to the bars, then the bars stand alone.
        private const float StationFadeDuration = 0.3f;
        private const float BarsDuration = 0.9f;
        private const float BarsOnTheMove = 0.3f;
        private const float LinkUpDuration = 0.5f;
        private const float WindowDuration = 1.5f;
        // Above the speed at the start: a ship under the drone moves too.
        private const float MovingSpeed = 2f;
        private const float ThrottleTouched = 0.01f;

        // Drones the player has already connected to this session (for IntroFirstConnectOnly).
        private static readonly HashSet<int> ConnectedAircraft = new HashSet<int>();

        private readonly FeedOverlay _overlay;
        private readonly Aircraft _aircraft;
        private readonly FeedTelemetry _telemetry;
        private readonly DroneDrawing _drawing;
        private readonly string _unit;
        private readonly string _operator;
        private readonly Mode _mode;

        private Phase _phase;
        private float _phaseTime;
        private int _linesPrinted;
        private float _barsDuration;
        private bool _captionShown;
        private float _lastBlip;
        private bool _engineSeenOff;
        private float _startSpeed;
        private bool? _caretOn;
        private StationLog _log;

        public IntroSequence(FeedOverlay overlay, Aircraft aircraft, string unitLabel, FeedTelemetry telemetry, DroneDrawing drawing)
        {
            _overlay = overlay;
            _aircraft = aircraft;
            _telemetry = telemetry;
            _drawing = drawing;
            _unit = unitLabel;
            _operator = ResolveOperatorName();
            _mode = ChooseMode(aircraft);
            RememberConnection(aircraft);
            Start();
        }

        /// <summary>How far the live feed (HUD, picture effects) has faded in: 0 during the intro, 1 once live.</summary>
        public float Reveal { get; private set; }

        /// <summary>Extra interference while the picture locks during link-up, 0..1.</summary>
        public float LinkUpSpike { get; private set; }

        public bool IsLive
        {
            get { return _phase == Phase.Live; }
        }

        /// <summary>True from the link-up on: the live picture is (partly) visible and its interference applies.</summary>
        public bool PictureVisible
        {
            get { return _phase >= Phase.Window; }
        }

        public void Update(float dt)
        {
            if (_phase == Phase.Live)
            {
                return;
            }

            // The overlay would hide the pause menu, so it steps aside and the sequence waits.
            _overlay.Visible = !GameplayUI.GameIsPaused;
            if (GameplayUI.GameIsPaused)
            {
                return;
            }

            if (_phase <= Phase.Window && SkipKey.Pressed())
            {
                SetPhase(Phase.LinkUp);
            }

            _phaseTime += dt;
            switch (_phase)
            {
                case Phase.Waiting:
                    UpdateWaiting();
                    break;
                case Phase.Station:
                    UpdateStation();
                    break;
                case Phase.Bars:
                    UpdateBars(dt);
                    break;
                case Phase.Window:
                    UpdateWindow();
                    break;
                case Phase.LinkUp:
                    UpdateLinkUp();
                    break;
            }
        }

        // ------------------------------------------------------------------ phases

        private void Start()
        {
            _overlay.Reset();
            _overlay.Visible = true;

            switch (_mode)
            {
                case Mode.Full:
                    _startSpeed = _aircraft.speed;
                    SetPhase(Phase.Waiting);
                    FeedAudio.PlayPowerOn();
                    break;
                case Mode.Quick:
                    SetPhase(Phase.Window);
                    break;
                case Mode.Restore:
                    SetPhase(Phase.Live);
                    break;
                default:
                    SetPhase(Phase.LinkUp);
                    break;
            }
        }

        private void SetPhase(Phase phase)
        {
            _phase = phase;
            _phaseTime = 0f;

            switch (phase)
            {
                case Phase.Waiting:
                    _overlay.Backdrop.enabled = true;
                    break;
                case Phase.Station:
                    _log = new StationLog(Data());
                    break;
                case Phase.Bars:
                    // Under the last page of the station, which fades out over them.
                    _overlay.Card.gameObject.SetActive(true);
                    if (Moving())
                    {
                        _barsDuration = BarsOnTheMove;
                        FeedAudio.PlayShortTestTone();
                    }
                    else
                    {
                        _barsDuration = BarsDuration;
                        FeedAudio.PlayTestTone();
                    }

                    break;
                case Phase.Window:
                    // The drone is flying: the picture stays visible around the window.
                    Reveal = 1f;
                    break;
                case Phase.LinkUp:
                    LinkUpSpike = _mode == Mode.Quick ? 0f : 1f;
                    // Without an intro the picture fades in from black, otherwise it cuts in.
                    _overlay.Backdrop.enabled = _mode == Mode.Minimal;
                    _overlay.Card.gameObject.SetActive(false);
                    _overlay.CardTear.Hide();
                    _overlay.Screen.Hide();
                    FeedAudio.PlayLinkUp();
                    break;
                case Phase.Live:
                    Reveal = 1f;
                    LinkUpSpike = 0f;
                    _overlay.Reset();
                    _overlay.Visible = false;
                    break;
            }
        }

        private void UpdateWaiting()
        {
            if (Started())
            {
                SetPhase(Phase.Station);
                UpdateStation();
                return;
            }

            // Redrawn only when it blinks.
            bool caret = Mathf.Repeat(_phaseTime, 1f) < 0.6f;
            if (caret != _caretOn)
            {
                _caretOn = caret;
                _overlay.Screen.Begin();
                StationScreen.DrawWaiting(_overlay.Screen.Canvas, Data(), caret);
                _overlay.Screen.End();
            }
        }

        private void UpdateStation()
        {
            _overlay.Screen.Begin();
            StationScreen.Draw(_overlay.Screen.Canvas, _drawing, _log, Data(), _phaseTime);
            _overlay.Screen.End();

            int printed = _log.Printed(_phaseTime);
            if (printed > _linesPrinted && Time.unscaledTime - _lastBlip > 0.07f)
            {
                _linesPrinted = printed;
                _lastBlip = Time.unscaledTime;
                FeedAudio.PlayBlip();
            }

            if (_phaseTime >= _log.Length || Moving())
            {
                SetPhase(Phase.Bars);
            }
        }

        private void UpdateBars(float dt)
        {
            if (_phaseTime < StationFadeDuration)
            {
                _overlay.Screen.Alpha = 1f - _phaseTime / StationFadeDuration;
                return;
            }

            if (!_captionShown)
            {
                _captionShown = true;
                _overlay.Screen.Alpha = 1f;
                _overlay.ShowBars("Connecting video", TerminalPalette.Bright);
            }

            float t = Mathf.Clamp01((_phaseTime - StationFadeDuration) / _barsDuration);
            _overlay.AnimateNoise(dt);
            _overlay.SetNoise(0.4f * t * t);
            _overlay.CardTear.Show(_overlay.CardImage.texture, false, t, _phaseTime);
            if (t >= 1f)
            {
                SetPhase(Phase.LinkUp);
            }
        }

        // The throttle, or the engine switched on by its own key.
        private bool Started()
        {
            if (_aircraft != null && !_aircraft.Ignition)
            {
                _engineSeenOff = true;
            }

            return Throttle() > ThrottleTouched || Moving() || (_engineSeenOff && _aircraft != null && _aircraft.Ignition);
        }

        private bool Moving()
        {
            return _aircraft != null && Mathf.Abs(_aircraft.speed - _startSpeed) > MovingSpeed;
        }

        private void UpdateWindow()
        {
            _overlay.Screen.Alpha = 1f - Mathf.Clamp01((_phaseTime - (WindowDuration - 0.25f)) / 0.25f);
            _overlay.Screen.Begin();
            ReconnectWindow.Draw(_overlay.Screen.Canvas, _drawing, Data(), _phaseTime / WindowDuration);
            _overlay.Screen.End();

            if (_phaseTime >= WindowDuration)
            {
                SetPhase(Phase.Live);
            }
        }

        private void UpdateLinkUp()
        {
            float t = Mathf.Clamp01(_phaseTime / LinkUpDuration);

            if (_mode != Mode.Quick)
            {
                Reveal = t;
                LinkUpSpike = 1f - t;
            }

            // The picture comes up behind a flash.
            _overlay.Backdrop.color = new Color(0f, 0f, 0f, 1f - t);
            _overlay.SetNoise(_mode == Mode.Full ? 0.3f * (1f - t) : 0f);
            _overlay.Flash.enabled = true;
            _overlay.Flash.color = new Color(0.8f, 1f, 0.8f, 0.3f * (1f - t));

            if (t >= 1f)
            {
                SetPhase(Phase.Live);
            }
        }

        // ------------------------------------------------------------------ data

        private float Throttle()
        {
            ControlInputs inputs = _aircraft != null ? _aircraft.GetInputs() : null;
            return inputs != null ? Mathf.Clamp01(inputs.throttle) : 0f;
        }

        private BootData Data()
        {
            var data = new BootData
            {
                Unit = _unit,
                Profile = StationPage.FileName(_unit),
                Operator = _operator,
                HasRelay = _telemetry.HasBase,
                Relay = _telemetry.BaseName.Replace('\n', ' '),
                RelayDistance = _telemetry.HasBase ? UnitConverter.DistanceReading(_telemetry.BaseDistance) : "--",
                LineOfSight = _telemetry.HasLineOfSight,
                Faction = _aircraft != null && _aircraft.NetworkHQ != null ? _aircraft.NetworkHQ.faction.factionName : "local",
                Map = MapName(),
                HasWeapons = _aircraft != null && _aircraft.weaponStations.Count > 0,
                HasRadar = _aircraft != null && _aircraft.radar != null,
                HasJammer = _aircraft != null && _aircraft.countermeasureManager != null && _aircraft.countermeasureManager.TryGetRadarJammer(out _),
                SkipKey = SkipKey.Label
            };

            if (KamikazeWarheadWeapon.TryGet(_aircraft, out KamikazeWarheadWeapon warhead) && !warhead.HasDetonated)
            {
                data.Warhead = warhead.Tier.YieldNumber + " " + warhead.Tier.YieldUnit;
                data.Armed = warhead.IsArmed;
            }

            return data;
        }

        private static string MapName()
        {
            LevelInfo level = NetworkSceneSingleton<LevelInfo>.i;
            string name = level != null && level.LoadedMapSettings != null && level.LoadedMapSettings.MapDetails != null
                ? level.LoadedMapSettings.MapDetails.MapName
                : null;
            return string.IsNullOrEmpty(name) ? "UNKNOWN" : name.ToUpperInvariant().Replace(' ', '_');
        }

        // ------------------------------------------------------------------ setup

        private static Mode ChooseMode(Aircraft aircraft)
        {
            if (!ModConfig.Intro.Value)
            {
                return Mode.Minimal;
            }

            if (ModConfig.IntroFirstConnectOnly.Value && ConnectedAircraft.Contains(aircraft.GetInstanceID()))
            {
                return Mode.Restore;
            }

            // Do not black out the screen while the drone is already flying (e.g. launched from a transport).
            bool onGround = aircraft.radarAlt < 5f && aircraft.speed < 15f;
            return onGround ? Mode.Full : Mode.Quick;
        }

        private static void RememberConnection(Aircraft aircraft)
        {
            ConnectedAircraft.Add(aircraft.GetInstanceID());
            if (ConnectedAircraft.Count > 64)
            {
                ConnectedAircraft.Clear();
                ConnectedAircraft.Add(aircraft.GetInstanceID());
            }
        }

        private static string ResolveOperatorName()
        {
            try
            {
                if (GameManager.GetLocalPlayer(out Player player))
                {
                    string name = player.GetDisplayName(PlayerNameContext.Other);
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        return TextFormat.Truncate(name.Trim(), 24);
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Operator feed: could not read player name: {ex.Message}");
            }

            return "Operator-1";
        }
    }
}
