using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NuclearOption.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using HammerheadKamikaze.Audio;

namespace HammerheadKamikaze.Presentation
{
    /// <summary>
    /// "Operator video-link" overlay shown in first-person view of any drone
    /// (<see cref="Pilot.Category.Mechanical"/>).
    /// <list type="bullet">
    /// <item>Intro: CRT power-on, test card, channel switch, boot console with real data (operator name,
    /// airframe, fuel, relay base), then fade to the live feed. A shorter variant is used when the drone is
    /// already airborne, and a one-line "link restored" when returning from an external camera.</item>
    /// <item>Live: telemetry that the vanilla HUD does not show (<see cref="FeedTelemetry"/>) and picture
    /// interference driven by real events (<see cref="FeedInterference"/>).</item>
    /// <item>Drone destroyed: static and a "LINK TERMINATED" summary before the overlay disappears.</item>
    /// </list>
    /// Purely presentational and local to the player: nothing here is networked.
    /// Created each time <see cref="CameraCockpitState"/> is entered (see <c>Patches.DroneOperatorViewPatch</c>).
    /// </summary>
    // Runs its LateUpdate after the game's HUD scripts, so the vanilla instruments are hidden after they have refreshed themselves.
    [DefaultExecutionOrder(500)]
    internal sealed class DroneOperatorFeed : MonoBehaviour
    {
        private enum Phase
        {
            TestCard,
            Switch,
            Console,
            LinkUp,
            Live,
            Terminating
        }

        private enum IntroMode
        {
            Full,
            Quick,
            Restore,
            Minimal
        }

        private const float TestCardDuration = 1.3f;
        private const float SwitchDuration = 0.3f;
        private const float ConsoleHold = 0.4f;
        private const float TerminateDuration = 3f;
        private const float TextRefreshInterval = 0.2f;

        private static readonly HashSet<int> ConnectedAircraft = new HashSet<int>();
        private static DroneOperatorFeed _current;

        private Aircraft _aircraft;
        private FeedTelemetry _telemetry;
        private FeedInterference _interference;
        private IntroMode _mode;
        private string _unitLabel;
        private string _operatorName;

        private Phase _phase;
        private float _phaseTime;
        private float _phaseNoise;
        private float _linkUpDuration;
        private bool _toneStarted;
        private float _lastCrackleTime = -10f;
        private float _textTimer;
        private float _noiseTimer;
        private float _tearTimer;
        private float _rollPhase;

        // console typing
        private List<string> _lines;
        private int _lineIndex;
        private int _charIndex;
        private float _charBudget;
        private float _linePause;
        private float _consoleHoldTimer;
        private readonly StringBuilder _typed = new StringBuilder(512);

        // post-processing
        private Volume _volume;
        private FilmGrain _filmGrain;
        private Vignette _vignette;
        private ChromaticAberration _chromaticAberration;
        private LensDistortion _lensDistortion;
        private ColorAdjustments _colorAdjustments;

        // UI
        private CanvasGroup _introGroup;
        private Image _introBackground;
        private RectTransform _cardContainer;
        private RawImage _cardImage;
        private TextMeshProUGUI _cardOsd;
        private TextMeshProUGUI _consoleText;

        private CanvasGroup _feedGroup;
        private RawImage _noise;
        private RawImage _scanlines;
        private Image _rollBar;
        private Image[] _tearBars;
        private CanvasGroup _hudGroup;
        private Transform _hudRoot;
        private GameObject _panelObject;
        private DroneFlightHud _flightHud;
        private VanillaHud _vanillaHud;
        private TextMeshProUGUI _telemetryText;
        private TextMeshProUGUI _alertText;

        private Image _flash;
        private TextMeshProUGUI _centerText;

        // ------------------------------------------------------------------ lifecycle

        public static void Attach(CameraStateManager cam, Aircraft aircraft)
        {
            if (cam == null || aircraft == null)
            {
                return;
            }

            DestroyCurrent();

            GameObject root = new GameObject("HK_DroneOperatorFeed");
            _current = root.AddComponent<DroneOperatorFeed>();
            _current.Initialize(aircraft);
        }

        /// <summary>
        /// Called when the cockpit camera state is left. If the drone was destroyed the overlay stays for a
        /// "link terminated" sequence; otherwise (switch to an external camera) it disappears at once.
        /// </summary>
        public static void Detach(CameraStateManager cam)
        {
            if (_current == null)
            {
                return;
            }

            if (_current._phase == Phase.Terminating)
            {
                return;
            }

            if (_current.AircraftLost())
            {
                _current.BeginTerminate();
                return;
            }

            DestroyCurrent();
        }

        private static void DestroyCurrent()
        {
            if (_current != null)
            {
                Destroy(_current.gameObject);
            }

            _current = null;
        }

        private void Initialize(Aircraft aircraft)
        {
            _aircraft = aircraft;
            _unitLabel = !string.IsNullOrEmpty(aircraft.definition.unitName) ? aircraft.definition.unitName : aircraft.definition.jsonKey;
            _operatorName = ResolveOperatorName();

            _telemetry = new FeedTelemetry(aircraft);
            _telemetry.Update(0.001f);
            _interference = new FeedInterference(aircraft);

            BuildVolume();
            BuildCanvas();

            if (ModConfig.CustomFlightHud.Value)
            {
                // Our own flight HUD replaces the vanilla instruments for the whole time the operator view is up.
                _vanillaHud = new VanillaHud();
                _vanillaHud.Apply();
                _flightHud = new DroneFlightHud(_hudRoot, aircraft, _telemetry);

                // Its corner blocks carry the telemetry, so the old bottom strip is not needed.
                _panelObject.SetActive(false);
            }

            _mode = ChooseMode(aircraft);
            ConnectedAircraft.Add(aircraft.GetInstanceID());
            if (ConnectedAircraft.Count > 64)
            {
                ConnectedAircraft.Clear();
                ConnectedAircraft.Add(aircraft.GetInstanceID());
            }

            _lines = BuildConsoleLines();
            StartIntro();
        }

        private IntroMode ChooseMode(Aircraft aircraft)
        {
            if (!ModConfig.FeedIntro.Value)
            {
                return IntroMode.Minimal;
            }

            if (ModConfig.FeedIntroFirstConnectOnly.Value && ConnectedAircraft.Contains(aircraft.GetInstanceID()))
            {
                return IntroMode.Restore;
            }

            // Do not black out the screen while the drone is already flying (e.g. launched from a transport).
            bool onGround = aircraft.radarAlt < 5f && aircraft.speed < 15f;
            return onGround ? IntroMode.Full : IntroMode.Quick;
        }

        private void StartIntro()
        {
            _hudGroup.alpha = 0f;
            _volume.weight = 0f;
            _introGroup.alpha = 0f;
            _cardContainer.gameObject.SetActive(false);
            _consoleText.gameObject.SetActive(false);
            _flash.gameObject.SetActive(false);
            _centerText.gameObject.SetActive(false);

            switch (_mode)
            {
                case IntroMode.Full:
                    _introGroup.alpha = 1f;
                    _introBackground.color = Color.black;
                    _cardContainer.gameObject.SetActive(true);
                    SetPhase(Phase.TestCard);
                    FeedAudio.PlayPowerOn();
                    break;
                case IntroMode.Quick:
                    _introGroup.alpha = 1f;
                    _introBackground.color = new Color(0f, 0.03f, 0f, 0.6f);
                    SetPhase(Phase.Console);
                    break;
                case IntroMode.Restore:
                    // Returning from an external camera: no intro of any kind, straight to the live feed.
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
                    _cardContainer.gameObject.SetActive(false);
                    _phaseNoise = 0.9f;
                    FeedAudio.PlayCrackle();
                    break;
                case Phase.Console:
                    _phaseNoise = _mode == IntroMode.Full ? 0.08f : 0f;
                    _consoleText.gameObject.SetActive(true);
                    _consoleHoldTimer = 0f;
                    break;
                case Phase.LinkUp:
                    _linkUpDuration = _mode == IntroMode.Full ? 0.7f : 0.45f;
                    _phaseNoise = 0f;
                    _flash.gameObject.SetActive(true);
                    _flash.color = new Color(0.8f, 1f, 0.8f, 0.3f);
                    FeedAudio.PlayLinkUp();
                    break;
                case Phase.Live:
                    _introGroup.alpha = 0f;
                    _flash.gameObject.SetActive(false);
                    _consoleText.gameObject.SetActive(false);
                    _cardContainer.gameObject.SetActive(false);
                    _hudGroup.alpha = 1f;
                    _volume.weight = 1f;
                    RefreshTelemetryText();
                    break;
            }
        }

        private bool AircraftLost()
        {
            if (_aircraft == null)
            {
                return true;
            }

            if (_aircraft.disabled)
            {
                return true;
            }

            Pilot[] pilots = _aircraft.pilots;
            return pilots != null && pilots.Length > 0 && pilots[0] != null && pilots[0].dead;
        }

        private void OnDestroy()
        {
            _vanillaHud?.Restore();
            _interference?.Dispose();

            if (_volume != null && _volume.sharedProfile != null)
            {
                Destroy(_volume.sharedProfile);
            }

            if (_current == this)
            {
                _current = null;
            }
        }

        // ------------------------------------------------------------------ update

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_phase != Phase.Terminating)
            {
                if (_aircraft == null)
                {
                    BeginTerminate();
                }
                else
                {
                    _telemetry.Update(Time.deltaTime);
                    _interference.Update(_telemetry, Time.deltaTime);
                    UpdateFlightHud();

                    if (_phase <= Phase.Console && SkipRequested())
                    {
                        SetPhase(Phase.LinkUp);
                    }
                }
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
                case Phase.Live:
                    UpdateLive(dt);
                    break;
                case Phase.Terminating:
                    UpdateTerminating();
                    break;
            }

            if (_phase != Phase.Terminating)
            {
                RenderInterference(dt);
            }
        }

        /// <summary>
        /// Runs the replacement flight HUD. If it ever throws, it is switched off and the vanilla HUD comes back,
        /// so a bug here can never leave the pilot without instruments.
        /// </summary>
        private void UpdateFlightHud()
        {
            if (_flightHud == null)
            {
                return;
            }

            try
            {
                _flightHud.Update(Time.unscaledDeltaTime);
            }
            catch (Exception ex)
            {
                DisableCustomHud(ex);
            }
        }

        private void LateUpdate()
        {
            if (_vanillaHud == null)
            {
                return;
            }

            try
            {
                _vanillaHud.Maintain(Time.unscaledDeltaTime);
            }
            catch (Exception ex)
            {
                DisableCustomHud(ex);
            }
        }

        private void DisableCustomHud(Exception ex)
        {
            Plugin.Log.LogError($"Drone flight HUD failed and was switched off, the vanilla HUD is restored: {ex}");
            _vanillaHud?.Restore();
            _vanillaHud = null;
            _flightHud?.Destroy();
            _flightHud = null;
            if (_panelObject != null)
            {
                _panelObject.SetActive(true);
            }
        }

        private static bool SkipRequested()
        {
            try
            {
                return ModConfig.FeedIntroSkipKey.Value.IsDown();
            }
            catch (Exception)
            {
                return false;
            }
        }

        // ---- intro phases

        private void UpdateTestCard()
        {
            float t = _phaseTime;

            // CRT power-on: a thin bright line grows sideways, then opens up vertically.
            float xScale = Mathf.Clamp01(t / 0.1f);
            float yScale = Mathf.Lerp(0.004f, 1f, EaseOut(Mathf.Clamp01((t - 0.1f) / 0.3f)));
            float jitter = t > 0.5f ? 1f + (UnityEngine.Random.value - 0.5f) * 0.003f : 1f;
            _cardContainer.localScale = new Vector3(Mathf.Lerp(0.05f, 1f, xScale) * jitter, yScale, 1f);

            float flicker = 0.92f + 0.08f * Mathf.PerlinNoise(Time.unscaledTime * 25f, 1f);
            float warmup = Mathf.Clamp01(t / 0.45f);
            float v = Mathf.Lerp(2.2f, 1f, warmup) * flicker;
            _cardImage.color = new Color(v, v, v, 1f);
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
            float charsPerSecond = _mode == IntroMode.Full ? 170f : 230f;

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
            _consoleText.text = FeedStyle.Mono(_typed + (cursor ? "_" : " "));
        }

        private void UpdateLinkUp()
        {
            float t = Mathf.Clamp01(_phaseTime / _linkUpDuration);

            _introGroup.alpha = 1f - t;
            _hudGroup.alpha = t;
            _volume.weight = t;
            _flash.color = new Color(0.8f, 1f, 0.8f, 0.3f * (1f - t));

            if (t >= 1f)
            {
                SetPhase(Phase.Live);
            }
        }

        // ---- live

        private void UpdateLive(float dt)
        {
            _textTimer += dt;
            if (_textTimer >= TextRefreshInterval)
            {
                _textTimer = 0f;
                RefreshTelemetryText();
            }

            float shimmer = 0.75f + 0.25f * Mathf.PerlinNoise(Time.unscaledTime * 6f, 3f);
            Color c = _scanlines.color;
            c.a = shimmer;
            _scanlines.color = c;
        }

        private void RefreshTelemetryText()
        {
            _telemetryText.text = BuildPanelText();

            // Alerts above the panel: interference cause, missile warning, time to ground, bingo fuel.
            StringBuilder alert = new StringBuilder(128);
            FeedTelemetry t = _telemetry;
            if (_interference.IsStrong)
            {
                alert.Append("<color=#ff4040>SIGNAL INTERFERENCE: ").Append(FeedInterference.Label(_interference.Dominant)).Append("</color>\n");
            }

            if (t.IncomingMissile)
            {
                alert.Append("<color=#ff4040>THREAT MSL WARNING</color>\n");
            }

            if (t.TimeToGround > 0f && t.TimeToGround < 15f)
            {
                string color = t.TimeToGround < 5f ? "#ff4040" : "#ffb030";
                alert.Append("<color=").Append(color).Append(">TTG ").Append(t.TimeToGround.ToString("0.0")).Append(" s</color>\n");
            }

            if (t.Bingo && Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f)
            {
                alert.Append("<color=#ffb030>BINGO FUEL - RETURN TO RELAY</color>\n");
            }

            _alertText.text = alert.ToString().TrimEnd('\n');
        }

        /// <summary>Two compact lines for the docked panel: REC / link / distance / endurance, then relay / structure / wind.</summary>
        private string BuildPanelText()
        {
            FeedTelemetry t = _telemetry;
            const string sep = "  |  ";

            bool blink = Mathf.Repeat(Time.unscaledTime, 1.2f) < 0.7f;
            StringBuilder line1 = new StringBuilder(128);
            line1.Append(blink ? "<color=#ff3030>REC</color>" : "<color=#ff303040>REC</color>")
                 .Append(' ').Append(FormatTime(t.FlightTime));

            if (!ModConfig.FeedTelemetry.Value)
            {
                return FeedStyle.Mono(line1.ToString());
            }

            line1.Append(sep).Append(Truncate(_unitLabel.ToUpperInvariant(), 20));
            line1.Append(sep).Append("DIST ").Append(UnitConverter.DistanceReading(t.DistanceFlown));

            string endurance = t.EnduranceSeconds >= 0f ? FormatTime(t.EnduranceSeconds) : "--:--";
            string range = t.RangeMeters >= 0f ? UnitConverter.DistanceReading(t.RangeMeters) : "---";
            line1.Append(sep).Append("ENDR ").Append(endurance).Append("  RNG ").Append(range);

            StringBuilder line2 = new StringBuilder(128);
            if (t.HasBase)
            {
                string los = t.HasLineOfSight ? "LOS" : "<color=#ffb030>OBSTR</color>";
                line2.Append("RELAY ").Append(Truncate(Clean(t.BaseName).ToUpperInvariant(), 16)).Append(' ')
                     .Append(UnitConverter.DistanceReading(t.BaseDistance)).Append(' ').Append(los);
            }
            else
            {
                line2.Append("RELAY NONE");
            }

            line2.Append(sep).Append("STRUC ").Append(Mathf.RoundToInt(t.Structure * 100f)).Append('%');
            if (t.WindSpeed > 0.5f)
            {
                line2.Append(sep).Append("WIND ").Append(Mathf.RoundToInt(t.WindFrom).ToString("000")).Append("°/").Append(UnitConverter.SpeedReading(t.WindSpeed));
            }

            return FeedStyle.Mono(line1 + "\n" + line2);
        }

        // ---- interference rendering

        private void RenderInterference(float dt)
        {
            float level = _phase >= Phase.LinkUp ? _interference.Level : 0f;
            if (_phase == Phase.LinkUp)
            {
                // Link-up spike that settles as the picture locks.
                level = Mathf.Max(level, 1f - Mathf.Clamp01(_phaseTime / _linkUpDuration));
            }

            float time = Time.unscaledTime;
            float noiseAlpha = Mathf.Max(_phaseNoise, level * 0.5f + 0.02f);
            _noise.color = new Color(1f, 1f, 1f, Mathf.Clamp01(noiseAlpha));

            _noiseTimer += dt;
            if (_noiseTimer > 0.033f)
            {
                _noiseTimer = 0f;
                float w = Mathf.Max(1f, Screen.width / 384f);
                float h = Mathf.Max(1f, Screen.height / 384f);
                _noise.uvRect = new Rect(UnityEngine.Random.value, UnityEngine.Random.value, w, h);
            }

            // Rolling bar and tearing bars grow with interference.
            _rollPhase = Mathf.Repeat(_rollPhase + dt * (0.12f + level * 1.2f), 1.3f);
            SetBar(_rollBar, _rollPhase - 0.15f, 0.13f, new Color(1f, 1f, 1f, level * 0.22f));

            _tearTimer += dt;
            if (_tearTimer > 0.06f)
            {
                _tearTimer = 0f;
                for (int i = 0; i < _tearBars.Length; i++)
                {
                    bool show = level > 0.12f && UnityEngine.Random.value < level * 1.2f;
                    if (!show)
                    {
                        _tearBars[i].color = Color.clear;
                        continue;
                    }

                    float y = UnityEngine.Random.value;
                    float height = Mathf.Lerp(0.004f, 0.035f, UnityEngine.Random.value) * (0.5f + level);
                    Color tint = (i % 3) == 0 ? new Color(1f, 1f, 1f, 0.5f)
                        : (i % 3) == 1 ? new Color(0.2f, 1f, 1f, 0.45f)
                        : new Color(1f, 0.2f, 0.9f, 0.45f);
                    tint.a *= level;
                    SetBar(_tearBars[i], y, height, tint);
                }
            }

            // Post-processing.
            _chromaticAberration.intensity.value = Mathf.Clamp01(0.25f + 0.75f * level);
            float wobble = (Mathf.PerlinNoise(time * 18f, 9f) - 0.5f) * 2f;
            _lensDistortion.intensity.value = 0.15f + wobble * 0.45f * level;
            _lensDistortion.center.value = new Vector2(0.5f + wobble * 0.04f * level, 0.5f);
            _filmGrain.intensity.value = Mathf.Clamp01(0.35f + 0.55f * level);
            _colorAdjustments.saturation.value = -40f - 35f * level;

            // Brief dark drop-outs only at strong interference.
            if (_phase == Phase.Live)
            {
                bool dropout = level > 0.55f && Mathf.PerlinNoise(time * 30f, 7f) > 0.68f;
                _flash.gameObject.SetActive(dropout);
                if (dropout)
                {
                    _flash.color = new Color(0f, 0f, 0f, Mathf.Lerp(0.15f, 0.6f, level));
                }

                if (_interference.ConsumeImpulse() && Time.unscaledTime - _lastCrackleTime > 0.7f)
                {
                    _lastCrackleTime = Time.unscaledTime;
                    FeedAudio.PlayCrackle();
                }
            }
        }

        private static void SetBar(Image bar, float y, float height, Color color)
        {
            RectTransform rt = bar.rectTransform;
            rt.anchorMin = new Vector2(0f, y);
            rt.anchorMax = new Vector2(1f, y + height);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            bar.color = color;
        }

        // ---- termination

        private void BeginTerminate()
        {
            if (_phase == Phase.Terminating)
            {
                return;
            }

            _phase = Phase.Terminating;
            _phaseTime = 0f;

            _introGroup.alpha = 0f;
            _hudGroup.alpha = 0f;
            _phaseNoise = 1f;
            _noise.color = Color.white;
            _volume.weight = 1f;
            _chromaticAberration.intensity.value = 1f;
            _lensDistortion.intensity.value = -0.4f;
            _filmGrain.intensity.value = 1f;

            _flash.gameObject.SetActive(true);
            _flash.color = new Color(0f, 0f, 0f, 0.82f);

            string summary = _telemetry != null
                ? $"T+ {FormatTime(_telemetry.FlightTime)}   DIST {UnitConverter.DistanceReading(_telemetry.DistanceFlown)}"
                : string.Empty;
            _centerText.text = "<color=#ff4040>LINK TERMINATED</color>\n<size=45%><color=#9fffa8>" + summary + "</color></size>";
            _centerText.gameObject.SetActive(true);

            FeedAudio.PlayCrackle();
        }

        private void UpdateTerminating()
        {
            float t = _phaseTime;

            if (_interference != null)
            {
                _interference.Dispose();
            }

            _noiseTimer += Time.unscaledDeltaTime;
            if (_noiseTimer > 0.033f)
            {
                _noiseTimer = 0f;
                float w = Mathf.Max(1f, Screen.width / 384f);
                float h = Mathf.Max(1f, Screen.height / 384f);
                _noise.uvRect = new Rect(UnityEngine.Random.value, UnityEngine.Random.value, w, h);
            }

            _rollPhase = Mathf.Repeat(_rollPhase + Time.unscaledDeltaTime * 1.3f, 1.3f);
            SetBar(_rollBar, _rollPhase - 0.15f, 0.15f, new Color(1f, 1f, 1f, 0.25f));

            float fade = 1f - Mathf.Clamp01((t - (TerminateDuration - 0.8f)) / 0.8f);
            _feedGroup.alpha = fade;
            _flash.color = new Color(0f, 0f, 0f, 0.82f * fade);
            _centerText.alpha = fade;
            _volume.weight = fade;

            if (t >= TerminateDuration)
            {
                Destroy(gameObject);
            }
        }

        // ------------------------------------------------------------------ console text

        private List<string> BuildConsoleLines()
        {
            string unit = _unitLabel.ToUpperInvariant();
            string fuel = Mathf.RoundToInt(_telemetry.FuelFraction * 100f) + "%";
            string relay = _telemetry.HasBase
                ? Truncate(Clean(_telemetry.BaseName).ToUpperInvariant(), 18) + " " + UnitConverter.DistanceReading(_telemetry.BaseDistance)
                    + (_telemetry.HasLineOfSight ? "  LOS CLEAR" : "  LOS BLOCKED")
                : "NO FRIENDLY BASE";

            switch (_mode)
            {
                case IntroMode.Full:
                    return new List<string>
                    {
                        "UAV OPERATOR TERMINAL // DATALINK 3.2",
                        "CARRIER 14.225 MHz   ENC AES-256",
                        string.Empty,
                        Row("OPERATOR", _operatorName),
                        Row("AIRFRAME", unit),
                        Row("FUEL", fuel),
                        Row("RELAY", relay),
                        Row("KEY EXCHANGE", "OK"),
                        Row("VIDEO CARRIER", "LOCKED"),
                        string.Empty,
                        "LINK ESTABLISHED"
                    };
                case IntroMode.Quick:
                    return new List<string>
                    {
                        Row("OPERATOR", _operatorName),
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
                        return Truncate(Clean(name.Trim()).ToUpperInvariant(), 24);
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Operator feed: could not read player name: {ex.Message}");
            }

            return "OPERATOR-1";
        }

        // Player and base names are user-controlled; keep them from being parsed as TMP rich-text tags.
        private static string Clean(string text)
        {
            return string.IsNullOrEmpty(text) ? string.Empty : text.Replace('<', '(').Replace('>', ')');
        }

        private static string Truncate(string text, int max)
        {
            return text.Length <= max ? text : text.Substring(0, max);
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        private static float EaseOut(float t)
        {
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        // ------------------------------------------------------------------ building blocks

        private void BuildVolume()
        {
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.hideFlags = HideFlags.HideAndDontSave;

            _filmGrain = profile.Add<FilmGrain>(true);
            _filmGrain.intensity.value = 0.35f;
            _filmGrain.response.value = 0.8f;

            _vignette = profile.Add<Vignette>(true);
            _vignette.color.value = new Color(0.02f, 0.05f, 0.02f);
            _vignette.intensity.value = 0.35f;
            _vignette.smoothness.value = 0.6f;
            _vignette.rounded.value = false;

            _chromaticAberration = profile.Add<ChromaticAberration>(true);
            _chromaticAberration.intensity.value = 0.25f;

            _lensDistortion = profile.Add<LensDistortion>(true);
            _lensDistortion.intensity.value = 0.15f;

            _colorAdjustments = profile.Add<ColorAdjustments>(true);
            _colorAdjustments.postExposure.value = -0.2f;
            _colorAdjustments.saturation.value = -40f;
            _colorAdjustments.contrast.value = 15f;
            _colorAdjustments.colorFilter.value = new Color(0.85f, 1f, 0.85f);

            GameObject volumeObject = new GameObject("HK_DroneFeedVolume");
            volumeObject.transform.SetParent(transform, false);
            _volume = volumeObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 100f;
            _volume.weight = 0f;
            _volume.sharedProfile = profile;
        }

        private void BuildCanvas()
        {
            GameObject canvasObject = new GameObject("HK_DroneFeedCanvas");
            canvasObject.transform.SetParent(transform, false);

            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            BuildIntroLayer(canvasObject.transform);
            BuildFeedLayer(canvasObject.transform);

            _flash = CreateFullscreenImage<Image>("Flash", canvasObject.transform);
            _flash.color = new Color(0f, 0f, 0f, 0f);
            _flash.gameObject.SetActive(false);

            _centerText = CreateText(canvasObject.transform, TextAlignmentOptions.Center, 64f, Color.white);
            StretchToParent(_centerText.rectTransform);
            _centerText.gameObject.SetActive(false);
        }

        private void BuildIntroLayer(Transform parent)
        {
            GameObject introObject = new GameObject("Intro");
            introObject.transform.SetParent(parent, false);
            StretchToParent(introObject.AddComponent<RectTransform>());
            _introGroup = introObject.AddComponent<CanvasGroup>();
            _introGroup.interactable = false;
            _introGroup.blocksRaycasts = false;

            _introBackground = CreateFullscreenImage<Image>("Background", introObject.transform);
            _introBackground.color = Color.black;

            // Test card container keeps the card's aspect ratio (letterboxed like an old 4:3 set).
            GameObject cardObject = new GameObject("TestCard");
            cardObject.transform.SetParent(introObject.transform, false);
            _cardContainer = cardObject.AddComponent<RectTransform>();
            _cardContainer.anchorMin = new Vector2(0.5f, 0.5f);
            _cardContainer.anchorMax = new Vector2(0.5f, 0.5f);

            Texture2D cardTexture = FeedTextures.GetTestCard();
            AspectRatioFitter fitter = cardObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = cardTexture != null && cardTexture.height > 0
                ? (float)cardTexture.width / cardTexture.height
                : FeedTextures.TestCardAspect;

            _cardImage = CreateFullscreenImage<RawImage>("Card", cardObject.transform);
            _cardImage.texture = cardTexture;

            _cardOsd = CreateText(cardObject.transform, TextAlignmentOptions.TopRight, 64f, new Color(0.35f, 1f, 0.45f));
            RectTransform osdRect = _cardOsd.rectTransform;
            osdRect.anchorMin = new Vector2(1f, 1f);
            osdRect.anchorMax = new Vector2(1f, 1f);
            osdRect.pivot = new Vector2(1f, 1f);
            osdRect.anchoredPosition = new Vector2(-30f, -20f);
            osdRect.sizeDelta = new Vector2(300f, 90f);
            _cardOsd.text = FeedStyle.Mono("CH 04");

            _consoleText = CreateText(introObject.transform, TextAlignmentOptions.TopLeft, 26f, new Color(0.55f, 1f, 0.62f));
            RectTransform consoleRect = _consoleText.rectTransform;
            consoleRect.anchorMin = new Vector2(0f, 1f);
            consoleRect.anchorMax = new Vector2(0f, 1f);
            consoleRect.pivot = new Vector2(0f, 1f);
            consoleRect.anchoredPosition = new Vector2(120f, -140f);
            consoleRect.sizeDelta = new Vector2(1500f, 800f);
        }

        private void BuildFeedLayer(Transform parent)
        {
            GameObject feedObject = new GameObject("FeedGroup");
            feedObject.transform.SetParent(parent, false);
            StretchToParent(feedObject.AddComponent<RectTransform>());
            _feedGroup = feedObject.AddComponent<CanvasGroup>();
            _feedGroup.interactable = false;
            _feedGroup.blocksRaycasts = false;

            _noise = CreateFullscreenImage<RawImage>("Noise", feedObject.transform);
            _noise.texture = FeedTextures.GetNoise();
            _noise.color = new Color(1f, 1f, 1f, 0f);

            _rollBar = CreateFullscreenImage<Image>("RollBar", feedObject.transform);
            _rollBar.color = Color.clear;

            _tearBars = new Image[6];
            for (int i = 0; i < _tearBars.Length; i++)
            {
                _tearBars[i] = CreateFullscreenImage<Image>("Tear" + i, feedObject.transform);
                _tearBars[i].color = Color.clear;
            }

            _scanlines = CreateFullscreenImage<RawImage>("Scanlines", feedObject.transform);
            _scanlines.texture = FeedTextures.GetScanlines();
            _scanlines.uvRect = new Rect(0f, 0f, 1f, Mathf.Max(1f, Screen.height / 3f));
            _scanlines.color = Color.white;

            GameObject hudObject = new GameObject("Hud");
            hudObject.transform.SetParent(feedObject.transform, false);
            StretchToParent(hudObject.AddComponent<RectTransform>());
            _hudGroup = hudObject.AddComponent<CanvasGroup>();
            _hudGroup.interactable = false;
            _hudGroup.blocksRaycasts = false;

            _hudRoot = hudObject.transform;
            BuildBrackets(hudObject.transform);

            // Own docked panel instead of loose text over the vanilla HUD: a compact backed strip on one screen edge.
            bool top = ModConfig.FeedHudPlacement.Value == FeedHudPosition.Top;
            float edgeY = top ? 1f : 0f;
            float sign = top ? -1f : 1f;

            GameObject panelObject = new GameObject("Panel");
            panelObject.transform.SetParent(hudObject.transform, false);
            _panelObject = panelObject;
            RectTransform panelRect = panelObject.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, edgeY);
            panelRect.anchorMax = new Vector2(0.5f, edgeY);
            panelRect.pivot = new Vector2(0.5f, edgeY);
            panelRect.anchoredPosition = new Vector2(0f, sign * 10f);
            panelRect.sizeDelta = new Vector2(900f, 62f);

            Image panelBackground = panelObject.AddComponent<Image>();
            panelBackground.color = new Color(0.01f, 0.06f, 0.02f, 0.55f);
            panelBackground.raycastTarget = false;

            // Accent line on the panel edge that faces the screen centre.
            Image accent = CreateFullscreenImage<Image>("Accent", panelObject.transform);
            accent.color = new Color(0.45f, 1f, 0.55f, 0.7f);
            RectTransform accentRect = accent.rectTransform;
            accentRect.anchorMin = new Vector2(0f, top ? 0f : 1f);
            accentRect.anchorMax = new Vector2(1f, top ? 0f : 1f);
            accentRect.pivot = new Vector2(0.5f, top ? 0f : 1f);
            accentRect.sizeDelta = new Vector2(0f, 2f);
            accentRect.anchoredPosition = Vector2.zero;

            _telemetryText = CreateText(panelObject.transform, TextAlignmentOptions.Center, 20f, new Color(0.6f, 1f, 0.65f, 0.92f));
            StretchToParent(_telemetryText.rectTransform);
            _telemetryText.rectTransform.offsetMin = new Vector2(10f, 4f);
            _telemetryText.rectTransform.offsetMax = new Vector2(-10f, -6f);
            _telemetryText.textWrappingMode = TextWrappingModes.NoWrap;
            _telemetryText.overflowMode = TextOverflowModes.Overflow;

            _alertText = CreateText(hudObject.transform, TextAlignmentOptions.Bottom, 30f, Color.white);
            RectTransform alertRect = _alertText.rectTransform;
            alertRect.anchorMin = new Vector2(0.5f, 0f);
            alertRect.anchorMax = new Vector2(0.5f, 0f);
            alertRect.pivot = new Vector2(0.5f, 0f);
            alertRect.anchoredPosition = new Vector2(0f, 215f);
            alertRect.sizeDelta = new Vector2(1200f, 120f);
        }

        /// <summary>Viewfinder corner brackets at the screen margin; thin, so they stay clear of the vanilla HUD.</summary>
        private static void BuildBrackets(Transform parent)
        {
            Color color = new Color(0.55f, 1f, 0.6f, 0.5f);
            const float margin = 14f;
            const float length = 40f;
            const float thickness = 2f;

            for (int corner = 0; corner < 4; corner++)
            {
                float ax = (corner & 1) == 0 ? 0f : 1f;
                float ay = (corner & 2) == 0 ? 0f : 1f;
                float dx = ax == 0f ? 1f : -1f;
                float dy = ay == 0f ? 1f : -1f;

                for (int arm = 0; arm < 2; arm++)
                {
                    Image bar = CreateFullscreenImage<Image>("Bracket" + corner + "_" + arm, parent);
                    bar.color = color;
                    RectTransform rt = bar.rectTransform;
                    rt.anchorMin = new Vector2(ax, ay);
                    rt.anchorMax = new Vector2(ax, ay);
                    rt.pivot = new Vector2(ax, ay);
                    rt.anchoredPosition = new Vector2(dx * margin, dy * margin);
                    rt.sizeDelta = arm == 0 ? new Vector2(length, thickness) : new Vector2(thickness, length);
                }
            }
        }

        private static T CreateFullscreenImage<T>(string name, Transform parent) where T : Graphic
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            T graphic = obj.AddComponent<T>();
            graphic.raycastTarget = false;
            StretchToParent(graphic.rectTransform);
            return graphic;
        }

        private static TextMeshProUGUI CreateText(Transform parent, TextAlignmentOptions alignment, float size, Color color)
        {
            GameObject obj = new GameObject("Text");
            obj.transform.SetParent(parent, false);
            TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = FeedStyle.Font;
            if (font != null)
            {
                text.font = font;
            }

            text.alignment = alignment;
            text.fontSize = size;
            text.color = color;
            text.raycastTarget = false;
            text.text = string.Empty;
            return text;
        }

        private static void StretchToParent(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
