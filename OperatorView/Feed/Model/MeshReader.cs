using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HammerheadKamikaze.OperatorView.Feed.Model
{
    /// <summary>Reads the geometry of the game's meshes.</summary>
    internal static class MeshReader
    {
        // The game's meshes have no copy in main memory (Mesh.isReadable is false), but their GPU buffers can be read back.
        public static Vector3[] Vertices(Mesh mesh)
        {
            if (mesh.isReadable)
            {
                return mesh.vertices;
            }

            VertexAttributeFormat format = mesh.GetVertexAttributeFormat(VertexAttribute.Position);
            if (format != VertexAttributeFormat.Float32 && format != VertexAttributeFormat.Float16)
            {
                throw new NotSupportedException($"vertex format {format} of mesh '{mesh.name}'");
            }

            int offset = mesh.GetVertexAttributeOffset(VertexAttribute.Position);
            using (GraphicsBuffer buffer = mesh.GetVertexBuffer(mesh.GetVertexAttributeStream(VertexAttribute.Position)))
            {
                var bytes = new byte[buffer.count * buffer.stride];
                buffer.GetData(bytes);
                var vertices = new Vector3[mesh.vertexCount];
                for (int i = 0; i < vertices.Length; i++)
                {
                    int at = i * buffer.stride + offset;
                    for (int axis = 0; axis < 3; axis++)
                    {
                        vertices[i][axis] = format == VertexAttributeFormat.Float32
                            ? BitConverter.ToSingle(bytes, at + axis * 4)
                            : Mathf.HalfToFloat(BitConverter.ToUInt16(bytes, at + axis * 2));
                    }
                }

                return vertices;
            }
        }

        public static int[] Triangles(Mesh mesh)
        {
            if (mesh.isReadable)
            {
                return mesh.triangles;
            }

            using (GraphicsBuffer buffer = mesh.GetIndexBuffer())
            {
                var bytes = new byte[buffer.count * buffer.stride];
                buffer.GetData(bytes);
                var triangles = new List<int>();
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    SubMeshDescriptor part = mesh.GetSubMesh(s);
                    if (part.topology != MeshTopology.Triangles)
                    {
                        continue;
                    }

                    for (int i = part.indexStart; i < part.indexStart + part.indexCount; i++)
                    {
                        triangles.Add(part.baseVertex + (buffer.stride == 2 ? BitConverter.ToUInt16(bytes, i * 2) : BitConverter.ToInt32(bytes, i * 4)));
                    }
                }

                return triangles.ToArray();
            }
        }
    }
}
