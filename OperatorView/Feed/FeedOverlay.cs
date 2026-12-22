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
        public readonly PixelScreen Screen;
        public readonly RawImage Noise;
        public readonly RawImage Scanlines;
        public readonly Image Flash;

        public FeedOverlay(Transform parent)
        {
            GameObject canvasObject = new GameObject("HK_FeedOverlay");
            canvasObject.transform.SetParent(parent, false);

            // No scaler: one canvas unit is one screen pixel, the units the pixel screen lays itself out in.
            _canvas = canvasObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = SortingOrder;
            _canvas.pixelPerfect = true;

            Transform root = canvasObject.transform;

            Backdrop = UiFactory.Fullscreen<Image>("Backdrop", root);
            Backdrop.color = Color.black;

            Frozen = UiFactory.Fullscreen<RawImage>("FrozenFrame", root);
            FrozenTear = new TearBands(Frozen.transform);

            RectTransform cardArea = UiFactory.Rect("CardArea", root);
            UiFactory.Stretch(cardArea);
            Card = UiFactory.Rect("TestCard", cardArea);
            Texture2D cardTexture = FeedTextures.GetTestCard(out bool custom);
            if (custom)
            {
                // A picture of the player's own keeps its proportions; the colour bars fill any screen.
                Card.anchorMin = Card.anchorMax = new Vector2(0.5f, 0.5f);
                AspectRatioFitter fitter = Card.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = (float)cardTexture.width / Mathf.Max(1, cardTexture.height);
            }
            else
            {
                UiFactory.Stretch(Card);
            }

            CardImage = UiFactory.Fullscreen<RawImage>("Card", Card);
            CardImage.texture = cardTexture;
            CardTear = new TearBands(Card);

            Screen = new PixelScreen(root);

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
            Card.localScale = Vector3.one;
            CardImage.color = Color.white;
            CardTear.Hide();
            Screen.Alpha = 1f;
            Screen.Hide();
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

        /// <summary>Colour bars with a caption: the video channel without a picture.</summary>
        public void ShowBars(string caption, Color32 color)
        {
            Card.gameObject.SetActive(true);
            Screen.Begin();
            PixelCanvas canvas = Screen.Canvas;
            int width = PixelCanvas.TextWidth(caption, 2) + 32, height = 40;
            int x = (canvas.Width - width) / 2, y = (canvas.Height - height) / 2;
            canvas.Fill(x, y, width, height, TerminalPalette.Background);
            canvas.Text(x + 16, y + 8, caption, color, 2);
            Screen.End();
        }

        /// <summary>The textures made for this overlay; its objects go with their parent.</summary>
        public void Release()
        {
            Screen.Release();
        }
    }
}
