using System;
using System.Collections.Generic;
using UnityEngine;
using Aetherion.Inventory;
using Aetherion.RPG;

namespace Aetherion.RPG
{
    public enum EquipmentSlot
    {
        Head = 0,
        Chest = 1,
        Legs = 2,
        Feet = 3,
        Hands = 4,
        RingLeft = 5,
        RingRight = 6,
        Necklace = 7,
        MainHand = 8,
        OffHand = 9
    }

    [Serializable]
    public class SetBonus
    {
        public string setName;
        public int requiredPieces;
        public StatModifier[] bonuses;
        public string description;
    }

    [Serializable]
    public class StatModifier
    {
        public string statName;   // "strength","agility","intelligence","defense","maxHealth","maxMana","attackSpeed","critChance"
        public float flatBonus;
        public float percentBonus;
    }

    public class EquipmentSystem : MonoBehaviour
    {
        public static EquipmentSystem Instance { get; private set; }

        [Header("Equipment Slots")]
        private ItemData[] _slots = new ItemData[10]; // indexed by EquipmentSlot

        [Header("Set Bonuses")]
        [SerializeField] private List<SetBonus> _allSetBonuses = new();

        // Cached computed stats
        private Dictionary<string, float> _flatBonuses = new();
        private Dictionary<string, float> _percentBonuses = new();

        public event Action<EquipmentSlot, ItemData> OnItemEquipped;
        public event Action<EquipmentSlot, ItemData> OnItemUnequipped;
        public event Action OnStatsChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        // ─── Equip / Unequip ────────────────────────────────────────────────

        public bool TryEquip(ItemData item, EquipmentSlot slot)
        {
            if (item == null) return false;
            if (!IsCompatible(item, slot))
            {
                Debug.LogWarning($"[Equipment] {item.itemName} is not compatible with slot {slot}");
                return false;
            }

            // Unequip current item in slot first
            if (_slots[(int)slot] != null)
                Unequip(slot);

            _slots[(int)slot] = item;
            RecalculateStats();
            OnItemEquipped?.Invoke(slot, item);
            Debug.Log($"[Equipment] Equipped {item.itemName} in {slot}");
            return true;
        }

        public ItemData Unequip(EquipmentSlot slot)
        {
            var item = _slots[(int)slot];
            if (item == null) return null;

            _slots[(int)slot] = null;
            RecalculateStats();
            OnItemUnequipped?.Invoke(slot, item);
            Debug.Log($"[Equipment] Unequipped {item.itemName} from {slot}");
            return item;
        }

        public ItemData GetEquipped(EquipmentSlot slot) => _slots[(int)slot];

        public bool IsSlotEmpty(EquipmentSlot slot) => _slots[(int)slot] == null;

        // ─── Stat Calculation ────────────────────────────────────────────────

        public void RecalculateStats()
        {
            _flatBonuses.Clear();
            _percentBonuses.Clear();

            // Sum individual item stats
            foreach (var item in _slots)
            {
                if (item == null) continue;
                foreach (var mod in item.statModifiers)
                {
                    AddFlat(mod.statName, mod.flatBonus);
                    AddPercent(mod.statName, mod.percentBonus);
                }
            }

            // Apply set bonuses
            ApplySetBonuses();

            OnStatsChanged?.Invoke();
        }

        private void ApplySetBonuses()
        {
            // Count equipped pieces per set
            var setPieceCounts = new Dictionary<string, int>();
            foreach (var item in _slots)
            {
                if (item == null || string.IsNullOrEmpty(item.setName)) continue;
                if (!setPieceCounts.ContainsKey(item.setName))
                    setPieceCounts[item.setName] = 0;
                setPieceCounts[item.setName]++;
            }

            // Apply bonuses for sets that meet threshold
            foreach (var setBonus in _allSetBonuses)
            {
                if (!setPieceCounts.TryGetValue(setBonus.setName, out int count)) continue;
                if (count < setBonus.requiredPieces) continue;

                foreach (var mod in setBonus.bonuses)
                {
                    AddFlat(mod.statName, mod.flatBonus);
                    AddPercent(mod.statName, mod.percentBonus);
                }
                Debug.Log($"[Equipment] Set bonus active: {setBonus.setName} ({count}/{setBonus.requiredPieces})");
            }
        }

        private void AddFlat(string stat, float value)
        {
            if (!_flatBonuses.ContainsKey(stat)) _flatBonuses[stat] = 0f;
            _flatBonuses[stat] += value;
        }

        private void AddPercent(string stat, float value)
        {
            if (!_percentBonuses.ContainsKey(stat)) _percentBonuses[stat] = 0f;
            _percentBonuses[stat] += value;
        }

        public float GetFlatBonus(string stat) => _flatBonuses.TryGetValue(stat, out float v) ? v : 0f;
        public float GetPercentBonus(string stat) => _percentBonuses.TryGetValue(stat, out float v) ? v : 0f;

        /// <summary>Returns final stat value: (base + flat) * (1 + percent/100)</summary>
        public float GetFinalStat(string stat, float baseValue)
        {
            float flat = GetFlatBonus(stat);
            float pct = GetPercentBonus(stat);
            return (baseValue + flat) * (1f + pct / 100f);
        }

        // ─── Compatibility ───────────────────────────────────────────────────

        private bool IsCompatible(ItemData item, EquipmentSlot slot)
        {
            return slot switch
            {
                EquipmentSlot.Head      => item.itemType == ItemType.Helmet,
                EquipmentSlot.Chest     => item.itemType == ItemType.Chestplate,
                EquipmentSlot.Legs      => item.itemType == ItemType.Leggings,
                EquipmentSlot.Feet      => item.itemType == ItemType.Boots,
                EquipmentSlot.Hands     => item.itemType == ItemType.Gloves,
                EquipmentSlot.RingLeft  => item.itemType == ItemType.Ring,
                EquipmentSlot.RingRight => item.itemType == ItemType.Ring,
                EquipmentSlot.Necklace  => item.itemType == ItemType.Necklace,
                EquipmentSlot.MainHand  => item.itemType == ItemType.Weapon || item.itemType == ItemType.Staff,
                EquipmentSlot.OffHand   => item.itemType == ItemType.Shield || item.itemType == ItemType.Offhand,
                _ => false
            };
        }

        // ─── Serialization ───────────────────────────────────────────────────

        public int[] GetEquippedIds()
        {
            var ids = new int[_slots.Length];
            for (int i = 0; i < _slots.Length; i++)
                ids[i] = _slots[i] != null ? _slots[i].itemId : -1;
            return ids;
        }

        public void LoadEquippedIds(int[] ids, ItemDatabase db)
        {
            for (int i = 0; i < ids.Length && i < _slots.Length; i++)
                _slots[i] = ids[i] >= 0 ? db.GetItem(ids[i]) : null;
            RecalculateStats();
        }

        // ─── Debug ───────────────────────────────────────────────────────────

        public void PrintEquipment()
        {
            Debug.Log("=== Equipment ===");
            for (int i = 0; i < _slots.Length; i++)
                Debug.Log($"  {(EquipmentSlot)i}: {(_slots[i] != null ? _slots[i].itemName : "Empty")}");
            Debug.Log("=== Stat Bonuses ===");
            foreach (var kv in _flatBonuses)
                Debug.Log($"  {kv.Key}: +{kv.Value} flat, +{GetPercentBonus(kv.Key)}%");
        }
    }
}
