using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;
using Aetherion.Core;

namespace Aetherion.Inventory
{
    /// <summary>
    /// Loads and indexes all 2000+ item definitions from StreamingAssets/Data/items.json.
    /// </summary>
    public class ItemDatabase : AetherionSystem<ItemDatabase>
    {
        public static ItemDatabase Instance { get; private set; }

        private readonly Dictionary<string, ItemData> _items = new();

        protected override void Awake()
        {
            base.Awake();
            Instance = this;
            LoadItems();
        }

        private void LoadItems()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Data", "items.json");
            if (!File.Exists(path)) { Debug.LogWarning("[ItemDatabase] items.json not found."); return; }

            var list = JsonConvert.DeserializeObject<List<ItemData>>(File.ReadAllText(path));
            foreach (var item in list) _items[item.Id] = item;
            Debug.Log($"[ItemDatabase] Loaded {_items.Count} items.");
        }

        public ItemData GetItem(string id)
            => _items.TryGetValue(id, out var item) ? item : null;

        public bool TryGetItem(string id, out ItemData data)
            => _items.TryGetValue(id, out data);

        public IEnumerable<ItemData> GetItemsByCategory(ItemCategory category)
        {
            foreach (var item in _items.Values)
                if (item.Category == category) yield return item;
        }

        public IEnumerable<ItemData> AllItems => _items.Values;
    }

    /// <summary>
    /// Equipment system: manages equipped items and applies stat bonuses.
    /// </summary>
    public class EquipmentSystem : MonoBehaviour
    {
        private readonly Dictionary<EquipSlot, ItemInstance> _equipped = new();
        private RPG.AttributeSystem _attributes;

        public event System.Action OnEquipmentChanged;

        private void Awake()
        {
            _attributes = GetComponent<RPG.AttributeSystem>();
        }

        public bool Equip(ItemInstance item)
        {
            var data = item?.GetData();
            if (data == null || !data.IsEquippable) return false;

            // Check requirements
            if (_attributes != null)
            {
                if (_attributes.GetAttribute(RPG.AttributeType.Strength) < data.RequiredStrength) return false;
                if (_attributes.GetAttribute(RPG.AttributeType.Agility) < data.RequiredAgility) return false;
                if (_attributes.GetAttribute(RPG.AttributeType.Intelligence) < data.RequiredIntelligence) return false;
            }

            // Unequip current
            if (_equipped.ContainsKey(data.EquipSlot))
                Unequip(data.EquipSlot);

            _equipped[data.EquipSlot] = item;
            ApplyEquipmentBonuses();
            OnEquipmentChanged?.Invoke();

            GameEvents.Publish(new ItemEquippedEvent { ItemId = data.Id, Slot = data.EquipSlot });
            return true;
        }

        public ItemInstance Unequip(EquipSlot slot)
        {
            if (!_equipped.TryGetValue(slot, out var item)) return null;
            _equipped.Remove(slot);
            ApplyEquipmentBonuses();
            OnEquipmentChanged?.Invoke();

            GameEvents.Publish(new ItemUnequippedEvent { ItemId = item.ItemId, Slot = slot });
            return item;
        }

        public ItemInstance GetEquipped(EquipSlot slot)
            => _equipped.TryGetValue(slot, out var item) ? item : null;

        public float GetWeaponDamage()
        {
            var weapon = GetEquipped(EquipSlot.MainHand);
            var data   = weapon?.GetData();
            if (data == null) return 10f; // unarmed

            return UnityEngine.Random.Range(data.DamageMin, data.DamageMax);
        }

        public float GetTotalDefense()
        {
            float total = 0f;
            foreach (var kv in _equipped)
                total += kv.Value.GetData()?.Defense ?? 0f;
            return total;
        }

        private void ApplyEquipmentBonuses()
        {
            if (_attributes == null) return;
            _attributes.ClearEquipmentBonuses();

            foreach (var kv in _equipped)
            {
                var data = kv.Value.GetData();
                if (data == null) continue;

                _attributes.AddBonus(RPG.AttributeType.Strength,     data.BonusStrength);
                _attributes.AddBonus(RPG.AttributeType.Agility,      data.BonusAgility);
                _attributes.AddBonus(RPG.AttributeType.Intelligence,  data.BonusIntelligence);
                _attributes.AddBonus(RPG.AttributeType.Vitality,     data.BonusVitality);
                _attributes.AddBonus(RPG.AttributeType.Endurance,    data.BonusEndurance);
                _attributes.AddBonus(RPG.AttributeType.Luck,         data.BonusLuck);
                _attributes.AddBonus(RPG.AttributeType.Defense,      data.BonusDefense);
            }
        }

        public Dictionary<EquipSlot, ItemInstance> GetAllEquipped() => _equipped;
    }
}
