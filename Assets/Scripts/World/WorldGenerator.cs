using System.Collections.Generic;
using UnityEngine;
using Aetherion.Core;
using Aetherion.Voxel;

namespace Aetherion.World
{
    /// <summary>
    /// Procedural world generator. Runs on background threads.
    /// Generates terrain, caves, ores, structures, and decorations per chunk.
    /// </summary>
    public class WorldGenerator : AetherionSystem<WorldGenerator>
    {
        [Header("World Settings")]
        [SerializeField] private int   _worldSeed    = 12345;
        [SerializeField] private int   _seaLevel     = 64;
        [SerializeField] private int   _minHeight    = 4;
        [SerializeField] private int   _maxHeight    = 220;
        [SerializeField] private float _caveThreshold = 0.52f;

        private BiomeManager    _biomeManager;
        private BlockRegistry   _blockRegistry;
        private StructureGenerator _structureGen;

        // Block IDs (resolved from registry at init)
        private int _airId, _stoneId, _dirtId, _grassId, _sandId, _waterBlockId;
        private int _bedrockId, _gravelId, _coalId, _ironId, _goldId, _diamondId;
        private int _aetheriteId, _obsidianId, _lavaId;

        protected override void Awake()
        {
            base.Awake();
        }

        private void Start()
        {
            _biomeManager  = ServiceLocator.Get<BiomeManager>();
            _blockRegistry = ServiceLocator.Get<BlockRegistry>();
            _structureGen  = ServiceLocator.Get<StructureGenerator>();

            ResolveBlockIds();
            _biomeManager.SetSeed(_worldSeed);
        }

        public void SetSeed(int seed)
        {
            _worldSeed = seed;
            _biomeManager?.SetSeed(seed);
        }

        private void ResolveBlockIds()
        {
            _airId       = 0;
            _stoneId     = _blockRegistry.GetByName("Stone").Id;
            _dirtId      = _blockRegistry.GetByName("Dirt").Id;
            _grassId     = _blockRegistry.GetByName("Grass").Id;
            _sandId      = _blockRegistry.GetByName("Sand").Id;
            _waterBlockId = _blockRegistry.GetByName("Water").Id;
            _bedrockId   = _blockRegistry.GetByName("Bedrock").Id;
            _gravelId    = _blockRegistry.GetByName("Gravel").Id;
            _coalId      = _blockRegistry.GetByName("CoalOre").Id;
            _ironId      = _blockRegistry.GetByName("IronOre").Id;
            _goldId      = _blockRegistry.GetByName("GoldOre").Id;
            _diamondId   = _blockRegistry.GetByName("DiamondOre").Id;
            _aetheriteId = _blockRegistry.GetByName("AetheriteOre").Id;
            _obsidianId  = _blockRegistry.GetByName("Obsidian").Id;
            _lavaId      = _blockRegistry.GetByName("Lava").Id;
        }

        // ─── Main Generation Entry Point ──────────────────────────────────────

        /// <summary>
        /// Generates all blocks for a chunk. Thread-safe.
        /// </summary>
        public void GenerateChunk(Chunk chunk, Vector2Int coord)
        {
            int worldOffsetX = coord.x * Chunk.WIDTH;
            int worldOffsetZ = coord.y * Chunk.DEPTH;

            // Pass 1: Terrain heights
            int[,] heights = GenerateHeightMap(worldOffsetX, worldOffsetZ);

            // Pass 2: Fill blocks
            FillTerrain(chunk, heights, worldOffsetX, worldOffsetZ);

            // Pass 3: Caves
            CarveCaves(chunk, worldOffsetX, worldOffsetZ);

            // Pass 4: Ores
            PlaceOres(chunk, heights, worldOffsetX, worldOffsetZ);

            // Pass 5: Water fill
            FillWater(chunk, heights);

            // Pass 6: Surface decoration (trees, plants) — deferred to main thread
            // StructureGenerator handles this after mesh build
        }

        // ─── Height Map ───────────────────────────────────────────────────────

        private int[,] GenerateHeightMap(int ox, int oz)
        {
            var heights = new int[Chunk.WIDTH, Chunk.DEPTH];

            for (int x = 0; x < Chunk.WIDTH; x++)
            for (int z = 0; z < Chunk.DEPTH; z++)
            {
                float wx = ox + x;
                float wz = oz + z;

                var biome = _biomeManager.GetBiome(wx, wz);

                // Base continental shape
                float continent = NoiseGenerator.WarpedFBM(wx, wz, _worldSeed, 6, 0.0015f);

                // Biome-specific terrain
                float terrain;
                if (biome.Category == "Mountain")
                    terrain = NoiseGenerator.Ridged(wx, wz, _worldSeed + 10, 6, 0.003f);
                else if (biome.Category == "Desert")
                    terrain = NoiseGenerator.FBM(wx, wz, _worldSeed + 20, 3, 0.004f, 0.3f);
                else
                    terrain = NoiseGenerator.FBM(wx, wz, _worldSeed + 30, 5, 0.005f);

                float blended = Mathf.Lerp(continent, terrain, 0.6f);

                int height = Mathf.RoundToInt(
                    _minHeight + blended * biome.HeightScale * (_maxHeight - _minHeight) + biome.HeightOffset);
                heights[x, z] = Mathf.Clamp(height, _minHeight, _maxHeight - 1);
            }

            return heights;
        }

        // ─── Terrain Fill ─────────────────────────────────────────────────────

        private void FillTerrain(Chunk chunk, int[,] heights, int ox, int oz)
        {
            for (int x = 0; x < Chunk.WIDTH; x++)
            for (int z = 0; z < Chunk.DEPTH; z++)
            {
                float wx = ox + x;
                float wz = oz + z;
                var biome = _biomeManager.GetBiome(wx, wz);
                int surfaceY = heights[x, z];

                for (int y = 0; y < Chunk.HEIGHT; y++)
                {
                    int blockId;

                    if (y == 0)
                    {
                        blockId = _bedrockId;
                    }
                    else if (y < 4)
                    {
                        // Bedrock layer with some stone
                        blockId = (NoiseGenerator.FBM(wx + y, wz + y, _worldSeed + 999, 2, 0.1f) > 0.5f)
                            ? _bedrockId : _stoneId;
                    }
                    else if (y < surfaceY - 4)
                    {
                        blockId = biome.StoneBlockId > 0 ? biome.StoneBlockId : _stoneId;
                    }
                    else if (y < surfaceY)
                    {
                        blockId = biome.SubSurfaceBlockId > 0 ? biome.SubSurfaceBlockId : _dirtId;
                    }
                    else if (y == surfaceY)
                    {
                        blockId = surfaceY <= _seaLevel + 2
                            ? (biome.SurfaceBlockId > 0 ? biome.SurfaceBlockId : _sandId)
                            : (biome.SurfaceBlockId > 0 ? biome.SurfaceBlockId : _grassId);
                    }
                    else
                    {
                        blockId = _airId;
                    }

                    chunk.SetBlock(x, y, z, blockId);
                }
            }
        }

        // ─── Caves ────────────────────────────────────────────────────────────

        private void CarveCaves(Chunk chunk, int ox, int oz)
        {
            for (int x = 0; x < Chunk.WIDTH; x++)
            for (int y = 5; y < 100; y++)
            for (int z = 0; z < Chunk.DEPTH; z++)
            {
                float wx = ox + x;
                float wz = oz + z;

                float cave = NoiseGenerator.FBM3D(wx, y, wz, _worldSeed + 500, 3, 0.04f);

                if (cave > _caveThreshold)
                {
                    chunk.SetBlock(x, y, z, _airId);

                    // Lava at bottom of caves
                    if (y < 15 && chunk.GetBlock(x, y - 1, z).Id != _airId)
                        chunk.SetBlock(x, y, z, _lavaId);
                }
            }
        }

        // ─── Ores ─────────────────────────────────────────────────────────────

        private void PlaceOres(Chunk chunk, int[,] heights, int ox, int oz)
        {
            PlaceOreVein(chunk, ox, oz, _coalId,      5, 60,  0.04f, 8);
            PlaceOreVein(chunk, ox, oz, _ironId,      5, 50,  0.03f, 6);
            PlaceOreVein(chunk, ox, oz, _goldId,      5, 30,  0.02f, 4);
            PlaceOreVein(chunk, ox, oz, _diamondId,   5, 16,  0.01f, 3);
            PlaceOreVein(chunk, ox, oz, _aetheriteId, 5, 20,  0.005f, 2);
        }

        private void PlaceOreVein(Chunk chunk, int ox, int oz, int oreId,
                                   int minY, int maxY, float frequency, int veinSize)
        {
            for (int x = 0; x < Chunk.WIDTH; x++)
            for (int y = minY; y < maxY; y++)
            for (int z = 0; z < Chunk.DEPTH; z++)
            {
                float wx = ox + x;
                float wz = oz + z;

                float n = NoiseGenerator.FBM3D(wx * 3f, y * 3f, wz * 3f,
                    _worldSeed + oreId * 100, 2, frequency);

                if (n > 1f - frequency * 10f)
                {
                    var current = chunk.GetBlock(x, y, z);
                    if (current.Id == _stoneId)
                        chunk.SetBlock(x, y, z, oreId);
                }
            }
        }

        // ─── Water Fill ───────────────────────────────────────────────────────

        private void FillWater(Chunk chunk, int[,] heights)
        {
            for (int x = 0; x < Chunk.WIDTH; x++)
            for (int z = 0; z < Chunk.DEPTH; z++)
            {
                int surfaceY = heights[x, z];
                if (surfaceY < _seaLevel)
                {
                    for (int y = surfaceY + 1; y <= _seaLevel; y++)
                    {
                        if (chunk.GetBlock(x, y, z).IsAir)
                            chunk.SetBlock(x, y, z, _waterBlockId);
                    }
                }
            }
        }
    }
}
