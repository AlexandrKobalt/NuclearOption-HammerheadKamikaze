using System;
using System.Threading;
using HammerheadKamikaze.OperatorView.Terminal;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed.Model
{
    /// <summary>
    /// A small turning picture of a unit at one size. Its <see cref="Steps"/> angles are drawn in the background
    /// (<see cref="RenderNext"/>, see <see cref="UnitPictures"/>), beginning with the one wanted next; the main thread only
    /// copies those that are finished.
    /// </summary>
    internal sealed class UnitPicture
    {
        public const int Steps = 96;

        // A picture not asked for this long is not drawn any further, milliseconds: the report is closed, or its layout
        // has changed and the time belongs to the pictures of another size.
        private const int IdleTime = 1000;

        private readonly UnitShape _shape;
        private readonly Vector2Int _size;
        // Filled by the background thread, one at a time.
        private readonly byte[][] _frames = new byte[Steps][];
        private byte[] _last;
        private volatile int _wanted;
        private volatile int _askedAt;
        private volatile bool _dropped;

        public UnitPicture(UnitShape shape, Vector2Int size)
        {
            _shape = shape;
            _size = size;
        }

        /// <summary>Memory taken with all angles drawn.</summary>
        public long Bytes
        {
            get { return (long)Steps * _size.x * _size.y; }
        }

        /// <summary>All angles are drawn.</summary>
        public bool Complete { get; private set; }

        /// <summary>Set while angles are being drawn; the owner starts the drawing and starts it again after a pause.</summary>
        public volatile bool Rendering;

        /// <summary>The picture is needed now, beginning with this angle.</summary>
        public void Ask(int step)
        {
            _wanted = step;
            _askedAt = Environment.TickCount;
        }

        /// <summary>Not needed any more: the angles still missing are not drawn.</summary>
        public void Drop()
        {
            _dropped = true;
        }

        /// <summary>Background thread: draws one more angle. False if there is nothing to draw for now.</summary>
        public bool RenderNext(UnitRenderer renderer)
        {
            if (_dropped || Environment.TickCount - _askedAt > IdleTime)
            {
                return false;
            }

            int first = _wanted;
            for (int i = 0; i < Steps; i++)
            {
                int step = (first + i) % Steps;
                if (_frames[step] == null)
                {
                    Volatile.Write(ref _frames[step], renderer.Render(_shape, _size, step * 2f * Mathf.PI / Steps));
                    return true;
                }
            }

            Complete = true;
            return false;
        }

        /// <summary>Draws the angle, or the last one shown while it is not finished, with its top left corner at the position.</summary>
        public void Draw(PixelCanvas canvas, Vector2Int position, int step, Color32 line, Color32 solid)
        {
            _last = Volatile.Read(ref _frames[step]) ?? _last;
            if (_last == null)
            {
                return;
            }

            for (int y = 0; y < _size.y; y++)
            {
                for (int x = 0; x < _size.x; x++)
                {
                    byte pixel = _last[y * _size.x + x];
                    if (pixel != UnitRenderer.Empty)
                    {
                        canvas.Fill(position.x + x, position.y + y, 1, 1, pixel == UnitRenderer.Outline ? line : Shade(solid, pixel));
                    }
                }
            }
        }

        private static Color32 Shade(Color32 solid, byte shade)
        {
            float k = 0.6f + 0.4f * shade;
            return new Color32((byte)Mathf.Min(255f, solid.r * k), (byte)Mathf.Min(255f, solid.g * k), (byte)Mathf.Min(255f, solid.b * k), 255);
        }
    }
}
