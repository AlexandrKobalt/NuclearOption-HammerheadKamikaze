using System.Collections.Generic;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed.Model
{
    /// <summary>
    /// Finds the glow of lights on ships and towers in a model: large quads crossing in one point in all three
    /// directions. Drawn solid, they are stars larger than the mast they sit on.
    /// </summary>
    internal static class GlowFilter
    {
        // Across, metres: small parts of a model may cross like this too.
        private const float SmallestGlow = 1.5f;
        // How far apart the middles of crossing quads may be.
        private const float Tolerance = 0.1f;
        // A little more than the tolerance, so that rounding never puts two such middles further apart than one cell.
        private const float CellSize = Tolerance * 1.01f;

        /// <param name="start">The first index to look at.</param>
        public static void Remove(List<Vector3> vertices, List<int> triangles, int start)
        {
            var at = new List<int>();
            var middles = new List<Vector3>();
            var normals = new List<Vector3>();
            for (int i = start; i + 6 <= triangles.Count; i += 3)
            {
                if (!IsQuad(triangles, i))
                {
                    continue;
                }

                int low = LowestIndex(triangles, i);
                Vector3 across = vertices[low + 2] - vertices[low];
                if (across.magnitude >= SmallestGlow)
                {
                    at.Add(i);
                    middles.Add((vertices[low] + vertices[low + 1] + vertices[low + 2] + vertices[low + 3]) * 0.25f);
                    normals.Add(Vector3.Cross(across, vertices[low + 3] - vertices[low + 1]).normalized);
                }

                i += 3;
            }

            // The quads by the cell their middle is in: the last one of a cell, and for every quad the one before it.
            var last = new Dictionary<Vector3Int, int>();
            var previous = new int[at.Count];
            for (int i = 0; i < at.Count; i++)
            {
                Vector3Int cell = Cell(middles[i]);
                previous[i] = last.TryGetValue(cell, out int before) ? before : -1;
                last[cell] = i;
            }

            var near = new List<int>();
            var crossing = new List<Vector3>();
            int kept = start, copied = start;
            for (int i = 0; i < at.Count; i++)
            {
                FindNear(middles, i, last, previous, near);
                crossing.Clear();
                foreach (int k in near)
                {
                    crossing.Add(normals[k]);
                }

                if (InAllDirections(normals[i], crossing))
                {
                    kept = Move(triangles, copied, at[i], kept);
                    copied = at[i] + 6;
                }
            }

            kept = Move(triangles, copied, triangles.Count, kept);
            triangles.RemoveRange(kept, triangles.Count - kept);
        }

        private static Vector3Int Cell(Vector3 point)
        {
            return new Vector3Int(Mathf.FloorToInt(point.x / CellSize), Mathf.FloorToInt(point.y / CellSize), Mathf.FloorToInt(point.z / CellSize));
        }

        // The quads whose middle is where that of quad i is, itself included, in their order in the model.
        private static void FindNear(List<Vector3> middles, int i, Dictionary<Vector3Int, int> last, int[] previous, List<int> near)
        {
            near.Clear();
            Vector3Int cell = Cell(middles[i]);
            for (int n = 0; n < 27; n++)
            {
                var neighbour = new Vector3Int(cell.x + n % 3 - 1, cell.y + n / 3 % 3 - 1, cell.z + n / 9 - 1);
                for (int k = last.TryGetValue(neighbour, out int first) ? first : -1; k >= 0; k = previous[k])
                {
                    if ((middles[k] - middles[i]).sqrMagnitude < Tolerance * Tolerance)
                    {
                        near.Add(k);
                    }
                }
            }

            near.Sort();
        }

        // Moves the indices from..to down to "target" and returns the end of what is kept.
        private static int Move(List<int> triangles, int from, int to, int target)
        {
            for (int i = from; i < to; i++)
            {
                triangles[target++] = triangles[i];
            }

            return target;
        }

        private static bool InAllDirections(Vector3 normal, List<Vector3> others)
        {
            for (int i = 0; i < others.Count; i++)
            {
                Vector3 cross = Vector3.Cross(normal, others[i]);
                for (int k = i + 1; k < others.Count; k++)
                {
                    if (Mathf.Abs(Vector3.Dot(cross, others[k])) > 0.5f)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Two triangles in a row over four vertices in a row.
        private static bool IsQuad(List<int> triangles, int at)
        {
            int low = LowestIndex(triangles, at), used = 0;
            for (int i = at; i < at + 6; i++)
            {
                int offset = triangles[i] - low;
                if (offset > 3)
                {
                    return false;
                }

                used |= 1 << offset;
            }

            return used == 15;
        }

        private static int LowestIndex(List<int> triangles, int at)
        {
            int low = triangles[at];
            for (int i = at + 1; i < at + 6; i++)
            {
                low = Mathf.Min(low, triangles[i]);
            }

            return low;
        }
    }
}
