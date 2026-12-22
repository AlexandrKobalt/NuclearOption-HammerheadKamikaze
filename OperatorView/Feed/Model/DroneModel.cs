using System.Collections.Generic;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed.Model
{
    /// <summary>
    /// The low-poly shape of a drone for the station's drawing: x right, y up, z forward, metres, with the wings as
    /// they stand on the ground and the hinges that spread them. Plain data; <see cref="DroneModelReader"/> fills it.
    /// </summary>
    internal sealed class DroneModel
    {
        internal struct Hinge
        {
            public Vector3 Point;
            public Vector3 Axis;
            /// <summary>Turn from folded to spread, degrees.</summary>
            public float Angle;
        }

        // Edges between faces closer to coplanar than this are not drawn.
        private const float FlatCosine = 0.985f;

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<int> _vertexHinge = new List<int>();
        private readonly List<DroneParts> _vertexPart = new List<DroneParts>();
        private readonly List<int> _triangles = new List<int>();
        private readonly List<Hinge> _hinges = new List<Hinge>();
        private readonly List<Vector2Int> _edges = new List<Vector2Int>();

        public int VertexCount
        {
            get { return _vertices.Count; }
        }

        public IReadOnlyList<int> Triangles
        {
            get { return _triangles; }
        }

        public IReadOnlyList<Vector2Int> Edges
        {
            get { return _edges; }
        }

        /// <summary>Where the picture is taken from, null if the drone has no view point.</summary>
        public Vector3? Camera { get; set; }

        /// <summary>Bounds with the wings spread.</summary>
        public Vector3 Min { get; private set; }
        public Vector3 Max { get; private set; }

        public int AddHinge(Hinge hinge)
        {
            _hinges.Add(hinge);
            return _hinges.Count - 1;
        }

        /// <param name="hinge">Index of the hinge the part turns on, -1 for a fixed part.</param>
        public void AddPart(DroneParts part, Vector3[] vertices, int[] triangles, int hinge)
        {
            // Meshes repeat a vertex for every face normal; the edges need the shared ones.
            var merged = new Dictionary<Vector3Int, int>();
            var index = new int[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 v = vertices[i];
                var key = new Vector3Int(Mathf.RoundToInt(v.x * 100f), Mathf.RoundToInt(v.y * 100f), Mathf.RoundToInt(v.z * 100f));
                if (!merged.TryGetValue(key, out index[i]))
                {
                    index[i] = merged[key] = _vertices.Count;
                    _vertices.Add(v);
                    _vertexHinge.Add(hinge);
                    _vertexPart.Add(part);
                }
            }

            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                int a = index[triangles[i]], b = index[triangles[i + 1]], c = index[triangles[i + 2]];
                if (a != b && b != c && a != c)
                {
                    _triangles.Add(a);
                    _triangles.Add(b);
                    _triangles.Add(c);
                }
            }
        }

        /// <summary>Call once after the last part.</summary>
        public void Complete()
        {
            FindEdges();
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            for (int i = 0; i < _vertices.Count; i++)
            {
                Vector3 v = Vertex(i, 1f);
                min = Vector3.Min(min, v);
                max = Vector3.Max(max, v);
            }

            Min = min;
            Max = max;
        }

        /// <summary>Parts share no vertices, so this also tells the part of an edge or a face.</summary>
        public DroneParts PartOf(int vertex)
        {
            return _vertexPart[vertex];
        }

        /// <param name="spread">Wings: 0 folded, 1 spread.</param>
        public Vector3 Vertex(int index, float spread)
        {
            Vector3 v = _vertices[index];
            if (_vertexHinge[index] < 0 || spread <= 0f)
            {
                return v;
            }

            Hinge hinge = _hinges[_vertexHinge[index]];
            float angle = hinge.Angle * spread * Mathf.Deg2Rad;
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            Vector3 k = hinge.Axis, p = v - hinge.Point;
            return hinge.Point + p * cos + Vector3.Cross(k, p) * sin + k * (Vector3.Dot(k, p) * (1f - cos));
        }

        private void FindEdges()
        {
            var normals = new Dictionary<Vector2Int, List<Vector3>>();
            for (int i = 0; i < _triangles.Count; i += 3)
            {
                Vector3 a = _vertices[_triangles[i]], b = _vertices[_triangles[i + 1]], c = _vertices[_triangles[i + 2]];
                Vector3 normal = Vector3.Cross(b - a, c - a);
                normal /= Mathf.Max(normal.magnitude, 1e-9f);
                for (int side = 0; side < 3; side++)
                {
                    int p = _triangles[i + side], q = _triangles[i + (side + 1) % 3];
                    var edge = new Vector2Int(Mathf.Min(p, q), Mathf.Max(p, q));
                    if (!normals.TryGetValue(edge, out List<Vector3> faces))
                    {
                        normals[edge] = faces = new List<Vector3>();
                    }

                    faces.Add(normal);
                }
            }

            foreach (KeyValuePair<Vector2Int, List<Vector3>> edge in normals)
            {
                if (edge.Value.Count < 2 || Vector3.Dot(edge.Value[0], edge.Value[1]) < FlatCosine)
                {
                    _edges.Add(edge.Key);
                }
            }
        }
    }
}
