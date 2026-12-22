using System;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed.Model
{
    /// <summary>The visible surface of a unit as plain triangles: x right, y up, z forward, metres.</summary>
    internal sealed class UnitShape
    {
        public readonly Vector3[] Vertices;
        public readonly int[] Triangles;
        /// <summary>Bounds to fit into a picture: all of the unit but thin things on top, such as antennas.</summary>
        public readonly Vector3 Min;
        public readonly Vector3 Max;

        public UnitShape(Vector3[] vertices, int[] triangles)
        {
            Vertices = vertices;
            Triangles = triangles;
            Min = Vector3.positiveInfinity;
            Max = Vector3.negativeInfinity;
            foreach (Vector3 v in vertices)
            {
                Min = Vector3.Min(Min, v);
                Max = Vector3.Max(Max, v);
            }

            Max.y = Mathf.Max(BodyTop(), Min.y + 0.1f);
        }

        // The height that all but the last hundredth of the surface stays below.
        private float BodyTop()
        {
            var tops = new float[Triangles.Length / 3];
            var areas = new float[tops.Length];
            float left = 0f;
            for (int i = 0; i < tops.Length; i++)
            {
                Vector3 a = Vertices[Triangles[i * 3]], b = Vertices[Triangles[i * 3 + 1]], c = Vertices[Triangles[i * 3 + 2]];
                tops[i] = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                areas[i] = Vector3.Cross(b - a, c - a).magnitude;
                left += areas[i];
            }

            left *= 0.01f;
            Array.Sort(tops, areas);
            int last = tops.Length - 1;
            while (last > 0 && left > areas[last])
            {
                left -= areas[last--];
            }

            return last >= 0 ? tops[last] : Max.y;
        }
    }
}
