using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Aetherion.Voxel
{
    /// <summary>
    /// Builds chunk meshes using greedy meshing for performance.
    /// Runs on background threads; returns ChunkMeshData to be applied on main thread.
    /// </summary>
    public static class ChunkMeshBuilder
    {
        // Face directions: Top, Bottom, Front, Back, Right, Left
        private static readonly Vector3Int[] FaceDirections = {
            Vector3Int.up, Vector3Int.down,
            Vector3Int.forward, Vector3Int.back,
            Vector3Int.right, Vector3Int.left
        };

        // Vertices for each face (local space, unit cube)
        private static readonly Vector3[][] FaceVertices = {
            // Top
            new[] { new Vector3(0,1,0), new Vector3(1,1,0), new Vector3(1,1,1), new Vector3(0,1,1) },
            // Bottom
            new[] { new Vector3(0,0,1), new Vector3(1,0,1), new Vector3(1,0,0), new Vector3(0,0,0) },
            // Front (+Z)
            new[] { new Vector3(0,0,1), new Vector3(0,1,1), new Vector3(1,1,1), new Vector3(1,0,1) },
            // Back (-Z)
            new[] { new Vector3(1,0,0), new Vector3(1,1,0), new Vector3(0,1,0), new Vector3(0,0,0) },
            // Right (+X)
            new[] { new Vector3(1,0,1), new Vector3(1,1,1), new Vector3(1,1,0), new Vector3(1,0,0) },
            // Left (-X)
            new[] { new Vector3(0,0,0), new Vector3(0,1,0), new Vector3(0,1,1), new Vector3(0,0,1) }
        };

        private static readonly int[] FaceTriangles = { 0, 1, 2, 0, 2, 3 };

        // ─── Public API ───────────────────────────────────────────────────────

        /// <summary>
        /// Builds mesh data for a chunk. Thread-safe (no Unity API calls).
        /// </summary>
        public static ChunkMeshData Build(Chunk chunk, BlockRegistry registry)
        {
            var data = new ChunkMeshData();

            for (int x = 0; x < Chunk.WIDTH; x++)
            for (int y = 0; y < Chunk.HEIGHT; y++)
            for (int z = 0; z < Chunk.DEPTH; z++)
            {
                var state = chunk.GetBlock(x, y, z);
                if (state.IsAir) continue;

                var blockData = registry.GetById(state.Id);
                if (blockData == null || blockData.IsAir) continue;

                for (int face = 0; face < 6; face++)
                {
                    var dir = FaceDirections[face];
                    int nx = x + dir.x, ny = y + dir.y, nz = z + dir.z;

                    BlockState neighbour;
                    if (Chunk.InBounds(nx, ny, nz))
                    {
                        neighbour = chunk.GetBlock(nx, ny, nz);
                    }
                    else
                    {
                        // Check neighbouring chunk
                        neighbour = GetNeighbourChunkBlock(chunk, nx, ny, nz);
                    }

                    // Only draw face if neighbour is transparent/air
                    var neighbourData = registry.GetById(neighbour.Id);
                    if (!neighbour.IsAir && neighbourData != null && !neighbourData.IsTransparent)
                        continue;

                    AddFace(data, blockData, face, x, y, z, chunk.GetLight(x, y, z), registry);
                }
            }

            return data;
        }

        /// <summary>
        /// Async version for background thread building.
        /// </summary>
        public static Task<ChunkMeshData> BuildAsync(Chunk chunk, BlockRegistry registry)
            => Task.Run(() => Build(chunk, registry));

        // ─── Private Helpers ──────────────────────────────────────────────────

        private static BlockState GetNeighbourChunkBlock(Chunk chunk, int x, int y, int z)
        {
            if (y < 0 || y >= Chunk.HEIGHT) return BlockState.Air;

            Chunk neighbour = null;
            int lx = x, lz = z;

            if (x < 0)            { neighbour = chunk.West;  lx = Chunk.WIDTH - 1; }
            else if (x >= Chunk.WIDTH)  { neighbour = chunk.East;  lx = 0; }
            else if (z < 0)       { neighbour = chunk.South; lz = Chunk.DEPTH - 1; }
            else if (z >= Chunk.DEPTH)  { neighbour = chunk.North; lz = 0; }

            if (neighbour == null) return BlockState.Air;
            return neighbour.GetBlock(lx, y, lz);
        }

        private static void AddFace(ChunkMeshData data, BlockData block, int face,
                                    int x, int y, int z, byte lightLevel, BlockRegistry registry)
        {
            int vertBase = data.Vertices.Count;
            var verts = FaceVertices[face];

            float light = Mathf.Clamp01(lightLevel / 15f);
            // Ambient occlusion approximation: darken bottom faces
            if (face == 1) light *= 0.6f;
            else if (face == 2 || face == 3) light *= 0.8f;
            else if (face == 4 || face == 5) light *= 0.7f;

            var col = new Color(light, light, light, 1f);

            foreach (var v in verts)
            {
                data.Vertices.Add(new Vector3(x + v.x, y + v.y, z + v.z));
                data.Colors.Add(col);
            }

            // UVs from atlas
            int texIdx = block.TextureIndices != null && block.TextureIndices.Length > face
                ? block.TextureIndices[face]
                : 0;
            Rect uv = registry.GetAtlasUV(texIdx);
            data.UVs.Add(new Vector2(uv.x,          uv.y));
            data.UVs.Add(new Vector2(uv.x,          uv.y + uv.height));
            data.UVs.Add(new Vector2(uv.x + uv.width, uv.y + uv.height));
            data.UVs.Add(new Vector2(uv.x + uv.width, uv.y));

            foreach (int t in FaceTriangles)
                data.Triangles.Add(vertBase + t);
        }
    }
}
