using System;
using HammerheadKamikaze.OperatorView.Terminal;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed.Model
{
    /// <summary>
    /// A small turning picture of a <see cref="UnitShape"/> in the station's style: shaded faces, bright lines. The lines
    /// are found in the finished picture, where depth or direction of the surface jumps, so that a detailed model stays
    /// readable at any size. Each of the <see cref="Steps"/> angles is drawn once and kept.
    /// </summary>
    internal sealed class UnitPicture
    {
        public const int Steps = 96;

        // Pixels of a picture: nothing, a shade of the surface, or a line.
        private const byte Empty = 0;
        private const byte Shades = 4;
        private const byte Outline = Shades + 1;

        // Finer than the picture, so that thin barrels and antennas do not break up.
        private const int Fine = 2;
        // How far above the horizon the unit is seen from, as a slope.
        private const float ViewHeight = 0.35f;
        private const float CreaseCosine = 0.72f;
        // Share of the unit's size.
        private const float DepthJump = 0.035f;

        private static readonly Vector3 Light = new Vector3(-0.45f, 0.75f, 0.5f) / Mathf.Sqrt(0.45f * 0.45f + 0.75f * 0.75f + 0.5f * 0.5f);

        // Shared by all pictures: one is drawn at a time.
        private static float[] _depth = Array.Empty<float>();
        private static Vector3[] _normal = Array.Empty<Vector3>();
        private static Vector3[] _points = Array.Empty<Vector3>();

        private readonly UnitShape _shape;
        private readonly byte[][] _frames = new byte[Steps][];
        private Vector2Int _size;
        private byte[] _last;

        public UnitPicture(UnitShape shape)
        {
            _shape = shape;
        }

        /// <param name="budget">New angles that may still be drawn in this frame; the last one stays up meanwhile.</param>
        public void Draw(PixelCanvas canvas, RectInt area, int step, Color32 line, Color32 solid, ref int budget)
        {
            if (area.width <= 0 || area.height <= 0)
            {
                return;
            }

            var size = new Vector2Int(area.width, area.height);
            if (size != _size)
            {
                _size = size;
                _last = null;
                Array.Clear(_frames, 0, Steps);
            }

            if (_frames[step] == null && budget > 0)
            {
                budget--;
                _frames[step] = Render(step * 2f * Mathf.PI / Steps);
            }

            _last = _frames[step] ?? _last;
            if (_last == null)
            {
                return;
            }

            for (int y = 0; y < size.y; y++)
            {
                for (int x = 0; x < size.x; x++)
                {
                    byte pixel = _last[y * size.x + x];
                    if (pixel != Empty)
                    {
                        canvas.Fill(area.x + x, area.y + y, 1, 1, pixel == Outline ? line : Shade(solid, pixel));
                    }
                }
            }
        }

        private static Color32 Shade(Color32 solid, byte shade)
        {
            float k = 0.6f + 0.4f * shade;
            return new Color32((byte)Mathf.Min(255f, solid.r * k), (byte)Mathf.Min(255f, solid.g * k), (byte)Mathf.Min(255f, solid.b * k), 255);
        }

        private byte[] Render(float angle)
        {
            int width = _size.x * Fine, height = _size.y * Fine, count = width * height;
            if (_depth.Length < count)
            {
                _depth = new float[count];
                _normal = new Vector3[count];
            }

            for (int i = 0; i < count; i++)
            {
                _depth[i] = float.MinValue;
            }

            float extent = Project(angle, width, height);
            for (int i = 0; i < _shape.Triangles.Length; i += 3)
            {
                Face(_points[_shape.Triangles[i]], _points[_shape.Triangles[i + 1]], _points[_shape.Triangles[i + 2]], width, height);
            }

            Reduce();
            return Trace(extent * DepthJump / Fine);
        }

        // Screen x, y (down) and depth of every vertex, in fine pixels. Returns the size of the unit on them.
        private float Project(float angle, int width, int height)
        {
            Vector3 size = _shape.Max - _shape.Min, middle = (_shape.Max + _shape.Min) * 0.5f;
            float across = Mathf.Sqrt(size.x * size.x + size.z * size.z);
            float cosine = 1f / Mathf.Sqrt(1f + ViewHeight * ViewHeight), sine = ViewHeight * cosine;
            // Room for every angle.
            float scale = Mathf.Min((width - 4) / Mathf.Max(across, 0.1f), (height - 4) / Mathf.Max(size.y * cosine + across * sine, 0.1f));
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);

            Vector3[] vertices = _shape.Vertices;
            if (_points.Length < vertices.Length)
            {
                _points = new Vector3[vertices.Length];
            }

            for (int i = 0; i < vertices.Length; i++)
            {
                float x = (vertices[i].x - middle.x) * scale, y = (vertices[i].y - middle.y) * scale, z = (vertices[i].z - middle.z) * scale;
                // Mirrored x: the game's space is left-handed, the view is not.
                float turnedX = -x * cos - z * sin, turnedZ = -x * sin + z * cos;
                _points[i] = new Vector3(width * 0.5f + turnedX, height * 0.5f - (y * cosine - turnedZ * sine), turnedZ * cosine + y * sine);
            }

            return across * scale;
        }

        private static void Face(Vector3 a, Vector3 b, Vector3 c, int width, int height)
        {
            float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            if (area > -1e-6f && area < 1e-6f)
            {
                return;
            }

            int left = Math.Max(0, (int)Math.Ceiling(Math.Min(a.x, Math.Min(b.x, c.x))));
            int right = Math.Min(width - 1, (int)Math.Floor(Math.Max(a.x, Math.Max(b.x, c.x))));
            int top = Math.Max(0, (int)Math.Ceiling(Math.Min(a.y, Math.Min(b.y, c.y))));
            int bottom = Math.Min(height - 1, (int)Math.Floor(Math.Max(a.y, Math.Max(b.y, c.y))));
            if (left > right || top > bottom)
            {
                return;
            }

            // Of the plane through the triangle, turned to the viewer; y up.
            float slopeX = ((b.z - a.z) * (c.y - a.y) - (c.z - a.z) * (b.y - a.y)) / area;
            float slopeY = ((c.z - a.z) * (b.x - a.x) - (b.z - a.z) * (c.x - a.x)) / area;
            float length = (float)Math.Sqrt(slopeX * slopeX + slopeY * slopeY + 1f);
            var normal = new Vector3(-slopeX / length, slopeY / length, 1f / length);

            float inverse = 1f / area;
            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    float v = ((x - a.x) * (c.y - a.y) - (y - a.y) * (c.x - a.x)) * inverse;
                    float w = ((b.x - a.x) * (y - a.y) - (b.y - a.y) * (x - a.x)) * inverse;
                    if (v < 0f || w < 0f || v + w > 1f)
                    {
                        continue;
                    }

                    float depth = a.z + v * (b.z - a.z) + w * (c.z - a.z);
                    int i = y * width + x;
                    if (depth > _depth[i])
                    {
                        _depth[i] = depth;
                        _normal[i] = normal;
                    }
                }
            }
        }

        // To the size of the picture: the nearest of the fine pixels stands for all of them. Works in place, front to back.
        private void Reduce()
        {
            int fine = _size.x * Fine;
            for (int y = 0; y < _size.y; y++)
            {
                for (int x = 0; x < _size.x; x++)
                {
                    int nearest = y * Fine * fine + x * Fine;
                    for (int k = 1; k < Fine * Fine; k++)
                    {
                        int i = (y * Fine + k / Fine) * fine + x * Fine + k % Fine;
                        if (_depth[i] > _depth[nearest])
                        {
                            nearest = i;
                        }
                    }

                    float depth = _depth[nearest];
                    _normal[y * _size.x + x] = _normal[nearest];
                    _depth[y * _size.x + x] = depth == float.MinValue ? depth : depth / Fine;
                }
            }
        }

        private byte[] Trace(float jump)
        {
            int width = _size.x, height = _size.y;
            var picture = new byte[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int i = y * width + x;
                    if (_depth[i] == float.MinValue)
                    {
                        continue;
                    }

                    // Creases are looked for on two sides only, or their lines would be two pixels wide.
                    bool line = x == 0 || y == 0 || x == width - 1 || y == height - 1
                        || Behind(i, i - 1, jump) || Behind(i, i + 1, jump) || Behind(i, i - width, jump) || Behind(i, i + width, jump)
                        || Crease(i, i + 1, jump) || Crease(i, i + width, jump);
                    picture[i] = line ? Outline : (byte)Mathf.Clamp(1 + (int)(Vector3.Dot(_normal[i], Light) * Shades), 1, Shades);
                }
            }

            return picture;
        }

        // The neighbour is empty or well behind this pixel, and more so than a steep surface explains.
        private static bool Behind(int i, int neighbour, float jump)
        {
            float slope = 1f / Math.Max(_normal[i].z, 0.15f);
            return _depth[i] - _depth[neighbour] > jump + slope;
        }

        private static bool Crease(int i, int neighbour, float jump)
        {
            return Math.Abs(_depth[i] - _depth[neighbour]) <= jump && Vector3.Dot(_normal[i], _normal[neighbour]) < CreaseCosine;
        }
    }
}
