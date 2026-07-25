// Chronicles of Aetherion — "Crônicas do Reino das Sombras"
// VoxelEngine.cs — Motor voxel: gerencia chunks, blocos e mesh generation
// Criado por Lucas.dev | https://lucascorrea-portfolio.vercel.app/
// Unity 6 · URP · Android 10+

using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.World
{
    public enum BlockType : byte
    {
        Air = 0, Stone = 1, Dirt = 2, Grass = 3, Sand = 4, Gravel = 5,
        Wood = 6, Leaves = 7, Water = 8, Lava = 9, Snow = 10, Ice = 11,
        Obsidian = 12, Marble = 13, Corruption = 14, Gold = 15, Iron = 16,
        Diamond = 17, Emerald = 18, Bedrock = 19
    }

    public class VoxelEngine : MonoBehaviour
    {
        public static VoxelEngine Instance { get; private set; }

        [Header("Configuração")]
        public int ChunkSize = 16;
        public int ChunkHeight = 128;
        public int RenderDistance = 8;

        [Header("Prefabs")]
        [SerializeField] private GameObject _chunkPrefab;

        private Dictionary<Vector2Int, ChunkManager> _activeChunks = new();
        private Queue<Vector2Int> _chunkLoadQueue   = new();
        private Queue<Vector2Int> _chunkUnloadQueue = new();
        private Transform _playerTransform;
        private Vector2Int _lastPlayerChunk;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void Initialize(Transform player)
        {
            _playerTransform = player;
            _lastPlayerChunk = GetChunkCoord(player.position);
            LoadChunksAround(_lastPlayerChunk);
        }

        private void Update()
        {
            if (_playerTransform == null) return;
            var currentChunk = GetChunkCoord(_playerTransform.position);
            if (currentChunk != _lastPlayerChunk)
            {
                _lastPlayerChunk = currentChunk;
                LoadChunksAround(currentChunk);
                UnloadDistantChunks(currentChunk);
            }
            ProcessQueues();
        }

        private void LoadChunksAround(Vector2Int center)
        {
            for (int x = -RenderDistance; x <= RenderDistance; x++)
            for (int z = -RenderDistance; z <= RenderDistance; z++)
            {
                var coord = new Vector2Int(center.x + x, center.y + z);
                if (!_activeChunks.ContainsKey(coord))
                    _chunkLoadQueue.Enqueue(coord);
            }
        }

        private void UnloadDistantChunks(Vector2Int center)
        {
            var toUnload = new List<Vector2Int>();
            foreach (var kv in _activeChunks)
            {
                int dist = Mathf.Max(Mathf.Abs(kv.Key.x - center.x), Mathf.Abs(kv.Key.y - center.y));
                if (dist > RenderDistance + 2) toUnload.Add(kv.Key);
            }
            foreach (var coord in toUnload) _chunkUnloadQueue.Enqueue(coord);
        }

        private void ProcessQueues()
        {
            int processed = 0;
            while (_chunkLoadQueue.Count > 0 && processed < 2)
            {
                var coord = _chunkLoadQueue.Dequeue();
                if (!_activeChunks.ContainsKey(coord)) SpawnChunk(coord);
                processed++;
            }
            while (_chunkUnloadQueue.Count > 0 && processed < 4)
            {
                var coord = _chunkUnloadQueue.Dequeue();
                if (_activeChunks.TryGetValue(coord, out var chunk))
                {
                    _activeChunks.Remove(coord);
                    Destroy(chunk.gameObject);
                    Core.GameEvents.Publish(Core.GameEventType.ChunkUnloaded, coord);
                }
                processed++;
            }
        }

        private void SpawnChunk(Vector2Int coord)
        {
            if (_chunkPrefab == null) return;
            var worldPos = new Vector3(coord.x * ChunkSize, 0, coord.y * ChunkSize);
            var go = Instantiate(_chunkPrefab, worldPos, Quaternion.identity, transform);
            var chunk = go.GetComponent<ChunkManager>();
            if (chunk != null)
            {
                chunk.Initialize(coord, ChunkSize, ChunkHeight);
                _activeChunks[coord] = chunk;
                Core.GameEvents.Publish(Core.GameEventType.ChunkLoaded, coord);
            }
        }

        public Vector2Int GetChunkCoord(Vector3 worldPos) =>
            new Vector2Int(
                Mathf.FloorToInt(worldPos.x / ChunkSize),
                Mathf.FloorToInt(worldPos.z / ChunkSize));

        public ChunkManager GetChunk(Vector2Int coord) =>
            _activeChunks.TryGetValue(coord, out var c) ? c : null;

        public BlockType GetBlock(Vector3 worldPos)
        {
            var coord = GetChunkCoord(worldPos);
            var chunk = GetChunk(coord);
            if (chunk == null) return BlockType.Air;
            var local = new Vector3Int(
                Mathf.FloorToInt(worldPos.x) - coord.x * ChunkSize,
                Mathf.FloorToInt(worldPos.y),
                Mathf.FloorToInt(worldPos.z) - coord.y * ChunkSize);
            return chunk.GetBlock(local);
        }

        public void SetBlock(Vector3 worldPos, BlockType type)
        {
            var coord = GetChunkCoord(worldPos);
            var chunk = GetChunk(coord);
            if (chunk == null) return;
            var local = new Vector3Int(
                Mathf.FloorToInt(worldPos.x) - coord.x * ChunkSize,
                Mathf.FloorToInt(worldPos.y),
                Mathf.FloorToInt(worldPos.z) - coord.y * ChunkSize);
            chunk.SetBlock(local, type);
        }
    }
}
