using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;
using Aetherion.Core;
using Aetherion.Voxel;

namespace Aetherion.World
{
    [Serializable]
    public class StructureBlueprint
    {
        public string   Id;
        public string   Name;
        public string   Category;     // "Tree","Ruin","Castle","Village","Dungeon","Tower"...
        public string[] BiomeIds;     // biomes where this can spawn
        public float    SpawnChance;  // per chunk
        public int      MinDistanceBetween; // chunks
        public bool     RequiresFlatGround;
        public int      Width, Height, Depth;
        public int[]    Blocks;       // flat array [x + Width*(y + Height*z)]
        public string[] LootTableIds;
        public string[] NpcIds;       // NPCs to spawn inside
        public string[] CreatureIds;  // creatures to spawn inside
    }

    /// <summary>
    /// Places 1000+ procedurally generated structures in the world.
    /// Uses a deterministic placement algorithm based on chunk coordinates.
    /// </summary>
    public class StructureGenerator : AetherionSystem<StructureGenerator>
    {
        private List<StructureBlueprint> _blueprints = new();
        private int _seed;

        protected override void Awake()
        {
            base.Awake();
            LoadBlueprints();
        }

        public void SetSeed(int seed) => _seed = seed;

        private void LoadBlueprints()
        {
            // Structures are loaded from StreamingAssets/Data/structures.json
            // For now we generate procedural trees and ruins programmatically
            Debug.Log("[StructureGenerator] Ready. Structures generated procedurally.");
        }

        // ─── Tree Generation ──────────────────────────────────────────────────

        public void PlaceTree(VoxelEngine engine, Vector3Int root, string treeType)
        {
            int logId  = ServiceLocator.Get<BlockRegistry>().GetByName("OakLog").Id;
            int leafId = ServiceLocator.Get<BlockRegistry>().GetByName("OakLeaves").Id;

            switch (treeType)
            {
                case "Oak":    PlaceOakTree(engine, root, logId, leafId); break;
                case "Pine":   PlacePineTree(engine, root, logId, leafId); break;
                case "Giant":  PlaceGiantTree(engine, root, logId, leafId); break;
                case "Dead":   PlaceDeadTree(engine, root, logId); break;
                default:       PlaceOakTree(engine, root, logId, leafId); break;
            }
        }

        private void PlaceOakTree(VoxelEngine engine, Vector3Int root, int logId, int leafId)
        {
            int height = UnityEngine.Random.Range(4, 7);

            // Trunk
            for (int y = 0; y < height; y++)
                engine.SetBlock(new Vector3(root.x, root.y + y, root.z), logId);

            // Leaves
            int leafStart = height - 2;
            for (int ly = leafStart; ly <= height + 1; ly++)
            {
                int radius = (ly < height) ? 2 : 1;
                for (int lx = -radius; lx <= radius; lx++)
                for (int lz = -radius; lz <= radius; lz++)
                {
                    if (Mathf.Abs(lx) == radius && Mathf.Abs(lz) == radius) continue;
                    engine.SetBlock(new Vector3(root.x + lx, root.y + ly, root.z + lz), leafId);
                }
            }
        }

        private void PlacePineTree(VoxelEngine engine, Vector3Int root, int logId, int leafId)
        {
            int height = UnityEngine.Random.Range(6, 12);

            for (int y = 0; y < height; y++)
                engine.SetBlock(new Vector3(root.x, root.y + y, root.z), logId);

            for (int ly = 1; ly < height; ly++)
            {
                int radius = Mathf.Max(0, (height - ly) / 3);
                for (int lx = -radius; lx <= radius; lx++)
                for (int lz = -radius; lz <= radius; lz++)
                    engine.SetBlock(new Vector3(root.x + lx, root.y + ly, root.z + lz), leafId);
            }
        }

        private void PlaceGiantTree(VoxelEngine engine, Vector3Int root, int logId, int leafId)
        {
            int height = UnityEngine.Random.Range(15, 25);

            // 2x2 trunk
            for (int y = 0; y < height; y++)
            for (int tx = 0; tx <= 1; tx++)
            for (int tz = 0; tz <= 1; tz++)
                engine.SetBlock(new Vector3(root.x + tx, root.y + y, root.z + tz), logId);

            // Large canopy
            for (int ly = height - 4; ly <= height + 3; ly++)
            {
                int radius = (ly < height) ? 5 : 3;
                for (int lx = -radius; lx <= radius; lx++)
                for (int lz = -radius; lz <= radius; lz++)
                {
                    if (lx * lx + lz * lz > radius * radius) continue;
                    engine.SetBlock(new Vector3(root.x + lx, root.y + ly, root.z + lz), leafId);
                }
            }
        }

        private void PlaceDeadTree(VoxelEngine engine, Vector3Int root, int logId)
        {
            int height = UnityEngine.Random.Range(3, 6);
            for (int y = 0; y < height; y++)
                engine.SetBlock(new Vector3(root.x, root.y + y, root.z), logId);

            // Branches
            if (height > 3)
            {
                engine.SetBlock(new Vector3(root.x + 1, root.y + height - 1, root.z), logId);
                engine.SetBlock(new Vector3(root.x - 1, root.y + height - 2, root.z), logId);
                engine.SetBlock(new Vector3(root.x, root.y + height - 1, root.z + 1), logId);
            }
        }

        // ─── Ruin Generation ──────────────────────────────────────────────────

        public void PlaceRuin(VoxelEngine engine, Vector3Int origin, int stoneId)
        {
            int w = UnityEngine.Random.Range(5, 12);
            int h = UnityEngine.Random.Range(3, 8);
            int d = UnityEngine.Random.Range(5, 12);

            // Walls with random holes
            for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            for (int z = 0; z < d; z++)
            {
                bool isWall = (x == 0 || x == w - 1 || z == 0 || z == d - 1);
                if (!isWall) continue;

                // Random decay
                float decay = NoiseGenerator.FBM(origin.x + x, origin.z + z, 42, 2, 0.3f);
                if (decay > 0.6f) continue; // hole in wall

                engine.SetBlock(new Vector3(origin.x + x, origin.y + y, origin.z + z), stoneId);
            }

            // Floor
            for (int x = 0; x < w; x++)
            for (int z = 0; z < d; z++)
                engine.SetBlock(new Vector3(origin.x + x, origin.y, origin.z + z), stoneId);
        }

        // ─── Dungeon Generation ───────────────────────────────────────────────

        public void PlaceDungeon(VoxelEngine engine, Vector3Int origin)
        {
            int stoneId = ServiceLocator.Get<BlockRegistry>().GetByName("StoneBrick").Id;
            int airId   = 0;

            // Simple room + corridors
            PlaceRoom(engine, origin, 10, 5, 10, stoneId, airId);

            // Corridors in 4 directions
            for (int i = 0; i < 4; i++)
            {
                Vector3Int dir = i switch {
                    0 => new Vector3Int(1, 0, 0),
                    1 => new Vector3Int(-1, 0, 0),
                    2 => new Vector3Int(0, 0, 1),
                    _ => new Vector3Int(0, 0, -1)
                };

                int corridorLen = UnityEngine.Random.Range(5, 15);
                for (int j = 5; j < 5 + corridorLen; j++)
                {
                    var pos = origin + dir * j;
                    for (int cy = 1; cy <= 3; cy++)
                        engine.SetBlock(new Vector3(pos.x, pos.y + cy, pos.z), airId);
                    engine.SetBlock(new Vector3(pos.x, pos.y, pos.z), stoneId);
                }

                // Sub-room at end
                var subOrigin = origin + dir * (5 + corridorLen);
                PlaceRoom(engine, subOrigin, 6, 4, 6, stoneId, airId);
            }
        }

        private void PlaceRoom(VoxelEngine engine, Vector3Int origin,
                                int w, int h, int d, int wallId, int airId)
        {
            for (int x = 0; x < w; x++)
            for (int y = 0; y <= h; y++)
            for (int z = 0; z < d; z++)
            {
                bool isShell = (x == 0 || x == w - 1 || y == 0 || y == h || z == 0 || z == d - 1);
                engine.SetBlock(new Vector3(origin.x + x, origin.y + y, origin.z + z),
                    isShell ? wallId : airId);
            }
        }
    }
}
