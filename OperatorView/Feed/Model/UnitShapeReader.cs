using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HammerheadKamikaze.OperatorView.Feed.Model
{
    /// <summary>
    /// Reads the <see cref="UnitShape"/> of a unit from the visible meshes of its prefab. The collision meshes, good
    /// enough for the drone, are bare boxes for most vehicles.
    /// </summary>
    internal static class UnitShapeReader
    {
        // The most detailed level below this is taken; the pictures are small and drawn by the processor.
        private const int WantedTriangles = 12000;
        private const int MaxTriangles = 80000;
        // Across, metres: small parts of a model may cross like this too.
        private const float SmallestGlow = 1.5f;
        private const float GlowTolerance = 0.1f;

        private static readonly Dictionary<UnitDefinition, UnitShape> Cache = new Dictionary<UnitDefinition, UnitShape>();

        /// <summary>The shape of this type of unit, null if it cannot be read.</summary>
        public static UnitShape For(UnitDefinition definition)
        {
            if (Cache.TryGetValue(definition, out UnitShape shape))
            {
                return shape;
            }

            try
            {
                shape = definition.unitPrefab != null ? Read(definition) : null;
                Plugin.Log.LogDebug(shape == null
                    ? $"Sortie report: '{definition.jsonKey}' has no usable model."
                    : $"Sortie report: '{definition.jsonKey}' read, {shape.Triangles.Length / 3} triangles, size {shape.Max - shape.Min}.");
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Sortie report: could not read the model of '{definition.jsonKey}': {ex}");
            }

            Cache[definition] = shape;
            return shape;
        }

        private static UnitShape Read(UnitDefinition definition)
        {
            Transform root = definition.unitPrefab.transform;
            List<MeshFilter> parts = Parts(root);
            // Effects may sit far from the unit itself.
            float reach = Mathf.Max(definition.length, definition.width, definition.height);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (MeshFilter part in parts)
            {
                Mesh mesh = part.sharedMesh;
                if (reach > 1f && root.InverseTransformPoint(part.transform.TransformPoint(mesh.bounds.center)).magnitude > reach)
                {
                    continue;
                }

                int first = vertices.Count, firstIndex = triangles.Count;
                foreach (Vector3 v in MeshReader.Vertices(mesh))
                {
                    vertices.Add(root.InverseTransformPoint(part.transform.TransformPoint(v)));
                }

                foreach (int index in MeshReader.Triangles(mesh))
                {
                    triangles.Add(first + index);
                }

                RemoveGlow(vertices, triangles, firstIndex);
            }

            return triangles.Count == 0 || triangles.Count / 3 > MaxTriangles ? null : new UnitShape(vertices.ToArray(), triangles.ToArray());
        }

        /// <summary>
        /// Drops the glow of lights on ships and towers: large quads crossing in one point in all three directions. Drawn
        /// solid, they are stars larger than the mast they sit on.
        /// </summary>
        /// <param name="start">The first index to look at.</param>
        internal static void RemoveGlow(List<Vector3> vertices, List<int> triangles, int start)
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

            var crossing = new List<Vector3>();
            for (int i = at.Count - 1; i >= 0; i--)
            {
                crossing.Clear();
                for (int k = 0; k < at.Count; k++)
                {
                    if ((middles[k] - middles[i]).sqrMagnitude < GlowTolerance * GlowTolerance)
                    {
                        crossing.Add(normals[k]);
                    }
                }

                if (InAllDirections(normals[i], crossing))
                {
                    triangles.RemoveRange(at[i], 6);
                }
            }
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

        private static List<MeshFilter> Parts(Transform root)
        {
            LODGroup[] groups = root.GetComponentsInChildren<LODGroup>(true);
            var grouped = new HashSet<Renderer>();
            int levels = 1;
            foreach (LODGroup group in groups)
            {
                LOD[] lods = group.GetLODs();
                levels = Mathf.Max(levels, lods.Length);
                foreach (LOD lod in lods)
                {
                    grouped.UnionWith(lod.renderers);
                }
            }

            var parts = new List<MeshFilter>();
            for (int level = 0; level < levels; level++)
            {
                parts.Clear();
                foreach (LODGroup group in groups)
                {
                    LOD[] lods = group.GetLODs();
                    if (lods.Length > 0)
                    {
                        foreach (Renderer renderer in lods[Mathf.Min(level, lods.Length - 1)].renderers)
                        {
                            Add(parts, renderer, root);
                        }
                    }
                }

                foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!grouped.Contains(renderer))
                    {
                        Add(parts, renderer, root);
                    }
                }

                if (TriangleCount(parts) <= WantedTriangles)
                {
                    break;
                }
            }

            return parts;
        }

        private static void Add(List<MeshFilter> parts, Renderer renderer, Transform root)
        {
            if (renderer == null || !renderer.enabled || renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly
                || !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null || !Shown(filter.transform, root))
            {
                return;
            }

            // Unity's own primitives of these kinds are lights and effects, and blocks that hide emplacements and shelters.
            string mesh = filter.sharedMesh.name;
            bool block = mesh == "Cube" && filter.sharedMesh.vertexCount == 24;
            if (mesh != "Sphere" && mesh != "Quad" && mesh != "Plane" && !block)
            {
                parts.Add(filter);
            }
        }

        // Switched off parts are wrecks, chocks and the like.
        private static bool Shown(Transform part, Transform root)
        {
            for (; part != null && part != root; part = part.parent)
            {
                if (!part.gameObject.activeSelf || part.name.IndexOf("destroyed", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return false;
                }
            }

            return true;
        }

        private static long TriangleCount(List<MeshFilter> parts)
        {
            long count = 0;
            foreach (MeshFilter part in parts)
            {
                for (int s = 0; s < part.sharedMesh.subMeshCount; s++)
                {
                    count += part.sharedMesh.GetSubMesh(s).indexCount / 3;
                }
            }

            return count;
        }
    }
}
