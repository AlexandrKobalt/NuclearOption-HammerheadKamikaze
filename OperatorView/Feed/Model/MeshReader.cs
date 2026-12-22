using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace HammerheadKamikaze.OperatorView.Feed.Model
{
    /// <summary>
    /// The geometry of one of the game's meshes. The meshes have no copy in main memory (<c>Mesh.isReadable</c> is false),
    /// but their GPU buffers can be read back. Creating a reader copies the buffers and needs the main thread; the rest is
    /// plain calculation and may run on any thread.
    /// </summary>
    internal sealed class MeshReader
    {
        // Of a readable mesh, otherwise null.
        private readonly Vector3[] _vertices;
        private readonly int[] _triangles;

        private readonly byte[] _vertexBytes;
        private readonly int _vertexCount;
        private readonly int _vertexStride;
        private readonly int _positionOffset;
        private readonly bool _halfPrecision;
        private readonly byte[] _indexBytes;
        private readonly int _indexStride;
        private readonly List<SubMeshDescriptor> _parts;

        public MeshReader(Mesh mesh)
        {
            if (mesh.isReadable)
            {
                _vertices = mesh.vertices;
                _triangles = mesh.triangles;
                return;
            }

            VertexAttributeFormat format = mesh.GetVertexAttributeFormat(VertexAttribute.Position);
            if (format != VertexAttributeFormat.Float32 && format != VertexAttributeFormat.Float16)
            {
                throw new NotSupportedException($"vertex format {format} of mesh '{mesh.name}'");
            }

            _halfPrecision = format == VertexAttributeFormat.Float16;
            _positionOffset = mesh.GetVertexAttributeOffset(VertexAttribute.Position);
            _vertexCount = mesh.vertexCount;
            using (GraphicsBuffer buffer = mesh.GetVertexBuffer(mesh.GetVertexAttributeStream(VertexAttribute.Position)))
            {
                _vertexStride = buffer.stride;
                _vertexBytes = Read(buffer);
            }

            using (GraphicsBuffer buffer = mesh.GetIndexBuffer())
            {
                _indexStride = buffer.stride;
                _indexBytes = Read(buffer);
            }

            _parts = new List<SubMeshDescriptor>();
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                _parts.Add(mesh.GetSubMesh(s));
            }
        }

        public Vector3[] Vertices()
        {
            if (_vertices != null)
            {
                return _vertices;
            }

            var vertices = new Vector3[_vertexCount];
            for (int i = 0; i < vertices.Length; i++)
            {
                int at = i * _vertexStride + _positionOffset;
                for (int axis = 0; axis < 3; axis++)
                {
                    vertices[i][axis] = _halfPrecision
                        ? math.f16tof32(BitConverter.ToUInt16(_vertexBytes, at + axis * 2))
                        : BitConverter.ToSingle(_vertexBytes, at + axis * 4);
                }
            }

            return vertices;
        }

        public int[] Triangles()
        {
            if (_triangles != null)
            {
                return _triangles;
            }

            var triangles = new List<int>();
            foreach (SubMeshDescriptor part in _parts)
            {
                if (part.topology != MeshTopology.Triangles)
                {
                    continue;
                }

                for (int i = part.indexStart; i < part.indexStart + part.indexCount; i++)
                {
                    triangles.Add(part.baseVertex + (_indexStride == 2 ? BitConverter.ToUInt16(_indexBytes, i * 2) : BitConverter.ToInt32(_indexBytes, i * 4)));
                }
            }

            return triangles.ToArray();
        }

        private static byte[] Read(GraphicsBuffer buffer)
        {
            var bytes = new byte[buffer.count * buffer.stride];
            buffer.GetData(bytes);
            return bytes;
        }
    }
}
