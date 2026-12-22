using HammerheadKamikaze.OperatorView.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Terminal
{
    /// <summary>
    /// Shows a <see cref="PixelCanvas"/> over the whole screen, every canvas pixel a square of whole screen pixels:
    /// 3 x 3 at 1080p (a 640 x 360 canvas), 6 x 6 at 4K. The canvas takes the size of the screen divided by that
    /// zoom, so other resolutions get a larger canvas, not blurred pixels or margins.
    /// Redrawn in full between <see cref="Begin"/> and <see cref="End"/>. Must sit on a canvas with no scaling.
    /// </summary>
    internal sealed class PixelScreen
    {
        // The smallest canvas the station screens fit on.
        private const int MinWidth = 600;
        private const int MinHeight = 340;

        private readonly RawImage _image;
        private Texture2D _texture;

        public PixelScreen(Transform parent)
        {
            _image = UiFactory.RawImage("PixelScreen", parent, Color.white);
            // Canvas rows run from the top, texture rows from the bottom.
            _image.uvRect = new Rect(0f, 1f, 1f, -1f);
            _image.enabled = false;
        }

        public PixelCanvas Canvas { get; } = new PixelCanvas();

        public float Alpha
        {
            set { _image.color = new Color(1f, 1f, 1f, value); }
        }

        /// <summary>The size the canvas has on the current screen.</summary>
        public static Vector2Int CanvasSize
        {
            get
            {
                int zoom = Zoom;
                return new Vector2Int(Mathf.CeilToInt(Screen.width / (float)zoom), Mathf.CeilToInt(Screen.height / (float)zoom));
            }
        }

        private static int Zoom
        {
            get { return Mathf.Max(1, Mathf.Min(Screen.width / MinWidth, Screen.height / MinHeight)); }
        }

        public void Begin()
        {
            int zoom = Zoom, width = CanvasSize.x, height = CanvasSize.y;
            if (width != Canvas.Width || height != Canvas.Height || _texture == null)
            {
                Release();
                _texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                _image.texture = _texture;
            }

            UiFactory.Place(_image.rectTransform, Vector2.up, Vector2.up, Vector2.zero, new Vector2(width * zoom, height * zoom), Vector2.up);
            Canvas.Begin(width, height);
        }

        public void End()
        {
            _image.enabled = Canvas.Drawn;
            if (Canvas.Drawn)
            {
                _texture.SetPixelData(Canvas.Pixels, 0);
                _texture.Apply(false);
            }
        }

        /// <summary>Takes everything off the screen.</summary>
        public void Hide()
        {
            _image.enabled = false;
        }

        public void Release()
        {
            if (_texture != null)
            {
                Object.Destroy(_texture);
                _texture = null;
            }
        }
    }
}
