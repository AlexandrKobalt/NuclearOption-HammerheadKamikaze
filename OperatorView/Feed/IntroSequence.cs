using System;
using System.Collections.Generic;
using HammerheadKamikaze.OperatorView.Telemetry;
using HammerheadKamikaze.OperatorView.Terminal;
using HammerheadKamikaze.OperatorView.Ui;
using HammerheadKamikaze.Warhead;
using NuclearOption.Networking;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// The connect sequence on <see cref="FeedOverlay"/>. Full (drone on the ground): CRT power-on, test card that waits
    /// for the throttle, channel switch, ground station console (<see cref="BootScreen"/>) running faster with more
    /// throttle, link-up fade into the live feed. Quick (already flying, e.g. launched from a transport): a small window
    /// over the live picture. Restore (back from an external camera): nothing. Minimal (intro switched off): a short
    /// fade from black.
    /// </summary>
    internal sealed class IntroSequence
    {
        private enum Phase
        {
            TestCard,
            Switch,
            Console,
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

        private const float CardDuration = 0.9f;
        private const float SwitchDuration = 0.2f;
        private const float LinkUpDuration = 0.5f;
        private const float WindowDuration = 1.5f;
        private const float ConsoleAtLowThrottle = 5f;
        private const float ConsoleAtFullThrottle = 1.8f;
        private const float ThrottleTouched = 0.01f;

        // Drones the player has already connected to this session (for IntroFirstConnectOnly).
        private static readonly HashSet<int> ConnectedAircraft = new HashSet<int>();

        private readonly FeedOverlay _overlay;
        private readonly Aircraft _aircraft;
        private readonly FeedTelemetry _telemetry;
        private readonly string _unit;
        private readonly string _operator;
        private readonly Mode _mode;

        private Phase _phase;
        private float _phaseTime;
        private float _progress;
        private int _stepsDone;
        private bool _toneStarted;

        public IntroSequence(FeedOverlay overlay, Aircraft aircraft, string unitLabel, FeedTelemetry telemetry)
        {
            _overlay = overlay;
            _aircraft = aircraft;
            _telemetry = telemetry;
            _unit = unitLabel.ToUpperInvariant();
            _operator = ResolveOperatorName();
            _mode = ChooseMode(aircraft);
            RememberConnection(aircraft);
            Start();
        }

        /// <summary>How far the live feed (HUD, picture effects) has faded in: 0 during the intro, 1 once live.</summary>
        public float Reveal { get; private set; }

        /// <summary>The player's name as the screens print it.</summary>
        public string Operator
        {
            get { return _operator; }
        }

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
                case Phase.TestCard:
                    UpdateTestCard();
                    break;
                case Phase.Switch:
                    UpdateSwitch();
                    break;
                case Phase.Console:
                    UpdateConsole(dt);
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
                    SetPhase(Phase.TestCard);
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
            Phase previous = _phase;
            _phase = phase;
            _phaseTime = 0f;

            switch (phase)
            {
                case Phase.TestCard:
                    _overlay.Backdrop.enabled = true;
                    _overlay.Card.gameObject.SetActive(true);
                    break;
                case Phase.Switch:
                    _overlay.Card.gameObject.SetActive(false);
                    _overlay.Screen.Begin();
                    _overlay.Screen.End();
                    FeedAudio.PlayBlip();
                    break;
                case Phase.Window:
                    // The drone is flying: the picture stays visible around the window.
                    Reveal = 1f;
                    break;
                case Phase.LinkUp:
                    LinkUpSpike = _mode == Mode.Quick ? 0f : 1f;
                    // Without an intro the picture fades in from black; otherwise only a finished console fades out.
                    _overlay.Backdrop.enabled = _mode == Mode.Minimal;
                    _overlay.Card.gameObject.SetActive(false);
                    if (previous != Phase.Console)
                    {
                        _overlay.Screen.Begin();
                        _overlay.Screen.End();
                    }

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

        private void UpdateTestCard()
        {
            float t = _phaseTime;

            // CRT power-on: a thin bright line grows sideways, then opens up vertically.
            float xScale = Mathf.Clamp01(t / 0.1f);
            float yScale = Mathf.Lerp(0.004f, 1f, EaseOut(Mathf.Clamp01((t - 0.1f) / 0.3f)));
            _overlay.Card.localScale = new Vector3(Mathf.Lerp(0.05f, 1f, xScale), yScale, 1f);

            float v = Mathf.Lerp(2.2f, 1f, Mathf.Clamp01(t / 0.45f));
            _overlay.CardImage.color = new Color(v, v, v, 1f);

            if (!_toneStarted && t >= 0.35f)
            {
                _toneStarted = true;
                FeedAudio.PlayTestTone();
            }

            bool touched = Throttle() > ThrottleTouched;
            _overlay.Screen.Begin();
            if (t > 0.4f)
            {
                if (t < CardDuration || touched)
                {
                    _overlay.Stamp("CH 04  SEARCHING", TerminalPalette.Text);
                }
                else
                {
                    bool bright = Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 1;
                    _overlay.Stamp("WAITING FOR THROTTLE INPUT", bright ? TerminalPalette.Bright : TerminalPalette.Text);
                }
            }

            _overlay.Screen.End();

            if (t >= CardDuration && touched)
            {
                SetPhase(Phase.Switch);
            }
        }

        private void UpdateSwitch()
        {
            if (_phaseTime >= SwitchDuration)
            {
                SetPhase(Phase.Console);
            }
        }

        private void UpdateConsole(float dt)
        {
            // Once started the console never stalls; more throttle only makes it faster.
            float speed = Mathf.Lerp(1f / ConsoleAtLowThrottle, 1f / ConsoleAtFullThrottle, Throttle());
            _progress += dt * BootScreen.Length * speed;

            DrawConsole();

            int done = BootScreen.StepsDone(_progress);
            if (done > _stepsDone)
            {
                _stepsDone = done;
                FeedAudio.PlayBlip();
            }

            if (_progress >= BootScreen.Length)
            {
                SetPhase(Phase.LinkUp);
            }
        }

        private void UpdateWindow()
        {
            _progress = _phaseTime * ReconnectWindow.Length / WindowDuration;

            _overlay.Screen.Alpha = 1f - Mathf.Clamp01((_phaseTime - (WindowDuration - 0.25f)) / 0.25f);
            _overlay.Screen.Begin();
            ReconnectWindow.Draw(_overlay.Screen, Data(), _progress);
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

            // The console dissolves into the picture behind a flash.
            _overlay.Backdrop.color = new Color(0f, 0f, 0f, 1f - t);
            _overlay.Screen.Alpha = 1f - t;
            _overlay.Flash.enabled = true;
            _overlay.Flash.color = new Color(0.8f, 1f, 0.8f, 0.3f * (1f - t));

            if (t >= 1f)
            {
                SetPhase(Phase.Live);
            }
        }

        private void DrawConsole()
        {
            _overlay.Screen.Begin();
            BootScreen.Draw(_overlay.Screen, Data(), _progress, Time.unscaledTime);
            _overlay.Screen.End();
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
                Operator = _operator,
                Fuel = _telemetry.FuelFraction,
                Throttle = Throttle(),
                Wind = _telemetry.WindSpeed < 0.5f ? "CALM" : Mathf.RoundToInt(_telemetry.WindSpeed) + " m/s FROM " + Mathf.RoundToInt(_telemetry.WindFrom).ToString("000"),
                HasRelay = _telemetry.HasBase,
                Relay = TextFormat.Truncate(TextFormat.Clean(_telemetry.BaseName).ToUpperInvariant(), 24),
                RelayDistance = _telemetry.HasBase ? UnitConverter.DistanceReading(_telemetry.BaseDistance) : "--",
                LineOfSight = _telemetry.HasLineOfSight,
                LocalTime = NetworkSceneSingleton<LevelInfo>.i != null
                    ? UnitConverter.TimeOfDay(NetworkSceneSingleton<LevelInfo>.i.timeOfDay, includeSeconds: true)
                    : "--:--:--",
                SkipKey = SkipKey.Label
            };

            if (KamikazeWarheadWeapon.TryGet(_aircraft, out KamikazeWarheadWeapon warhead) && !warhead.HasDetonated)
            {
                data.Warhead = warhead.Tier.YieldNumber + " " + warhead.Tier.YieldUnit;
                data.Armed = warhead.IsArmed;
            }

            return data;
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
                        return TextFormat.Truncate(TextFormat.Clean(name.Trim()).ToUpperInvariant(), 24);
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Operator feed: could not read player name: {ex.Message}");
            }

            return "OPERATOR-1";
        }

        private static float EaseOut(float t)
        {
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }
    }
}
