using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Aetherion.Core;

namespace Aetherion.Inventory
{
    /// <summary>
    /// Player inventory: 40 slots + hotbar (10 slots).
    /// Handles stacking, sorting, dropping, and equipment.
    /// </summary>
    public class InventorySystem : AetherionSystem<InventorySystem>
    {
        [Header("Inventory")]
        [SerializeField] private int _inventorySlots = 40;
        [SerializeField] private int _hotbarSlots    = 10;

        private ItemInstance[] _inventory;
        private ItemInstance[] _hotbar;
        private int            _selectedHotbarSlot = 0;

        public event Action OnInventoryChanged;
        public event Action<int> OnHotbarSelectionChanged;

        public int InventorySlots => _inventorySlots;
        public int HotbarSlots    => _hotbarSlots;
        public int SelectedHotbarSlot => _selectedHotbarSlot;

        protected override void Awake()
        {
            base.Awake();
            _inventory = new ItemInstance[_inventorySlots];
            _hotbar    = new ItemInstance[_hotbarSlots];
        }

        // ─── Add Items ────────────────────────────────────────────────────────
        public bool AddItem(string itemId, int quantity = 1)
        {
            var data = ItemDatabase.Instance?.GetItem(itemId);
            if (data == null) return false;

            int remaining = quantity;

            // Try to stack with existing
            if (data.MaxStack > 1)
            {
                for (int i = 0; i < _inventorySlots && remaining > 0; i++)
                {
                    if (_inventory[i] != null && _inventory[i].ItemId == itemId
                        && _inventory[i].Quantity < data.MaxStack)
                    {
                        int canAdd = data.MaxStack - _inventory[i].Quantity;
                        int adding = Mathf.Min(canAdd, remaining);
                        _inventory[i].Quantity += adding;
                        remaining -= adding;
                    }
                }
            }

            // Fill empty slots
            for (int i = 0; i < _inventorySlots && remaining > 0; i++)
            {
                if (_inventory[i] == null)
                {
                    int adding = Mathf.Min(data.MaxStack, remaining);
                    _inventory[i] = new ItemInstance(itemId, adding);
                    remaining -= adding;
                }
            }

            if (remaining > 0)
            {
                Debug.LogWarning($"[Inventory] Could not add all {quantity}x {itemId}. {remaining} dropped.");
                return false;
            }

            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool AddItemInstance(ItemInstance instance)
        {
            for (int i = 0; i < _inventorySlots; i++)
            {
                if (_inventory[i] == null)
                {
                    _inventory[i] = instance;
                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }
            return false;
        }

        // ─── Remove Items ─────────────────────────────────────────────────────
        public bool RemoveItem(string itemId, int quantity = 1)
        {
            if (!HasItem(itemId, quantity)) return false;

            int remaining = quantity;
            for (int i = 0; i < _inventorySlots && remaining > 0; i++)
            {
                if (_inventory[i]?.ItemId == itemId)
                {
                    int removing = Mathf.Min(_inventory[i].Quantity, remaining);
                    _inventory[i].Quantity -= removing;
                    remaining -= removing;
                    if (_inventory[i].Quantity <= 0)
                        _inventory[i] = null;
                }
            }

            // Also check hotbar
            for (int i = 0; i < _hotbarSlots && remaining > 0; i++)
            {
                if (_hotbar[i]?.ItemId == itemId)
                {
                    int removing = Mathf.Min(_hotbar[i].Quantity, remaining);
                    _hotbar[i].Quantity -= removing;
                    remaining -= removing;
                    if (_hotbar[i].Quantity <= 0)
                        _hotbar[i] = null;
                }
            }

            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool RemoveItemAt(int slot, int quantity = 1)
        {
            if (slot < 0 || slot >= _inventorySlots || _inventory[slot] == null) return false;

            _inventory[slot].Quantity -= quantity;
            if (_inventory[slot].Quantity <= 0)
                _inventory[slot] = null;

            OnInventoryChanged?.Invoke();
            return true;
        }

        // ─── Query ────────────────────────────────────────────────────────────
        public bool HasItem(string itemId, int quantity = 1)
            => CountItem(itemId) >= quantity;

        public int CountItem(string itemId)
        {
            int count = 0;
            foreach (var slot in _inventory)
                if (slot?.ItemId == itemId) count += slot.Quantity;
            foreach (var slot in _hotbar)
                if (slot?.ItemId == itemId) count += slot.Quantity;
            return count;
        }

        public ItemInstance GetSlot(int index)
            => index >= 0 && index < _inventorySlots ? _inventory[index] : null;

        public ItemInstance GetHotbarSlot(int index)
            => index >= 0 && index < _hotbarSlots ? _hotbar[index] : null;

        public ItemInstance GetSelectedHotbarItem()
            => _hotbar[_selectedHotbarSlot];

        // ─── Hotbar ───────────────────────────────────────────────────────────
        public void SelectHotbarSlot(int slot)
        {
            _selectedHotbarSlot = Mathf.Clamp(slot, 0, _hotbarSlots - 1);
            OnHotbarSelectionChanged?.Invoke(_selectedHotbarSlot);
        }

        public void MoveToHotbar(int inventorySlot, int hotbarSlot)
        {
            if (inventorySlot < 0 || inventorySlot >= _inventorySlots) return;
            if (hotbarSlot < 0 || hotbarSlot >= _hotbarSlots) return;

            var temp = _hotbar[hotbarSlot];
            _hotbar[hotbarSlot] = _inventory[inventorySlot];
            _inventory[inventorySlot] = temp;
            OnInventoryChanged?.Invoke();
        }

        // ─── Swap / Move ──────────────────────────────────────────────────────
        public void SwapSlots(int slotA, int slotB)
        {
            if (slotA < 0 || slotA >= _inventorySlots) return;
            if (slotB < 0 || slotB >= _inventorySlots) return;
 
            var temp = _inventory[slotA];
            _inventory[slotA] = _inventory[slotB];
            _inventory[slotB] = temp;
            OnInventoryChanged?.Invoke();
        }
 
        // ─── Sort ─────────────────────────────────────────────────────────────
        public void Sort()
        {
            var items = new List<ItemInstance>();
            foreach (var slot in _inventory)
                if (slot != null) items.Add(slot);
 
            items.Sort((a, b) =>
            {
                var da = a.GetData();
                var db = b.GetData();
                if (da == null || db == null) return 0;
                int catComp = da.Category.CompareTo(db.Category);
                return catComp != 0 ? catComp : string.Compare(da.Name, db.Name);
            });
 
            Array.Clear(_inventory, 0, _inventorySlots);
            for (int i = 0; i < items.Count && i < _inventorySlots; i++)
                _inventory[i] = items[i];
 
            OnInventoryChanged?.Invoke();
        }
 
        public void SortItems(string by)
        {
            Sort();
        }
 
        public int GetItemCount(string itemId) => CountItem(itemId);
 
        public List<InventoryItem> GetAllItems()
        {
            var items = new List<InventoryItem>();
            for (int i = 0; i < _inventorySlots; i++)
            {
                var item = _inventory[i];
                if (item == null) continue;
                var data = item.GetData();
                if (data != null)
                    items.Add(new InventoryItem { itemData = data, quantity = item.Quantity });
            }
            for (int i = 0; i < _hotbarSlots; i++)
            {
                var item = _hotbar[i];
                if (item == null) continue;
                var data = item.GetData();
                if (data != null)
                    items.Add(new InventoryItem { itemData = data, quantity = item.Quantity });
            }
            return items;
        }
 
        public bool UseItem(string itemId)
        {
            if (!HasItem(itemId)) return false;
            RemoveItem(itemId, 1);
            return true;
        }

        // ─── Serialization ────────────────────────────────────────────────────
        public InventorySaveData Serialize()
        {
            return new InventorySaveData
            {
                Slots  = _inventory,
                Hotbar = _hotbar,
                SelectedHotbarSlot = _selectedHotbarSlot
            };
        }

        public void Deserialize(InventorySaveData data)
        {
            if (data == null) return;
            _inventory = data.Slots ?? new ItemInstance[_inventorySlots];
            _hotbar    = data.Hotbar ?? new ItemInstance[_hotbarSlots];
            _selectedHotbarSlot = data.SelectedHotbarSlot;
            OnInventoryChanged?.Invoke();
        }
    }

    [Serializable]
    public class InventorySaveData
    {
        public ItemInstance[] Slots;
        public ItemInstance[] Hotbar;
        public int SelectedHotbarSlot;
    }
}
