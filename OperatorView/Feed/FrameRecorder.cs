using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// Keeps a copy of the last frame the operator saw, to freeze on when the link drops. <see cref="Capture"/> is
    /// called at the end of every live frame, and not once the drone is hit, so the copy predates the explosion.
    /// </summary>
    internal sealed class FrameRecorder
    {
        private RenderTexture _texture;
        private bool _captured;

        /// <summary>The last captured frame, null if there is none.</summary>
        public Texture Frame
        {
            get { return _captured ? _texture : null; }
        }

        public bool Flipped
        {
            get { return SystemInfo.graphicsUVStartsAtTop; }
        }

        /// <summary>Only valid at the end of a frame (<c>WaitForEndOfFrame</c>).</summary>
        public void Capture()
        {
            if (_texture == null || _texture.width != Screen.width || _texture.height != Screen.height)
            {
                Release();
                _texture = new RenderTexture(Screen.width, Screen.height, 0) { hideFlags = HideFlags.HideAndDontSave };
            }

            ScreenCapture.CaptureScreenshotIntoRenderTexture(_texture);
            _captured = true;
        }

        public void Release()
        {
            if (_texture != null)
            {
                _texture.Release();
                Object.Destroy(_texture);
                _texture = null;
            }

            _captured = false;
        }
    }
}
