using System;
using HammerheadKamikaze.OperatorView.Feed;
using HammerheadKamikaze.OperatorView.Hud;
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
    /// <item><see cref="OperatorHud"/>: what the operator reads, where the vanilla HUD is;</item>
    /// <item><see cref="FeedOverlay"/> with <see cref="IntroSequence"/> and <see cref="LinkLostSequence"/>: the
    /// connect intro and the "link terminated" screen, over everything.</item>
    /// </list>
    /// Purely presentational and local to the player: nothing here is networked.
    /// </summary>
    // Runs its LateUpdate after the game's HUD scripts, so the vanilla instruments are hidden after they have refreshed themselves.
    [DefaultExecutionOrder(500)]
    internal sealed class OperatorViewSession : MonoBehaviour
    {
        private const float CrackleCooldown = 0.7f;

        private static OperatorViewSession _current;

        private Aircraft _aircraft;
        private FeedTelemetry _telemetry;
        private FeedInterference _interference;
        private PictureEffects _picture;
        private OperatorHud _hud;
        private FeedOverlay _overlay;
        private IntroSequence _intro;
        private LinkLostSequence _linkLost;
        private float _lastCrackleTime = -10f;

        /// <summary>The cockpit view of a drone was entered.</summary>
        public static void Begin(Aircraft aircraft)
        {
            if (aircraft == null)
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
                Plugin.Log.LogError($"Operator view failed to start and is switched off for this drone: {ex}");
                End();
            }
        }

        /// <summary>
        /// The cockpit view was left. If the drone was destroyed, the "link terminated" screen plays out;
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
            if (_current != null)
            {
                Destroy(_current.gameObject);
            }

            _current = null;
        }

        private void Initialize(Aircraft aircraft)
        {
            _aircraft = aircraft;
            string unitLabel = !string.IsNullOrEmpty(aircraft.definition.unitName) ? aircraft.definition.unitName : aircraft.definition.jsonKey;

            _telemetry = new FeedTelemetry(aircraft);
            _telemetry.Update(0.001f);
            _interference = new FeedInterference(aircraft);

            _picture = new PictureEffects(transform);
            _hud = new OperatorHud(aircraft, _telemetry, _interference, unitLabel);
            _overlay = new FeedOverlay(transform);
            _intro = new IntroSequence(_overlay, aircraft, unitLabel, _telemetry);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_linkLost != null)
            {
                _linkLost.Update(dt);
                _picture.ShowLinkLost(_linkLost.Fade);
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
            _hud.Update(dt, _intro.Reveal, _intro.IsLive);

            if (_intro.IsLive && _interference.ConsumeImpulse() && Time.unscaledTime - _lastCrackleTime > CrackleCooldown)
            {
                _lastCrackleTime = Time.unscaledTime;
                FeedAudio.PlayCrackle();
            }
        }

        private void LateUpdate()
        {
            _hud?.LateUpdate(Time.unscaledDeltaTime);
        }

        private void BeginLinkLost()
        {
            if (_linkLost != null)
            {
                return;
            }

            _interference.Dispose();
            _hud.Hide();
            _linkLost = new LinkLostSequence(_overlay, _telemetry);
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
            _hud?.Destroy();
            _picture?.Destroy();
            _interference?.Dispose();

            if (_current == this)
            {
                _current = null;
            }
        }
    }
}
