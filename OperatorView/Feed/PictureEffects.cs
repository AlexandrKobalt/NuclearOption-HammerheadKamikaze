using HammerheadKamikaze.OperatorView.Ui;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// The look of the live video feed: camera post-processing (grain, tint, vignette, chromatic aberration, lens
    /// distortion) and a UI layer with static, scanlines, rolling and tearing bars, drop-outs and viewfinder brackets.
    /// The UI layer sits in the vanilla HUD canvas under the HUD (<see cref="GameHudLayer.Placement.Below"/>): it is
    /// part of the camera image, so the map and menus are drawn over it.
    /// </summary>
    internal sealed class PictureEffects
    {
        private readonly Volume _volume;
        private readonly VolumeProfile _profile;
        private readonly FilmGrain _filmGrain;
        private readonly ChromaticAberration _chromaticAberration;
        private readonly LensDistortion _lensDistortion;
        private readonly ColorAdjustments _colorAdjustments;

        private readonly GameHudLayer _layer;
        private readonly RawImage _noise;
        private readonly RawImage _scanlines;
        private readonly Image _rollBar;
        private readonly Image[] _tearBars;
        private readonly Image _dropout;
        private readonly CanvasGroup _frame;

        private float _noiseTimer;
        private float _tearTimer;
        private float _rollPhase;

        public PictureEffects(Transform volumeParent)
        {
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.hideFlags = HideFlags.HideAndDontSave;

            _profile = profile;
            _filmGrain = profile.Add<FilmGrain>(true);
            _filmGrain.intensity.value = 0.35f;
            _filmGrain.response.value = 0.8f;

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.value = new Color(0.02f, 0.05f, 0.02f);
            vignette.intensity.value = 0.35f;
            vignette.smoothness.value = 0.6f;
            vignette.rounded.value = false;

            _chromaticAberration = profile.Add<ChromaticAberration>(true);
            _chromaticAberration.intensity.value = 0.25f;

            _lensDistortion = profile.Add<LensDistortion>(true);
            _lensDistortion.intensity.value = 0.15f;

            _colorAdjustments = profile.Add<ColorAdjustments>(true);
            _colorAdjustments.postExposure.value = -0.2f;
            _colorAdjustments.saturation.value = -40f;
            _colorAdjustments.contrast.value = 15f;
            _colorAdjustments.colorFilter.value = new Color(0.85f, 1f, 0.85f);

            GameObject volumeObject = new GameObject("HK_FeedVolume");
            volumeObject.transform.SetParent(volumeParent, false);
            _volume = volumeObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 100f;
            _volume.weight = 0f;
            _volume.sharedProfile = profile;

            _layer = GameHudLayer.Create("HK_FeedPicture", GameHudLayer.Placement.Below);
            Transform root = _layer.Root;

            _noise = UiFactory.Fullscreen<RawImage>("Noise", root);
            _noise.texture = FeedTextures.GetNoise();
            _noise.color = new Color(1f, 1f, 1f, 0f);

            _rollBar = UiFactory.Fullscreen<Image>("RollBar", root);
            _rollBar.color = Color.clear;

            _tearBars = new Image[6];
            for (int i = 0; i < _tearBars.Length; i++)
            {
                _tearBars[i] = UiFactory.Fullscreen<Image>("Tear" + i, root);
                _tearBars[i].color = Color.clear;
            }

            _scanlines = UiFactory.Fullscreen<RawImage>("Scanlines", root);
            _scanlines.texture = FeedTextures.GetScanlines();
            _scanlines.uvRect = new Rect(0f, 0f, 1f, Mathf.Max(1f, Screen.height / 3f));
            _scanlines.color = Color.white;

            _dropout = UiFactory.Fullscreen<Image>("Dropout", root);
            _dropout.color = Color.clear;
            _dropout.gameObject.SetActive(false);

            _frame = UiFactory.Group("Frame", root);
            _frame.alpha = 0f;
            // The corner brackets belong to the operator HUD, not to the picture: with the vanilla HUD nothing of ours is drawn on it.
            if (ModConfig.CustomFlightHud.Value)
            {
                BuildBrackets(_frame.transform);
            }
        }

        /// <summary>
        /// One frame of the live picture. <paramref name="level"/> is the interference (0 clean, 1 almost gone),
        /// <paramref name="reveal"/> how far the feed has faded in after the intro (0..1), <paramref name="live"/>
        /// whether the intro is over (drop-outs only happen then).
        /// </summary>
        public void Update(float dt, float level, float reveal, bool live)
        {
            _layer.Refresh();
            _volume.weight = reveal;
            _frame.alpha = reveal;

            float time = Time.unscaledTime;
            _noise.color = new Color(1f, 1f, 1f, Mathf.Clamp01(level * 0.5f + 0.02f));
            _noiseTimer += dt;
            if (_noiseTimer > 0.033f)
            {
                _noiseTimer = 0f;
                _noise.uvRect = FeedTextures.RandomNoiseRect();
            }

            // Rolling bar and tearing bars grow with interference.
            _rollPhase = Mathf.Repeat(_rollPhase + dt * (0.12f + level * 1.2f), 1.3f);
            UiFactory.SetBand(_rollBar, _rollPhase - 0.15f, 0.13f, new Color(1f, 1f, 1f, level * 0.22f));
            UpdateTearing(dt, level);

            if (live)
            {
                float shimmer = 0.75f + 0.25f * Mathf.PerlinNoise(time * 6f, 3f);
                _scanlines.color = new Color(1f, 1f, 1f, shimmer);
            }

            // Post-processing.
            _chromaticAberration.intensity.value = Mathf.Clamp01(0.25f + 0.75f * level);
            float wobble = (Mathf.PerlinNoise(time * 18f, 9f) - 0.5f) * 2f;
            _lensDistortion.intensity.value = 0.15f + wobble * 0.45f * level;
            _lensDistortion.center.value = new Vector2(0.5f + wobble * 0.04f * level, 0.5f);
            _filmGrain.intensity.value = Mathf.Clamp01(0.35f + 0.55f * level);
            _colorAdjustments.saturation.value = -40f - 35f * level;

            // Brief dark drop-outs only at strong interference.
            bool dropout = live && level > 0.55f && Mathf.PerlinNoise(time * 30f, 7f) > 0.68f;
            if (_dropout.gameObject.activeSelf != dropout)
            {
                _dropout.gameObject.SetActive(dropout);
            }

            if (dropout)
            {
                _dropout.color = new Color(0f, 0f, 0f, Mathf.Lerp(0.15f, 0.6f, level));
            }
        }

        public void Destroy()
        {
            _layer.Destroy();
            if (_volume != null)
            {
                _volume.enabled = false;
            }

            // The effects are objects of their own, the profile does not take them along.
            if (_profile != null)
            {
                foreach (VolumeComponent effect in _profile.components)
                {
                    Object.Destroy(effect);
                }

                Object.Destroy(_profile);
            }
        }

        private void UpdateTearing(float dt, float level)
        {
            _tearTimer += dt;
            if (_tearTimer <= 0.06f)
            {
                return;
            }

            _tearTimer = 0f;
            for (int i = 0; i < _tearBars.Length; i++)
            {
                bool show = level > 0.12f && Random.value < level * 1.2f;
                if (!show)
                {
                    _tearBars[i].color = Color.clear;
                    continue;
                }

                float y = Random.value;
                float height = Mathf.Lerp(0.004f, 0.035f, Random.value) * (0.5f + level);
                Color tint = (i % 3) == 0 ? new Color(1f, 1f, 1f, 0.5f)
                    : (i % 3) == 1 ? new Color(0.2f, 1f, 1f, 0.45f)
                    : new Color(1f, 0.2f, 0.9f, 0.45f);
                tint.a *= level;
                UiFactory.SetBand(_tearBars[i], y, height, tint);
            }
        }

        /// <summary>Viewfinder corner brackets at the screen margin; thin, so they stay clear of the HUD.</summary>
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
                    Image bar = UiFactory.Image("Bracket" + corner + "_" + arm, parent, color);
                    UiFactory.Place(bar.rectTransform, new Vector2(ax, ay), new Vector2(ax, ay), new Vector2(dx * margin, dy * margin),
                        arm == 0 ? new Vector2(length, thickness) : new Vector2(thickness, length), new Vector2(ax, ay));
                }
            }
        }
    }
}
