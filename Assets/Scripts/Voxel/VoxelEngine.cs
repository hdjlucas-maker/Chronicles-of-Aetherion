using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Aetherion.Core;

namespace Aetherion.Voxel
{
    /// <summary>
    /// Central voxel engine. Manages chunk lifecycle, streaming, and mesh updates.
    /// Streams chunks around the player in a configurable radius.
    /// </summary>
    public class VoxelEngine : AetherionSystem<VoxelEngine>
    {
        // ─── Settings ─────────────────────────────────────────────────────────
        [Header("Chunk Settings")]
        [SerializeField] private int   _renderDistance  = 8;   // chunks
        [SerializeField] private int   _loadDistance    = 10;
        [SerializeField] private int   _unloadDistance  = 12;
        [SerializeField] private int   _chunksPerFrame  = 2;   // mesh builds per frame

        [Header("References")]
        [SerializeField] private Material _blockMaterial;
        [SerializeField] private GameObject _chunkPrefab;

        // ─── State ────────────────────────────────────────────────────────────
        private readonly Dictionary<Vector2Int, Chunk> _chunks = new();
        private readonly Queue<Vector2Int>  _generateQueue = new();
        private readonly Queue<Vector2Int>  _meshQueue     = new();
        private readonly HashSet<Vector2Int> _pendingGen   = new();
        private readonly HashSet<Vector2Int> _pendingMesh  = new();

        private BlockRegistry _registry;
        private World.WorldGenerator _worldGen;
        private Transform _playerTransform;
        private Vector2Int _lastPlayerChunk = new Vector2Int(int.MaxValue, 0);

        // ─── Init ─────────────────────────────────────────────────────────────
        protected override void Awake()
        {
            base.Awake();
            _registry = ServiceLocator.Get<BlockRegistry>();
            _worldGen  = ServiceLocator.Get<World.WorldGenerator>();
        }

        private void Start()
        {
            StartCoroutine(ChunkStreamingLoop());
            StartCoroutine(MeshBuildLoop());
        }

        public void SetPlayerTransform(Transform player)
        {
            _playerTransform = player;
        }

        // ─── Streaming ────────────────────────────────────────────────────────
        private IEnumerator ChunkStreamingLoop()
        {
            while (true)
            {
                if (_playerTransform != null)
                {
                    var playerChunk = WorldToChunkCoord(_playerTransform.position);
                    if (playerChunk != _lastPlayerChunk)
                    {
                        _lastPlayerChunk = playerChunk;
                        UpdateChunkVisibility(playerChunk);
                        UnloadDistantChunks(playerChunk);
                    }
                }
                yield return new WaitForSeconds(0.25f);
            }
        }

        private void UpdateChunkVisibility(Vector2Int center)
        {
            for (int dx = -_loadDistance; dx <= _loadDistance; dx++)
            for (int dz = -_loadDistance; dz <= _loadDistance; dz++)
            {
                var coord = new Vector2Int(center.x + dx, center.y + dz);
                if (!_chunks.ContainsKey(coord) && !_pendingGen.Contains(coord))
                {
                    _generateQueue.Enqueue(coord);
                    _pendingGen.Add(coord);
                }
            }
        }

        private void UnloadDistantChunks(Vector2Int center)
        {
            var toRemove = new List<Vector2Int>();
            foreach (var kv in _chunks)
            {
                int dist = Mathf.Max(Mathf.Abs(kv.Key.x - center.x),
                                     Mathf.Abs(kv.Key.y - center.y));
                if (dist > _unloadDistance)
                    toRemove.Add(kv.Key);
            }
            foreach (var coord in toRemove)
                UnloadChunk(coord);
        }

        // ─── Generation ───────────────────────────────────────────────────────
        private IEnumerator MeshBuildLoop()
        {
            while (true)
            {
                // Process generation queue
                int genCount = 0;
                while (_generateQueue.Count > 0 && genCount < _chunksPerFrame)
                {
                    var coord = _generateQueue.Dequeue();
                    _pendingGen.Remove(coord);
                    yield return StartCoroutine(GenerateChunkAsync(coord));
                    genCount++;
                }

                // Process mesh queue
                int meshCount = 0;
                while (_meshQueue.Count > 0 && meshCount < _chunksPerFrame)
                {
                    var coord = _meshQueue.Dequeue();
                    _pendingMesh.Remove(coord);
                    if (_chunks.TryGetValue(coord, out var chunk) && chunk.IsDirty)
                        yield return StartCoroutine(BuildMeshAsync(chunk));
                    meshCount++;
                }

                yield return null;
            }
        }

        private IEnumerator GenerateChunkAsync(Vector2Int coord)
        {
            // Create chunk GO
            var go = Instantiate(_chunkPrefab, transform);
            var chunk = go.GetComponent<Chunk>();
            chunk.Initialize(coord, _blockMaterial);
            _chunks[coord] = chunk;

            // Link neighbours
            LinkNeighbours(chunk, coord);

            // Generate terrain on background thread
            var task = Task.Run(() => _worldGen.GenerateChunk(chunk, coord));
            yield return new WaitUntil(() => task.IsCompleted);

            if (task.IsFaulted)
            {
                Debug.LogError($"[VoxelEngine] Chunk gen failed {coord}: {task.Exception}");
                yield break;
            }

            chunk.MarkGenerated();

            // Queue mesh build
            if (!_pendingMesh.Contains(coord))
            {
                _meshQueue.Enqueue(coord);
                _pendingMesh.Add(coord);
            }
        }

        private IEnumerator BuildMeshAsync(Chunk chunk)
        {
            var task = ChunkMeshBuilder.BuildAsync(chunk, _registry);
            yield return new WaitUntil(() => task.IsCompleted);

            if (task.IsFaulted)
            {
                Debug.LogError($"[VoxelEngine] Mesh build failed: {task.Exception}");
                yield break;
            }

            chunk.ApplyMesh(task.Result);
        }

        private void LinkNeighbours(Chunk chunk, Vector2Int coord)
        {
            if (_chunks.TryGetValue(coord + Vector2Int.up,    out var n)) { chunk.North = n; n.South = chunk; }
            if (_chunks.TryGetValue(coord + Vector2Int.down,  out var s)) { chunk.South = s; s.North = chunk; }
            if (_chunks.TryGetValue(coord + Vector2Int.right, out var e)) { chunk.East  = e; e.West  = chunk; }
            if (_chunks.TryGetValue(coord + Vector2Int.left,  out var w)) { chunk.West  = w; w.East  = chunk; }
        }

        private void UnloadChunk(Vector2Int coord)
        {
            if (!_chunks.TryGetValue(coord, out var chunk)) return;

            // Save chunk data before unloading
            ServiceLocator.Get<Save.SaveSystem>()?.SaveChunk(coord, chunk);

            // Unlink neighbours
            if (chunk.North != null) chunk.North.South = null;
            if (chunk.South != null) chunk.South.North = null;
            if (chunk.East  != null) chunk.East.West   = null;
            if (chunk.West  != null) chunk.West.East   = null;

            Destroy(chunk.gameObject);
            _chunks.Remove(coord);
        }

        // ─── Block Manipulation ───────────────────────────────────────────────
        public bool SetBlock(Vector3 worldPos, int blockId, byte meta = 0)
        {
            var (chunk, local) = WorldToLocal(worldPos);
            if (chunk == null) return false;

            chunk.SetBlock(local.x, local.y, local.z, blockId, meta);
            QueueMeshRebuild(WorldToChunkCoord(worldPos));

            // Rebuild neighbour chunks if on border
            RebuildBorderNeighbours(chunk, local);

            GameEvents.Publish(new BlockPlacedEvent
            {
                Position = Vector3Int.FloorToInt(worldPos),
                BlockId  = blockId
            });
            return true;
        }

        public bool BreakBlock(Vector3 worldPos, out BlockState broken)
        {
            var (chunk, local) = WorldToLocal(worldPos);
            broken = BlockState.Air;
            if (chunk == null) return false;

            broken = chunk.GetBlock(local.x, local.y, local.z);
            if (broken.IsAir) return false;

            chunk.SetBlock(local.x, local.y, local.z, BlockState.Air);
            QueueMeshRebuild(WorldToChunkCoord(worldPos));
            RebuildBorderNeighbours(chunk, local);

            GameEvents.Publish(new BlockBrokenEvent
            {
                Position = Vector3Int.FloorToInt(worldPos),
                BlockId  = broken.Id
            });
            return true;
        }

        public BlockState GetBlock(Vector3 worldPos)
        {
            var (chunk, local) = WorldToLocal(worldPos);
            return chunk?.GetBlock(local.x, local.y, local.z) ?? BlockState.Air;
        }

        private void QueueMeshRebuild(Vector2Int coord)
        {
            if (_chunks.TryGetValue(coord, out var chunk))
                chunk.IsDirty = true;

            if (!_pendingMesh.Contains(coord))
            {
                _meshQueue.Enqueue(coord);
                _pendingMesh.Add(coord);
            }
        }

        private void RebuildBorderNeighbours(Chunk chunk, Vector3Int local)
        {
            if (local.x == 0 && chunk.West  != null) QueueMeshRebuild(chunk.West.ChunkCoord);
            if (local.x == Chunk.WIDTH  - 1 && chunk.East  != null) QueueMeshRebuild(chunk.East.ChunkCoord);
            if (local.z == 0 && chunk.South != null) QueueMeshRebuild(chunk.South.ChunkCoord);
            if (local.z == Chunk.DEPTH  - 1 && chunk.North != null) QueueMeshRebuild(chunk.North.ChunkCoord);
        }

        // ─── Coordinate Helpers ───────────────────────────────────────────────
        public static Vector2Int WorldToChunkCoord(Vector3 worldPos)
            => new Vector2Int(
                Mathf.FloorToInt(worldPos.x / Chunk.WIDTH),
                Mathf.FloorToInt(worldPos.z / Chunk.DEPTH));

        public (Chunk chunk, Vector3Int local) WorldToLocal(Vector3 worldPos)
        {
            var coord = WorldToChunkCoord(worldPos);
            if (!_chunks.TryGetValue(coord, out var chunk)) return (null, default);

            int lx = Mathf.FloorToInt(worldPos.x) - coord.x * Chunk.WIDTH;
            int ly = Mathf.FloorToInt(worldPos.y);
            int lz = Mathf.FloorToInt(worldPos.z) - coord.y * Chunk.DEPTH;
            return (chunk, new Vector3Int(lx, ly, lz));
        }

        public Chunk GetChunk(Vector2Int coord)
            => _chunks.TryGetValue(coord, out var c) ? c : null;

        public int LoadedChunkCount => _chunks.Count;
    }
}
