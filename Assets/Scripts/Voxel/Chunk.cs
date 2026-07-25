using System;
using UnityEngine;
using Aetherion.Core;

namespace Aetherion.Voxel
{
    /// <summary>
    /// Represents a 16x256x16 column of voxels.
    /// Stores block states in a flat array for cache efficiency.
    /// Manages its own MeshFilter/MeshRenderer/MeshCollider.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    [RequireComponent(typeof(MeshCollider))]
    public class Chunk : MonoBehaviour
    {
        // ─── Constants ────────────────────────────────────────────────────────
        public const int WIDTH  = 16;
        public const int HEIGHT = 256;
        public const int DEPTH  = 16;
        public const int VOLUME = WIDTH * HEIGHT * DEPTH;

        // ─── State ────────────────────────────────────────────────────────────
        public Vector2Int ChunkCoord { get; private set; }
        public bool       IsDirty    { get; set; }
        public bool       IsGenerated { get; private set; }
        public bool       IsMeshBuilt { get; private set; }

        // ─── Block Storage ────────────────────────────────────────────────────
        private BlockState[] _blocks = new BlockState[VOLUME];

        // ─── Light Storage (0-15 per voxel) ──────────────────────────────────
        private byte[] _lightMap = new byte[VOLUME];

        // ─── Components ───────────────────────────────────────────────────────
        private MeshFilter   _meshFilter;
        private MeshRenderer _meshRenderer;
        private MeshCollider _meshCollider;
        private Mesh         _mesh;

        // ─── Neighbours (for seamless meshing) ───────────────────────────────
        public Chunk North, South, East, West;

        // ─── Init ─────────────────────────────────────────────────────────────
        public void Initialize(Vector2Int coord, Material blockMaterial)
        {
            ChunkCoord = coord;
            transform.position = new Vector3(coord.x * WIDTH, 0, coord.y * DEPTH);
            transform.name = $"Chunk_{coord.x}_{coord.y}";

            _meshFilter   = GetComponent<MeshFilter>();
            _meshRenderer = GetComponent<MeshRenderer>();
            _meshCollider = GetComponent<MeshCollider>();

            _meshRenderer.material = blockMaterial;
            _meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            _meshRenderer.receiveShadows = true;

            _mesh = new Mesh { name = $"ChunkMesh_{coord.x}_{coord.y}" };
            _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            _meshFilter.mesh = _mesh;

            Array.Clear(_blocks, 0, VOLUME);
            Array.Clear(_lightMap, 0, VOLUME);
        }

        // ─── Block Access ─────────────────────────────────────────────────────
        public static int Index(int x, int y, int z)
            => x + WIDTH * (y + HEIGHT * z);

        public BlockState GetBlock(int x, int y, int z)
        {
            if (!InBounds(x, y, z)) return BlockState.Air;
            return _blocks[Index(x, y, z)];
        }

        public void SetBlock(int x, int y, int z, BlockState state)
        {
            if (!InBounds(x, y, z)) return;
            _blocks[Index(x, y, z)] = state;
            IsDirty = true;
        }

        public void SetBlock(int x, int y, int z, int blockId, byte meta = 0)
            => SetBlock(x, y, z, new BlockState(blockId, meta));

        public BlockState GetBlockUnchecked(int x, int y, int z)
            => _blocks[Index(x, y, z)];

        // ─── Light ────────────────────────────────────────────────────────────
        public byte GetLight(int x, int y, int z)
        {
            if (!InBounds(x, y, z)) return 15;
            return _lightMap[Index(x, y, z)];
        }

        public void SetLight(int x, int y, int z, byte level)
        {
            if (!InBounds(x, y, z)) return;
            _lightMap[Index(x, y, z)] = level;
        }

        // ─── Bounds ───────────────────────────────────────────────────────────
        public static bool InBounds(int x, int y, int z)
            => x >= 0 && x < WIDTH && y >= 0 && y < HEIGHT && z >= 0 && z < DEPTH;

        // ─── Mesh ─────────────────────────────────────────────────────────────
        public void ApplyMesh(ChunkMeshData meshData)
        {
            _mesh.Clear();
            _mesh.SetVertices(meshData.Vertices);
            _mesh.SetTriangles(meshData.Triangles, 0);
            _mesh.SetUVs(0, meshData.UVs);
            _mesh.SetColors(meshData.Colors);
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            _mesh.Optimize();

            _meshCollider.sharedMesh = null;
            _meshCollider.sharedMesh = _mesh;

            IsMeshBuilt = true;
            IsDirty     = false;
        }

        public void MarkGenerated() => IsGenerated = true;

        // ─── Serialization ────────────────────────────────────────────────────
        public BlockState[] GetBlocksRaw() => _blocks;

        public void SetBlocksRaw(BlockState[] blocks)
        {
            if (blocks.Length != VOLUME)
                throw new ArgumentException($"Block array must be {VOLUME} elements.");
            Array.Copy(blocks, _blocks, VOLUME);
            IsDirty = true;
        }

        // ─── Cleanup ──────────────────────────────────────────────────────────
        private void OnDestroy()
        {
            if (_mesh != null)
                Destroy(_mesh);
        }

        // ─── Gizmos ───────────────────────────────────────────────────────────
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(
                transform.position + new Vector3(WIDTH / 2f, HEIGHT / 2f, DEPTH / 2f),
                new Vector3(WIDTH, HEIGHT, DEPTH));
        }
    }

    /// <summary>
    /// Mesh data built on a background thread, then applied to the Chunk on the main thread.
    /// </summary>
    public class ChunkMeshData
    {
        public System.Collections.Generic.List<Vector3> Vertices  = new();
        public System.Collections.Generic.List<int>     Triangles = new();
        public System.Collections.Generic.List<Vector2> UVs       = new();
        public System.Collections.Generic.List<Color>   Colors    = new();

        public void Clear()
        {
            Vertices.Clear();
            Triangles.Clear();
            UVs.Clear();
            Colors.Clear();
        }

        public bool IsEmpty => Vertices.Count == 0;
    }
}
