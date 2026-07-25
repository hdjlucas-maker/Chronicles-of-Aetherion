using System;
using System.Collections.Generic;
using UnityEngine;
using Aetherion.Inventory;

namespace Aetherion.RPG
{
    public enum ItemRarity
    {
        Common    = 0,
        Uncommon  = 1,
        Rare      = 2,
        Epic      = 3,
        Legendary = 4,
        Mythic    = 5
    }

    [Serializable]
    public class LootEntry
    {
        public int itemId;
        public ItemRarity rarity;
        public float weight;          // relative weight for random selection
        public int minQuantity = 1;
        public int maxQuantity = 1;
        public float dropChance = 1f; // 0-1, additional per-entry chance gate
        public bool guaranteedOnBoss; // always drops from boss kills
    }

    [Serializable]
    public class LootDrop
    {
        public int itemId;
        public int quantity;
        public ItemRarity rarity;
    }

    [CreateAssetMenu(fileName = "LootTable", menuName = "Aetherion/Loot Table")]
    public class LootTable : ScriptableObject
    {
        [Header("Table Settings")]
        public string tableName;
        public int minDrops = 1;
        public int maxDrops = 3;
        public bool isBossTable;

        [Header("Loot Entries")]
        public List<LootEntry> entries = new();

        [Header("Rarity Weights (override per-entry)")]
        public float commonWeight    = 60f;
        public float uncommonWeight  = 25f;
        public float rareWeight      = 10f;
        public float epicWeight      = 4f;
        public float legendaryWeight = 0.9f;
        public float mythicWeight    = 0.1f;

        // ─── Roll Loot ───────────────────────────────────────────────────────

        public List<LootDrop> RollLoot(bool isBossKill = false, float luckMultiplier = 1f)
        {
            var result = new List<LootDrop>();

            // Guaranteed boss drops first
            if (isBossKill || isBossTable)
            {
                foreach (var entry in entries)
                {
                    if (entry.guaranteedOnBoss)
                    {
                        result.Add(new LootDrop
                        {
                            itemId   = entry.itemId,
                            quantity = UnityEngine.Random.Range(entry.minQuantity, entry.maxQuantity + 1),
                            rarity   = entry.rarity
                        });
                    }
                }
            }

            // Random drops
            int dropCount = UnityEngine.Random.Range(minDrops, maxDrops + 1);
            for (int i = 0; i < dropCount; i++)
            {
                var entry = SelectWeightedEntry(luckMultiplier);
                if (entry == null) continue;

                // Per-entry chance gate
                if (UnityEngine.Random.value > entry.dropChance * luckMultiplier) continue;

                result.Add(new LootDrop
                {
                    itemId   = entry.itemId,
                    quantity = UnityEngine.Random.Range(entry.minQuantity, entry.maxQuantity + 1),
                    rarity   = entry.rarity
                });
            }

            return result;
        }

        private LootEntry SelectWeightedEntry(float luckMultiplier)
        {
            if (entries.Count == 0) return null;

            // Build weighted list with luck affecting rare+ weights
            float totalWeight = 0f;
            var weights = new float[entries.Count];
            for (int i = 0; i < entries.Count; i++)
            {
                float w = entries[i].weight;
                // Luck boosts rare+ entries
                if (entries[i].rarity >= ItemRarity.Rare)
                    w *= luckMultiplier;
                weights[i] = w;
                totalWeight += w;
            }

            float roll = UnityEngine.Random.Range(0f, totalWeight);
            float cumulative = 0f;
            for (int i = 0; i < entries.Count; i++)
            {
                cumulative += weights[i];
                if (roll <= cumulative)
                    return entries[i];
            }
            return entries[entries.Count - 1];
        }

        // ─── Rarity Helpers ──────────────────────────────────────────────────

        public static Color GetRarityColor(ItemRarity rarity) => rarity switch
        {
            ItemRarity.Common    => Color.white,
            ItemRarity.Uncommon  => new Color(0.12f, 1f, 0.12f),
            ItemRarity.Rare      => new Color(0.12f, 0.44f, 1f),
            ItemRarity.Epic      => new Color(0.64f, 0.21f, 0.93f),
            ItemRarity.Legendary => new Color(1f, 0.5f, 0f),
            ItemRarity.Mythic    => new Color(1f, 0.1f, 0.1f),
            _ => Color.white
        };

        public static string GetRarityName(ItemRarity rarity) => rarity switch
        {
            ItemRarity.Common    => "Comum",
            ItemRarity.Uncommon  => "Incomum",
            ItemRarity.Rare      => "Raro",
            ItemRarity.Epic      => "Épico",
            ItemRarity.Legendary => "Lendário",
            ItemRarity.Mythic    => "Mítico",
            _ => "Desconhecido"
        };

        public static float GetRarityDropMultiplier(ItemRarity rarity) => rarity switch
        {
            ItemRarity.Common    => 1.0f,
            ItemRarity.Uncommon  => 0.5f,
            ItemRarity.Rare      => 0.2f,
            ItemRarity.Epic      => 0.08f,
            ItemRarity.Legendary => 0.02f,
            ItemRarity.Mythic    => 0.005f,
            _ => 1f
        };

        // ─── Factory: Build from JSON data ───────────────────────────────────

        public static LootTable CreateFromData(string name, List<LootEntry> entries,
            int minDrops = 1, int maxDrops = 3, bool isBoss = false)
        {
            var table = CreateInstance<LootTable>();
            table.tableName = name;
            table.entries   = entries;
            table.minDrops  = minDrops;
            table.maxDrops  = maxDrops;
            table.isBossTable = isBoss;
            return table;
        }
    }
}
