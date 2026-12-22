using System;
using HammerheadKamikaze.OperatorView.Terminal;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed.Model
{
    /// <summary>
    /// Draws a <see cref="DroneModel"/> on the station's canvas as a wireframe with solid faces, in the manner of the
    /// game's own cockpit boot clips. What is seen at a moment is up to the <see cref="DronePose"/>.
    /// </summary>
    internal sealed class DroneDrawing
    {
        // Quaternions (w, x, y, z) of the basis screen right, screen up, towards the viewer, by DroneView. x is mirrored, z is the nose.
        // Neighbours in the order of the checks are close to each other, so that the drone turns calmly.
        private static readonly Vector4[] Views =
        {
            Basis(new Vector3(0f, 0f, -1f), new Vector3(-1f, 0f, 0f)),
            SeenFrom(1f, 0f, 0f),
            SeenFrom(0.6f, 0.45f, 0.9f),
            SeenFrom(1f, 0.5f, -0.8f),
            SeenFrom(1f, 0.9f, 0f),
            SeenFrom(1f, -0.5f, 0.5f),
            SeenFrom(0.8f, 0.2f, 1f)
        };

        private readonly DroneModel _model;
        // Screen x, y, depth, and the place along the airframe for the build-up.
        private readonly Vector4[] _points;
        private float[] _depth = Array.Empty<float>();

        private RectInt _area;
        private float _scale;
        private Vector3 _middle;
        private Vector3 _right;
        private Vector3 _up;
        private Vector3 _near;

        public DroneDrawing(DroneModel model)
        {
            _model = model;
            _points = new Vector4[model.VertexCount];
        }

        public void Draw(PixelCanvas canvas, RectInt area, in DronePose pose, Color32 line, Color32 solid)
        {
            Fit(area, pose);
            Project(pose);
            float cut = Mathf.Lerp(_model.Min.z, _model.Max.z, Mathf.Clamp01(pose.Build)) + 0.01f;

            int size = area.width * area.height;
            if (_depth.Length != size)
            {
                _depth = new float[size];
            }

            for (int i = 0; i < size; i++)
            {
                _depth[i] = float.MinValue;
            }

            for (int i = 0; i < _model.Triangles.Count; i += 3)
            {
                int a = _model.Triangles[i];
                Face(canvas, _points[a], _points[_model.Triangles[i + 1]], _points[_model.Triangles[i + 2]], cut, Lit(a, pose) ? Dim(pose.HighlightColor, 0.45f) : solid);
            }

            // The parts that are pointed out go last, over the edges they share with their neighbours.
            Color32 rest = pose.Highlight == DroneParts.None && !pose.MarkCamera ? line : Dim(line, 0.6f);
            foreach (Vector2Int edge in _model.Edges)
            {
                if (!Lit(edge.x, pose))
                {
                    Edge(canvas, _points[edge.x], _points[edge.y], cut, rest);
                }
            }

            foreach (Vector2Int edge in _model.Edges)
            {
                if (Lit(edge.x, pose))
                {
                    Edge(canvas, _points[edge.x], _points[edge.y], cut, pose.HighlightColor);
                }
            }

            if (pose.MarkCamera && _model.Camera.HasValue)
            {
                Mark(canvas, Place(_model.Camera.Value), pose.HighlightColor);
            }
        }

        private bool Lit(int vertex, in DronePose pose)
        {
            return (_model.PartOf(vertex) & pose.Highlight) != 0;
        }

        private static Color32 Dim(Color32 color, float share)
        {
            return new Color32((byte)(color.r * share), (byte)(color.g * share), (byte)(color.b * share), color.a);
        }

        // Four corners around a point.
        private void Mark(PixelCanvas canvas, Vector4 point, Color32 color)
        {
            const int reach = 14, arm = 6;
            int x = _area.x + Mathf.RoundToInt(point.x), y = _area.y + Mathf.RoundToInt(point.y);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int level = -1; level <= 1; level += 2)
                {
                    int cx = x + side * reach, cy = y + level * reach;
                    canvas.Line(cx, cy, cx - side * arm, cy, color);
                    canvas.Line(cx, cy, cx, cy - level * arm, color);
                }
            }

            canvas.Fill(x - 1, y - 1, 3, 3, color);
        }

        private void Fit(RectInt area, in DronePose pose)
        {
            _area = area;
            Vector3 size = _model.Max - _model.Min;
            _middle = (_model.Max + _model.Min) * 0.5f;
            _scale = Mathf.Min((area.width - 20) / Mathf.Max(size.z, 0.1f), (area.height - 16) / Mathf.Max(pose.Still ? 0f : size.x, size.y, 0.1f));
        }

        private void Project(in DronePose pose)
        {
            Vector4 q = Slerp(Views[(int)pose.From], Views[(int)pose.To], Ease(pose.Turn));
            float spread = Ease(pose.Spread);
            float w = q.x, a = q.y, b = q.z, c = q.w;
            _right = new Vector3(1f - 2f * (b * b + c * c), 2f * (a * b - c * w), 2f * (a * c + b * w));
            _up = new Vector3(2f * (a * b + c * w), 1f - 2f * (a * a + c * c), 2f * (b * c - a * w));
            _near = new Vector3(2f * (a * c - b * w), 2f * (b * c + a * w), 1f - 2f * (a * a + b * b));

            for (int i = 0; i < _points.Length; i++)
            {
                _points[i] = Place(_model.Vertex(i, spread));
            }
        }

        private Vector4 Place(Vector3 v)
        {
            // Mirrored x: the game's space is left-handed, the views are not.
            var p = new Vector3(_middle.x - v.x, v.y - _middle.y, v.z - _middle.z) * _scale;
            return new Vector4(_area.width * 0.5f + Vector3.Dot(_right, p), _area.height * 0.5f - Vector3.Dot(_up, p), Vector3.Dot(_near, p), v.z);
        }

        private void Face(PixelCanvas canvas, Vector4 a, Vector4 b, Vector4 c, float cut, Color32 color)
        {
            float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            if (Mathf.Abs(area) < 1e-6f)
            {
                return;
            }

            int left = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
            int right = Mathf.Min(_area.width - 1, Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int top = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
            int bottom = Mathf.Min(_area.height - 1, Mathf.FloorToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    float v = ((x - a.x) * (c.y - a.y) - (y - a.y) * (c.x - a.x)) / area;
                    float w = ((b.x - a.x) * (y - a.y) - (b.y - a.y) * (x - a.x)) / area;
                    float u = 1f - v - w;
                    if (u < 0f || v < 0f || w < 0f || u * a.w + v * b.w + w * c.w > cut)
                    {
                        continue;
                    }

                    float depth = u * a.z + v * b.z + w * c.z;
                    int i = y * _area.width + x;
                    if (depth > _depth[i])
                    {
                        _depth[i] = depth;
                        canvas.Fill(_area.x + x, _area.y + y, 1, 1, color);
                    }
                }
            }
        }

        private void Edge(PixelCanvas canvas, Vector4 a, Vector4 b, float cut, Color32 color)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y))));
            for (int i = 0; i <= steps; i++)
            {
                Vector4 p = a + (b - a) * (i / (float)steps);
                int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y);
                // Slightly in front of its own faces.
                if (x >= 0 && y >= 0 && x < _area.width && y < _area.height && p.w <= cut && p.z >= _depth[y * _area.width + x] - 1.5f)
                {
                    canvas.Fill(_area.x + x, _area.y + y, 1, 1, color);
                }
            }
        }

        private static Vector4 SeenFrom(float x, float y, float z)
        {
            Vector3 near = new Vector3(x, y, z) / Mathf.Sqrt(x * x + y * y + z * z);
            Vector3 right = Vector3.Cross(new Vector3(0f, 1f, 0f), near);
            right /= right.magnitude;
            return Basis(right, Vector3.Cross(near, right));
        }

        private static Vector4 Basis(Vector3 right, Vector3 up)
        {
            Vector3 near = Vector3.Cross(right, up);
            float trace = right.x + up.y + near.z;
            if (trace > 0f)
            {
                float s = Mathf.Sqrt(trace + 1f) * 2f;
                return new Vector4(s / 4f, (near.y - up.z) / s, (right.z - near.x) / s, (up.x - right.y) / s);
            }

            if (right.x > up.y && right.x > near.z)
            {
                float s = Mathf.Sqrt(1f + right.x - up.y - near.z) * 2f;
                return new Vector4((near.y - up.z) / s, s / 4f, (up.x + right.y) / s, (near.x + right.z) / s);
            }

            if (up.y > near.z)
            {
                float s = Mathf.Sqrt(1f + up.y - right.x - near.z) * 2f;
                return new Vector4((right.z - near.x) / s, (up.x + right.y) / s, s / 4f, (near.y + up.z) / s);
            }

            float t = Mathf.Sqrt(1f + near.z - right.x - up.y) * 2f;
            return new Vector4((up.x - right.y) / t, (near.x + right.z) / t, (near.y + up.z) / t, t / 4f);
        }

        private static Vector4 Slerp(Vector4 a, Vector4 b, float t)
        {
            float dot = Vector4.Dot(a, b);
            if (dot < 0f)
            {
                b = -b;
                dot = -dot;
            }

            float angle = Mathf.Acos(Mathf.Min(1f, dot)), sin = Mathf.Sin(angle);
            return sin < 1e-4f ? a : a * (Mathf.Sin((1f - t) * angle) / sin) + b * (Mathf.Sin(t * angle) / sin);
        }

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
