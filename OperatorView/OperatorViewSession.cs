using System;
using System.Collections;
using HammerheadKamikaze.OperatorView.Feed;
using HammerheadKamikaze.OperatorView.Feed.Model;
using HammerheadKamikaze.OperatorView.Hud;
using HammerheadKamikaze.OperatorView.Sortie;
using HammerheadKamikaze.OperatorView.Telemetry;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView
{
    /// <summary>
    /// One stay of the local player in the first-person view of a drone (any <see cref="Pilot.Category.Mechanical"/>
    /// aircraft), from entering the cockpit camera to leaving it (see <c>Patches.CockpitViewPatch</c>).
    /// Owns and wires the parts, each of which knows nothing about the others:
    /// <list type="bullet">
    /// <item><see cref="FeedTelemetry"/> and <see cref="FeedInterference"/>: data from the drone;</item>
    /// <item><see cref="PictureEffects"/>: the look of the video feed, under the game's UI;</item>
    /// <item><see cref="OperatorHud"/>: the operator HUD in place of the vanilla one (absent with <see cref="ModConfig.CustomFlightHud"/> off);</item>
    /// <item><see cref="FeedOverlay"/> with <see cref="IntroSequence"/> and <see cref="LinkLostSequence"/>: the
    /// connect intro, and the lost link with its sortie report, over everything;</item>
    /// <item><see cref="FrameRecorder"/> and <see cref="SortieTracker"/>: what the report screens need from the flight.</item>
    /// </list>
    /// Purely presentational and local to the player: nothing here is networked.
    /// </summary>
    // Runs its LateUpdate after the game's HUD scripts, so the vanilla instruments are hidden after they have refreshed themselves.
    [DefaultExecutionOrder(500)]
    internal sealed class OperatorViewSession : MonoBehaviour
    {
        private const float CrackleCooldown = 0.7f;

        private static OperatorViewSession _current;
        // The drone whose view failed: it is flown with the vanilla view from then on.
        private static Aircraft _failed;

        private Aircraft _aircraft;
        private FeedTelemetry _telemetry;
        private FeedInterference _interference;
        private PictureEffects _picture;
        private OperatorHud _hud;
        private FeedOverlay _overlay;
        private string _unitLabel;
        private DroneDrawing _drawing;
        private IntroSequence _intro;
        private LinkLostSequence _linkLost;
        private FrameRecorder _recorder;
        private SortieTracker _sortie;
        private float _lastCrackleTime = -10f;

        /// <summary>The cockpit view of a drone was entered.</summary>
        public static void Begin(Aircraft aircraft)
        {
            if (aircraft == null || aircraft == _failed)
            {
                return;
            }

            // The report of the lost drone stays until the player closes it.
            if (_current != null && _current._linkLost != null && aircraft.disabled)
            {
                return;
            }

            End();
            _current = new GameObject("HK_OperatorView").AddComponent<OperatorViewSession>();
            try
            {
                _current.Initialize(aircraft);
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        /// <summary>
        /// Something in the operator view threw. The view ends, the vanilla HUD comes back and this drone is flown without
        /// the view from now on, so neither the game nor its log suffers from an error repeating every frame.
        /// </summary>
        public static void Fail(Exception ex)
        {
            Aircraft drone = _current != null ? _current._aircraft : SortieTracker.Current != null ? SortieTracker.Current.Drone : null;
            Plugin.Log.LogError($"Operator view failed and is switched off for this drone: {ex}");
            _failed = drone;
            SortieTracker.Discard();
            End();
        }

        /// <summary>
        /// The cockpit view was left. If the drone was destroyed, the lost link and the sortie report play out;
        /// otherwise (switch to an external camera) the view ends at once.
        /// </summary>
        public static void CockpitLeft()
        {
            if (_current == null || _current._linkLost != null)
            {
                return;
            }

            if (_current.AircraftLost())
            {
                _current.BeginLinkLost();
                return;
            }

            End();
        }

        private static void End()
        {
            OperatorViewSession session = _current;
            _current = null;
            if (session != null)
            {
                // Destroyed at the end of the frame, until then it must do nothing.
                session.enabled = false;
                session._telemetry?.Dispose();
                Destroy(session.gameObject);
            }
        }

        private void Initialize(Aircraft aircraft)
        {
            _aircraft = aircraft;
            _unitLabel = !string.IsNullOrEmpty(aircraft.definition.unitName) ? aircraft.definition.unitName : aircraft.definition.jsonKey;

            _telemetry = new FeedTelemetry(aircraft);
            _telemetry.Update(0.001f);
            _interference = new FeedInterference(aircraft);
            _sortie = SortieTracker.For(aircraft);
            _recorder = new FrameRecorder();

            _picture = new PictureEffects(transform);
            _hud = ModConfig.CustomFlightHud.Value ? new OperatorHud(aircraft, _telemetry, _interference) : null;
            _overlay = new FeedOverlay(transform);
            DroneModel model = DroneModelReader.For(aircraft.definition);
            _drawing = model != null ? new DroneDrawing(model) : null;
            _intro = new IntroSequence(_overlay, aircraft, _unitLabel, _telemetry, _drawing);
            StartCoroutine(RecordFrames());
        }

        // Keeps the last live frame before the drone is hit: the lost-link screen freezes on it.
        private IEnumerator RecordFrames()
        {
            var endOfFrame = new WaitForEndOfFrame();
            while (_linkLost == null)
            {
                yield return endOfFrame;
                try
                {
                    if (_linkLost == null && _intro.IsLive && !GameplayUI.GameIsPaused && !AircraftLost() && !_sortie.Detonated)
                    {
                        _recorder.Capture();
                    }
                }
                catch (Exception ex)
                {
                    Fail(ex);
                    yield break;
                }
            }
        }

        private void Update()
        {
            try
            {
                UpdateView();
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        private void UpdateView()
        {
            float dt = Time.unscaledDeltaTime;

            if (_linkLost != null)
            {
                _linkLost.Update(dt);
                if (_linkLost.Finished)
                {
                    Destroy(gameObject);
                }

                return;
            }

            if (_aircraft == null)
            {
                BeginLinkLost();
                return;
            }

            _telemetry.Update(Time.deltaTime);
            _interference.Update(_telemetry, Time.deltaTime);
            _intro.Update(dt);

            float level = _intro.PictureVisible ? Mathf.Max(_interference.Level, _intro.LinkUpSpike) : 0f;
            _picture.Update(dt, level, _intro.Reveal, _intro.IsLive);
            _hud?.Update(dt, _intro.Reveal);

            if (_intro.IsLive && _interference.ConsumeImpulse() && Time.unscaledTime - _lastCrackleTime > CrackleCooldown)
            {
                _lastCrackleTime = Time.unscaledTime;
                FeedAudio.PlayCrackle();
            }
        }

        private void LateUpdate()
        {
            try
            {
                _hud?.LateUpdate(Time.unscaledDeltaTime);
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        private void BeginLinkLost()
        {
            if (_linkLost != null)
            {
                return;
            }

            _interference.Dispose();
            _telemetry.Dispose();
            // The report may stay up for long: give the game its HUD and picture back now.
            _hud?.Destroy();
            _hud = null;
            _picture.Destroy();
            _picture = null;
            _linkLost = new LinkLostSequence(_overlay, _recorder, _sortie, _unitLabel);
        }

        private bool AircraftLost()
        {
            if (_aircraft == null || _aircraft.disabled)
            {
                return true;
            }

            Pilot[] pilots = _aircraft.pilots;
            return pilots != null && pilots.Length > 0 && pilots[0] != null && pilots[0].dead;
        }

        private void OnDestroy()
        {
            // One by one: whatever fails, the rest must still be put back.
            Release(() => _hud?.Destroy());
            Release(() => _picture?.Destroy());
            Release(() => _interference?.Dispose());
            Release(() => _telemetry?.Dispose());
            Release(() => _recorder?.Release());
            Release(() => _overlay?.Release());

            if (_current == this)
            {
                _current = null;
            }
        }

        private static void Release(Action part)
        {
            try
            {
                part();
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Operator view: a part was not released: {ex}");
            }
        }
    }
}
