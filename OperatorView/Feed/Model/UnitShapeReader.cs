using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HammerheadKamikaze.OperatorView.Feed.Model
{
    /// <summary>
    /// Reads the <see cref="UnitShape"/> of a unit from the visible meshes of its prefab. The collision meshes, good
    /// enough for the drone, are bare boxes for most vehicles.
    /// Creating it and <see cref="ReadNext"/> need the main thread and are split into small steps; <see cref="Build"/> does
    /// the calculation and may run on any thread. See <see cref="UnitShapes"/>.
    /// </summary>
    internal sealed class UnitShapeReader
    {
        // The most detailed level below this is taken; the pictures are small and drawn by the processor.
        private const int WantedTriangles = 12000;
        private const int MaxTriangles = 80000;

        private readonly Matrix4x4 _toRoot;
        private readonly List<MeshFilter> _parts;
        // The same wheel or barrel may be on a unit many times.
        private readonly Dictionary<Mesh, MeshReader> _meshes = new Dictionary<Mesh, MeshReader>();
        private readonly List<KeyValuePair<MeshReader, Matrix4x4>> _read = new List<KeyValuePair<MeshReader, Matrix4x4>>();

        /// <summary>Picks the parts to read.</summary>
        public UnitShapeReader(UnitDefinition definition)
        {
            if (definition.unitPrefab == null)
            {
                _parts = new List<MeshFilter>();
                return;
            }

            Transform root = definition.unitPrefab.transform;
            _toRoot = root.worldToLocalMatrix;
            _parts = Parts(root);
            // Effects may sit far from the unit itself.
            float reach = Mathf.Max(definition.length, definition.width, definition.height);
            if (reach > 1f)
            {
                _parts.RemoveAll(part => root.InverseTransformPoint(part.transform.TransformPoint(part.sharedMesh.bounds.center)).magnitude > reach);
            }

            if (TriangleCount(_parts) > MaxTriangles)
            {
                _parts.Clear();
            }
        }

        /// <summary>Copies the geometry of one more part. False if there was none left.</summary>
        public bool ReadNext()
        {
            if (_read.Count == _parts.Count)
            {
                return false;
            }

            MeshFilter part = _parts[_read.Count];
            Mesh mesh = part.sharedMesh;
            if (!_meshes.TryGetValue(mesh, out MeshReader reader))
            {
                _meshes[mesh] = reader = new MeshReader(mesh);
            }

            _read.Add(new KeyValuePair<MeshReader, Matrix4x4>(reader, _toRoot * part.transform.localToWorldMatrix));
            return true;
        }

        /// <summary>The shape made of the parts read, null if there is nothing to draw.</summary>
        public UnitShape Build()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (KeyValuePair<MeshReader, Matrix4x4> part in _read)
            {
                int first = vertices.Count, firstIndex = triangles.Count;
                foreach (Vector3 v in part.Key.Vertices())
                {
                    vertices.Add(part.Value.MultiplyPoint3x4(v));
                }

                foreach (int index in part.Key.Triangles())
                {
                    triangles.Add(first + index);
                }

                GlowFilter.Remove(vertices, triangles, firstIndex);
            }

            return triangles.Count == 0 ? null : new UnitShape(vertices.ToArray(), triangles.ToArray());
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
                    SubMeshDescriptor mesh = part.sharedMesh.GetSubMesh(s);
                    count += mesh.topology == MeshTopology.Triangles ? mesh.indexCount / 3 : 0;
                }
            }

            return count;
        }
    }
}
