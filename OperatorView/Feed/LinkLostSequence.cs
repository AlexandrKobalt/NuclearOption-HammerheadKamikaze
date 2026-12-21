using HammerheadKamikaze.OperatorView.Telemetry;
using HammerheadKamikaze.OperatorView.Ui;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// The drone is lost: full static and a "LINK TERMINATED" summary on <see cref="FeedOverlay"/> that fades out.
    /// It outlives the cockpit view (the game leaves it when the drone dies), which is why it is on the overlay.
    /// </summary>
    internal sealed class LinkLostSequence
    {
        public const float Duration = 3f;
        private const float FadeDuration = 0.8f;

        private readonly FeedOverlay _overlay;
        private float _time;
        private float _rollPhase;

        public LinkLostSequence(FeedOverlay overlay, FeedTelemetry telemetry)
        {
            _overlay = overlay;

            overlay.Visible = true;
            overlay.Intro.alpha = 0f;
            overlay.Static.alpha = 1f;
            overlay.Noise.color = Color.white;
            overlay.Flash.gameObject.SetActive(true);
            overlay.Flash.color = new Color(0f, 0f, 0f, 0.82f);

            string summary = telemetry != null
                ? $"T+ {TextFormat.MinutesSeconds(telemetry.FlightTime)}   DIST {UnitConverter.DistanceReading(telemetry.DistanceFlown)}"
                : string.Empty;
            overlay.CenterText.text = "<color=#ff4040>LINK TERMINATED</color>\n<size=45%><color=#9fffa8>" + summary + "</color></size>";
            overlay.CenterText.gameObject.SetActive(true);

            FeedAudio.PlayCrackle();
        }

        /// <summary>1 while the screen is fully shown, falling to 0 at the end.</summary>
        public float Fade { get; private set; } = 1f;

        public bool Finished
        {
            get { return _time >= Duration; }
        }

        public void Update(float dt)
        {
            _time += dt;
            _overlay.AnimateNoise(dt);

            _rollPhase = Mathf.Repeat(_rollPhase + dt * 1.3f, 1.3f);
            UiFactory.SetBand(_overlay.RollBar, _rollPhase - 0.15f, 0.15f, new Color(1f, 1f, 1f, 0.25f));

            Fade = 1f - Mathf.Clamp01((_time - (Duration - FadeDuration)) / FadeDuration);
            _overlay.Static.alpha = Fade;
            _overlay.Flash.color = new Color(0f, 0f, 0f, 0.82f * Fade);
            _overlay.CenterText.alpha = Fade;
        }
    }
}
