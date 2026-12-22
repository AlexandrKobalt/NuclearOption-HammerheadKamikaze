using HammerheadKamikaze.OperatorView.Terminal;
using HammerheadKamikaze.OperatorView.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// Full-screen overlay for the moments when the video link itself is the picture: the connect intro
    /// (<see cref="IntroSequence"/>) and the loss of the link (<see cref="LinkLostSequence"/>). It covers everything,
    /// the game's UI included, and is switched off while the live feed is up, so the live view never sits above the
    /// map or menus. A passive view: the sequences drive its layers, listed here from the bottom up.
    /// </summary>
    internal sealed class FeedOverlay
    {
        public const int SortingOrder = 5000;

        private static FeedOverlay _latest;

        private readonly Canvas _canvas;
        private float _noiseTimer;

        public readonly Image Backdrop;
        public readonly RawImage Frozen;
        public readonly TearBands FrozenTear;
        public readonly RectTransform Card;
        public readonly RawImage CardImage;
        public readonly TearBands CardTear;
        public readonly TerminalScreen Screen;
        public readonly RawImage Noise;
        public readonly RawImage Scanlines;
        public readonly Image Flash;

        public FeedOverlay(Transform parent)
        {
            GameObject canvasObject = new GameObject("HK_FeedOverlay");
            canvasObject.transform.SetParent(parent, false);

            // No scaler: one canvas unit is one screen pixel, the units the terminal screen lays itself out in.
            _canvas = canvasObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = SortingOrder;
            _canvas.pixelPerfect = true;

            Transform root = canvasObject.transform;

            Backdrop = UiFactory.Fullscreen<Image>("Backdrop", root);
            Backdrop.color = Color.black;

            Frozen = UiFactory.Fullscreen<RawImage>("FrozenFrame", root);
            FrozenTear = new TearBands(Frozen.transform);

            // The test card keeps its aspect ratio, letterboxed like an old 4:3 set.
            RectTransform cardArea = UiFactory.Rect("CardArea", root);
            UiFactory.Stretch(cardArea);
            Card = UiFactory.Rect("TestCard", cardArea);
            Card.anchorMin = Card.anchorMax = new Vector2(0.5f, 0.5f);
            Texture2D cardTexture = FeedTextures.GetTestCard();
            AspectRatioFitter fitter = Card.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = cardTexture != null && cardTexture.height > 0
                ? (float)cardTexture.width / cardTexture.height
                : FeedTextures.TestCardAspect;
            CardImage = UiFactory.Fullscreen<RawImage>("Card", Card);
            CardImage.texture = cardTexture;
            CardTear = new TearBands(Card);

            Screen = new TerminalScreen(root);

            Noise = UiFactory.Fullscreen<RawImage>("Noise", root);
            Noise.texture = FeedTextures.GetNoise();
            Scanlines = UiFactory.Fullscreen<RawImage>("Scanlines", root);
            Scanlines.texture = FeedTextures.GetScanlines();
            Scanlines.uvRect = new Rect(0f, 0f, 1f, Mathf.Max(1f, UnityEngine.Screen.height / 3f));

            Flash = UiFactory.Fullscreen<Image>("Flash", root);

            _latest = this;
            Reset();
        }

        /// <summary>True while an overlay is on screen: it then takes the Enter key (see <c>Patches.ChatOpenPatch</c>).</summary>
        public static bool IsCovering
        {
            get { return _latest != null && _latest._canvas != null && _latest._canvas.enabled; }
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

        /// <summary>Switches every layer off and empties the screen; a sequence then turns on what it needs.</summary>
        public void Reset()
        {
            Backdrop.enabled = false;
            Backdrop.color = Color.black;
            Frozen.enabled = false;
            FrozenTear.Hide();
            Card.gameObject.SetActive(false);
            CardTear.Hide();
            Screen.Alpha = 1f;
            Screen.Begin();
            Screen.End();
            SetNoise(0f);
            Flash.enabled = false;
        }

        /// <summary>
        /// Interference of the video channel, scanlines included. Only for what comes through the camera: the ground
        /// station's own screens (connect, report) are clean.
        /// </summary>
        public void SetNoise(float amount)
        {
            Noise.enabled = amount > 0f;
            Scanlines.enabled = amount > 0f;
            Noise.color = new Color(1f, 1f, 1f, Mathf.Clamp01(amount));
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

        /// <summary>A boxed line of text in the middle of the test card.</summary>
        public void Stamp(string text, Color color)
        {
            int width = text.Length + 6;
            int column = (TerminalScreen.Columns - width) / 2;
            Screen.Rect(column * 20f, 13 * 36f, width * 20f, 3 * 36f, Color.black);
            Screen.Box(column, 13, width, 3, color, twin: true);
            Screen.Put(column + 3, 14, text, color);
        }
    }
}
