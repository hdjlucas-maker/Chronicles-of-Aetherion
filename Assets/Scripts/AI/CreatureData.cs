using System;
using UnityEngine;

namespace Aetherion.AI
{
    /// <summary>
    /// Immutable data definition for a creature type.
    /// Loaded from JSON via CreatureDatabase.
    /// </summary>
    [Serializable]
    public class CreatureData
    {
        // ─── Identity ─────────────────────────────────────────────────────────
        public string Id;
        public string Name;
        public string Description;
        public string Lore;
        public string Category;   // "Beast","Undead","Demon","Dragon","Humanoid","Elemental","Corrupted"
        public string BiomeIds;   // comma-separated biome IDs where this spawns
        public int    KingdomId;

        // ─── Stats ────────────────────────────────────────────────────────────
        public int   LevelMin;
        public int   LevelMax;
        public float HealthBase;
        public float HealthPerLevel;
        public float DamageBase;
        public float DamagePerLevel;
        public float DefenseBase;
        public float MoveSpeed;
        public float AttackRange;
        public float AttackCooldown;
        public float DetectionRange;
        public float FleeHealthThreshold; // flee when HP < this %
        public int   XPValue;
        public int   XPPerLevel;

        // ─── Behaviour ────────────────────────────────────────────────────────
        public bool  IsAggressive;    // attacks on sight
        public bool  IsNocturnal;     // only active at night
        public bool  IsPack;          // calls allies when attacked
        public bool  CanSwim;
        public bool  CanFly;
        public bool  CanClimb;
        public bool  IsBoss;
        public float PatrolRadius;
        public float AlertRadius;     // radius to alert pack members

        // ─── Attacks ──────────────────────────────────────────────────────────
        public AttackDefinition[] Attacks;

        // ─── Weaknesses / Resistances ─────────────────────────────────────────
        public string[] Weaknesses;   // DamageType names
        public string[] Resistances;
        public string[] Immunities;

        // ─── Loot ─────────────────────────────────────────────────────────────
        public LootEntry[] LootTable;
        public int   GoldMin;
        public int   GoldMax;

        // ─── Audio ────────────────────────────────────────────────────────────
        public string IdleSound;
        public string AggroSound;
        public string AttackSound;
        public string DeathSound;
        public string HurtSound;

        // ─── Prefab ───────────────────────────────────────────────────────────
        public string PrefabId;
        public string ModelId;
        public float  Scale;
    }

    [Serializable]
    public class AttackDefinition
    {
        public string    Name;
        public float     Damage;
        public float     Range;
        public float     Cooldown;
        public string    DamageType;
        public string    AnimationTrigger;
        public string    EffectId;
        public string    StatusEffect;
        public float     StatusDuration;
        public float     StatusChance;
        public bool      IsRanged;
        public string    ProjectileId;
    }

    [Serializable]
    public class LootEntry
    {
        public string ItemId;
        public int    QuantityMin;
        public int    QuantityMax;
        public float  DropChance; // 0-1
    }
}
