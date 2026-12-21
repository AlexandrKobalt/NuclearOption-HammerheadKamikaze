using HammerheadKamikaze.OperatorView.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// Full-screen overlay for the moments when the video link itself is the picture: the connect intro
    /// (<see cref="IntroSequence"/>) and the "link terminated" screen (<see cref="LinkLostSequence"/>).
    /// It covers everything, the game's UI included, and is switched off while the live feed is up, so the
    /// live view never sits above the map or menus. A passive view: the sequences drive its elements.
    /// </summary>
    internal sealed class FeedOverlay
    {
        public const int SortingOrder = 5000;

        private readonly Canvas _canvas;
        private float _noiseTimer;

        // intro
        public readonly CanvasGroup Intro;
        public readonly Image IntroBackground;
        public readonly RectTransform Card;
        public readonly RawImage CardImage;
        public readonly TextMeshProUGUI Console;

        // static over the intro and the "link terminated" screen
        public readonly CanvasGroup Static;
        public readonly RawImage Noise;
        public readonly Image RollBar;

        public readonly Image Flash;
        public readonly TextMeshProUGUI CenterText;

        public FeedOverlay(Transform parent)
        {
            GameObject canvasObject = new GameObject("HK_FeedOverlay");
            canvasObject.transform.SetParent(parent, false);

            _canvas = canvasObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = SortingOrder;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = FeedStyle.ReferenceResolution;
            scaler.matchWidthOrHeight = FeedStyle.MatchWidthOrHeight;

            Transform root = canvasObject.transform;

            // Intro: black background, the test card (keeps its aspect ratio, letterboxed like an old 4:3 set), the boot console.
            Intro = UiFactory.Group("Intro", root);
            IntroBackground = UiFactory.Fullscreen<Image>("Background", Intro.transform);
            IntroBackground.color = Color.black;

            Card = UiFactory.Rect("TestCard", Intro.transform);
            Card.anchorMin = Card.anchorMax = new Vector2(0.5f, 0.5f);
            Texture2D cardTexture = FeedTextures.GetTestCard();
            AspectRatioFitter fitter = Card.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = cardTexture != null && cardTexture.height > 0
                ? (float)cardTexture.width / cardTexture.height
                : FeedTextures.TestCardAspect;

            CardImage = UiFactory.Fullscreen<RawImage>("Card", Card);
            CardImage.texture = cardTexture;

            TextMeshProUGUI channel = UiFactory.Text(Card, TextAlignmentOptions.TopRight, 64f, new Color(0.35f, 1f, 0.45f), singleLine: false);
            UiFactory.Place(channel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -20f), new Vector2(300f, 90f), new Vector2(1f, 1f));
            channel.text = FeedStyle.Mono("CH 04");

            Console = UiFactory.Text(Intro.transform, TextAlignmentOptions.TopLeft, 26f, new Color(0.55f, 1f, 0.62f), singleLine: false);
            UiFactory.Place(Console.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, -140f), new Vector2(1500f, 800f), new Vector2(0f, 1f));

            // Static over the intro: noise, a rolling bar, scanlines.
            Static = UiFactory.Group("Static", root);
            Noise = UiFactory.Fullscreen<RawImage>("Noise", Static.transform);
            Noise.texture = FeedTextures.GetNoise();
            Noise.color = new Color(1f, 1f, 1f, 0f);
            RollBar = UiFactory.Fullscreen<Image>("RollBar", Static.transform);
            RollBar.color = Color.clear;
            RawImage scanlines = UiFactory.Fullscreen<RawImage>("Scanlines", Static.transform);
            scanlines.texture = FeedTextures.GetScanlines();
            scanlines.uvRect = new Rect(0f, 0f, 1f, Mathf.Max(1f, Screen.height / 3f));
            scanlines.color = Color.white;

            Flash = UiFactory.Fullscreen<Image>("Flash", root);
            Flash.color = Color.clear;
            Flash.gameObject.SetActive(false);

            CenterText = UiFactory.Text(root, TextAlignmentOptions.Center, 64f, Color.white, singleLine: false);
            UiFactory.Stretch(CenterText.rectTransform);
            CenterText.gameObject.SetActive(false);
        }

        public bool Visible
        {
            get { return _canvas != null && _canvas.enabled; }
            set
            {
                if (_canvas != null && _canvas.enabled != value)
                {
                    _canvas.enabled = value;
                }
            }
        }

        /// <summary>Moves the noise texture about 30 times a second so the static looks alive.</summary>
        public void AnimateNoise(float dt)
        {
            _noiseTimer += dt;
            if (_noiseTimer > 0.033f)
            {
                _noiseTimer = 0f;
                Noise.uvRect = FeedTextures.RandomNoiseRect();
            }
        }
    }
}
