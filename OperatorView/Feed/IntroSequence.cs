using System;
using System.Collections.Generic;
using System.Text;
using HammerheadKamikaze.OperatorView.Telemetry;
using HammerheadKamikaze.OperatorView.Ui;
using NuclearOption.Networking;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// The connect sequence on <see cref="FeedOverlay"/>: CRT power-on, test card, channel switch, boot console with
    /// real data (operator name, airframe, fuel, relay base), then the link-up fade into the live feed.
    /// Variants: full (drone on the ground), quick (already flying, e.g. launched from a transport), restore (back
    /// from an external camera: no intro at all) and minimal (intro switched off: a short fade from black).
    /// </summary>
    internal sealed class IntroSequence
    {
        private enum Phase
        {
            TestCard,
            Switch,
            Console,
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

        private const float TestCardDuration = 1.3f;
        private const float SwitchDuration = 0.3f;
        private const float ConsoleHold = 0.4f;

        // Drones the player has already connected to this session (for IntroFirstConnectOnly).
        private static readonly HashSet<int> ConnectedAircraft = new HashSet<int>();

        private readonly FeedOverlay _overlay;
        private readonly Mode _mode;
        private readonly List<string> _lines;

        private Phase _phase;
        private float _phaseTime;
        private float _phaseNoise;
        private float _linkUpDuration;
        private bool _toneStarted;

        private int _lineIndex;
        private int _charIndex;
        private float _charBudget;
        private float _linePause;
        private float _consoleHoldTimer;
        private readonly StringBuilder _typed = new StringBuilder(512);

        public IntroSequence(FeedOverlay overlay, Aircraft aircraft, string unitLabel, FeedTelemetry telemetry)
        {
            _overlay = overlay;
            _mode = ChooseMode(aircraft);
            RememberConnection(aircraft);
            _lines = BuildConsoleLines(unitLabel, telemetry);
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
            get { return _phase >= Phase.LinkUp; }
        }

        public void Update(float dt)
        {
            if (_phase == Phase.Live)
            {
                return;
            }

            if (_phase <= Phase.Console && SkipRequested())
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
                case Phase.LinkUp:
                    UpdateLinkUp();
                    break;
            }

            if (_phase == Phase.Live)
            {
                return;
            }

            _overlay.AnimateNoise(dt);
            float noise = Mathf.Max(_phaseNoise, _phase == Phase.LinkUp ? LinkUpSpike * 0.5f + 0.02f : 0.02f);
            _overlay.Noise.color = new Color(1f, 1f, 1f, Mathf.Clamp01(noise));
        }

        // ------------------------------------------------------------------ phases

        private void Start()
        {
            Reveal = 0f;
            _overlay.Visible = true;
            _overlay.Intro.alpha = 0f;
            _overlay.Card.gameObject.SetActive(false);
            _overlay.Console.gameObject.SetActive(false);
            _overlay.Flash.gameObject.SetActive(false);
            _overlay.CenterText.gameObject.SetActive(false);

            switch (_mode)
            {
                case Mode.Full:
                    _overlay.Intro.alpha = 1f;
                    _overlay.IntroBackground.color = Color.black;
                    _overlay.Card.gameObject.SetActive(true);
                    SetPhase(Phase.TestCard);
                    FeedAudio.PlayPowerOn();
                    break;
                case Mode.Quick:
                    _overlay.Intro.alpha = 1f;
                    _overlay.IntroBackground.color = new Color(0f, 0.03f, 0f, 0.6f);
                    SetPhase(Phase.Console);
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
                case Phase.Switch:
                    _overlay.Card.gameObject.SetActive(false);
                    _phaseNoise = 0.9f;
                    FeedAudio.PlayCrackle();
                    break;
                case Phase.Console:
                    _phaseNoise = _mode == Mode.Full ? 0.08f : 0f;
                    _overlay.Console.gameObject.SetActive(true);
                    _consoleHoldTimer = 0f;
                    break;
                case Phase.LinkUp:
                    _linkUpDuration = _mode == Mode.Full ? 0.7f : 0.45f;
                    _phaseNoise = 0f;
                    LinkUpSpike = 1f;
                    _overlay.Flash.gameObject.SetActive(true);
                    _overlay.Flash.color = new Color(0.8f, 1f, 0.8f, 0.3f);
                    FeedAudio.PlayLinkUp();
                    break;
                case Phase.Live:
                    Reveal = 1f;
                    LinkUpSpike = 0f;
                    _overlay.Intro.alpha = 0f;
                    _overlay.Flash.gameObject.SetActive(false);
                    _overlay.Console.gameObject.SetActive(false);
                    _overlay.Card.gameObject.SetActive(false);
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
            float jitter = t > 0.5f ? 1f + (UnityEngine.Random.value - 0.5f) * 0.003f : 1f;
            _overlay.Card.localScale = new Vector3(Mathf.Lerp(0.05f, 1f, xScale) * jitter, yScale, 1f);

            float flicker = 0.92f + 0.08f * Mathf.PerlinNoise(Time.unscaledTime * 25f, 1f);
            float warmup = Mathf.Clamp01(t / 0.45f);
            float v = Mathf.Lerp(2.2f, 1f, warmup) * flicker;
            _overlay.CardImage.color = new Color(v, v, v, 1f);
            _phaseNoise = 0.1f;

            if (!_toneStarted && t >= 0.35f)
            {
                _toneStarted = true;
                FeedAudio.PlayTestTone();
            }

            if (t >= TestCardDuration)
            {
                SetPhase(Phase.Switch);
            }
        }

        private void UpdateSwitch()
        {
            _phaseNoise = Mathf.Lerp(0.9f, 0.5f, _phaseTime / SwitchDuration);
            if (_phaseTime >= SwitchDuration)
            {
                SetPhase(Phase.Console);
            }
        }

        private void UpdateConsole(float dt)
        {
            float charsPerSecond = _mode == Mode.Full ? 170f : 230f;

            if (_lineIndex < _lines.Count)
            {
                if (_linePause > 0f)
                {
                    _linePause -= dt;
                }
                else
                {
                    _charBudget += charsPerSecond * dt;
                    while (_charBudget >= 1f && _lineIndex < _lines.Count && _linePause <= 0f)
                    {
                        string line = _lines[_lineIndex];
                        if (_charIndex < line.Length)
                        {
                            _typed.Append(line[_charIndex]);
                            _charIndex++;
                            _charBudget -= 1f;
                        }

                        if (_charIndex >= line.Length)
                        {
                            _typed.Append('\n');
                            _lineIndex++;
                            _charIndex = 0;
                            _linePause = line.Length > 0 ? 0.07f : 0f;
                            if (line.Length > 0)
                            {
                                FeedAudio.PlayBlip();
                            }
                        }
                    }
                }
            }
            else
            {
                _consoleHoldTimer += dt;
                if (_consoleHoldTimer >= ConsoleHold)
                {
                    SetPhase(Phase.LinkUp);
                    return;
                }
            }

            bool cursor = Mathf.Repeat(Time.unscaledTime * 2.5f, 1f) < 0.5f;
            _overlay.Console.text = FeedStyle.Mono(_typed + (cursor ? "_" : " "));
        }

        private void UpdateLinkUp()
        {
            float t = Mathf.Clamp01(_phaseTime / _linkUpDuration);

            Reveal = t;
            LinkUpSpike = 1f - t;
            _overlay.Intro.alpha = 1f - t;
            _overlay.Flash.color = new Color(0.8f, 1f, 0.8f, 0.3f * (1f - t));

            if (t >= 1f)
            {
                SetPhase(Phase.Live);
            }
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

        private List<string> BuildConsoleLines(string unitLabel, FeedTelemetry telemetry)
        {
            string unit = unitLabel.ToUpperInvariant();
            string fuel = Mathf.RoundToInt(telemetry.FuelFraction * 100f) + "%";
            string relay = telemetry.HasBase
                ? TextFormat.Truncate(TextFormat.Clean(telemetry.BaseName).ToUpperInvariant(), 18) + " " + UnitConverter.DistanceReading(telemetry.BaseDistance)
                    + (telemetry.HasLineOfSight ? "  LOS CLEAR" : "  LOS BLOCKED")
                : "NO FRIENDLY BASE";
            string operatorName = ResolveOperatorName();

            switch (_mode)
            {
                case Mode.Full:
                    return new List<string>
                    {
                        "UAV OPERATOR TERMINAL // DATALINK 3.2",
                        "CARRIER 14.225 MHz   ENC AES-256",
                        string.Empty,
                        Row("OPERATOR", operatorName),
                        Row("AIRFRAME", unit),
                        Row("FUEL", fuel),
                        Row("RELAY", relay),
                        Row("KEY EXCHANGE", "OK"),
                        Row("VIDEO CARRIER", "LOCKED"),
                        string.Empty,
                        "LINK ESTABLISHED"
                    };
                case Mode.Quick:
                    return new List<string>
                    {
                        Row("OPERATOR", operatorName),
                        Row("AIRFRAME", unit),
                        Row("RELAY", relay),
                        "LINK ESTABLISHED"
                    };
                default:
                    return new List<string>();
            }
        }

        private static string Row(string label, string value)
        {
            return "> " + label.PadRight(14, '.') + " " + value;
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

        private static bool SkipRequested()
        {
            try
            {
                return ModConfig.IntroSkipKey.Value.IsDown();
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static float EaseOut(float t)
        {
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }
    }
}
