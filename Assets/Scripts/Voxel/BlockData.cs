using System;
using UnityEngine;

namespace Aetherion.Voxel
{
    /// <summary>
    /// Immutable data definition for a single block type.
    /// Loaded from JSON at startup via BlockRegistry.
    /// </summary>
    [Serializable]
    public class BlockData
    {
        // ─── Identity ─────────────────────────────────────────────────────────
        public int    Id;
        public string Name;
        public string Description;
        public string Category;   // "Natural", "Stone", "Wood", "Metal", "Magic", "Liquid", "Special"

        // ─── Rendering ────────────────────────────────────────────────────────
        public bool   IsTransparent;
        public bool   IsLiquid;
        public bool   IsEmissive;
        public float  EmissiveIntensity;
        public Color  EmissiveColor;

        // Texture atlas UVs per face [Top, Bottom, Front, Back, Left, Right]
        public Vector2[] FaceUVs = new Vector2[6];
        public int[]     TextureIndices = new int[6]; // index into atlas

        // ─── Physics ──────────────────────────────────────────────────────────
        public bool  IsSolid       = true;
        public bool  IsDestructible = true;
        public float Hardness      = 1f;   // Mining time multiplier
        public float BlastResistance = 1f;
        public float Friction      = 0.6f;
        public float Bounciness    = 0f;

        // ─── Gameplay ─────────────────────────────────────────────────────────
        public float  Flammability  = 0f;   // 0=fireproof, 1=burns instantly
        public bool   ConductsLight = false;
        public int    LightLevel    = 0;    // 0-15
        public float  Slipperiness = 0f;   // ice=0.98
        public bool   IsClimbable  = false;
        public bool   IsSwimmable  = false;

        // ─── Drops ────────────────────────────────────────────────────────────
        public string[] DropItemIds;
        public int[]    DropQuantityMin;
        public int[]    DropQuantityMax;
        public float[]  DropChances;
        public string   RequiredToolType; // "Pickaxe", "Axe", "Shovel", ""=any

        // ─── Sound ────────────────────────────────────────────────────────────
        public string FootstepSound;
        public string BreakSound;
        public string PlaceSound;

        // ─── Biome Decoration ─────────────────────────────────────────────────
        public bool CanSpawnVegetation = false;
        public bool CanSpawnCreatures  = false;

        // ─── Special Behaviour ────────────────────────────────────────────────
        public string SpecialBehaviour; // "Gravity", "Spread", "Grow", "Explode", ""
        public float  SpreadChance     = 0f;
        public string SpreadIntoId;

        // ─── Helpers ──────────────────────────────────────────────────────────
        public bool IsAir => Id == 0;

        public static readonly BlockData Air = new BlockData
        {
            Id = 0, Name = "Air", IsSolid = false, IsTransparent = true,
            IsDestructible = false, Hardness = 0f
        };
    }

    /// <summary>
    /// Compact 16-bit block state stored per voxel in chunk arrays.
    /// Upper 12 bits = block ID (0-4095), lower 4 bits = metadata.
    /// </summary>
    public struct BlockState
    {
        private ushort _data;

        public int  Id       => _data >> 4;
        public byte Metadata => (byte)(_data & 0xF);
        public bool IsAir    => Id == 0;

        public BlockState(int id, byte meta = 0)
        {
            _data = (ushort)((id << 4) | (meta & 0xF));
        }

        public static readonly BlockState Air = new BlockState(0);

        public override string ToString() => $"Block({Id}, meta={Metadata})";
    }
}
