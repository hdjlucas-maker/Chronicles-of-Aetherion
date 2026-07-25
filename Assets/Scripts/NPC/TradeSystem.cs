using System;
using System.Collections.Generic;
using UnityEngine;
using Aetherion.Inventory;
using Aetherion.WorldSim;

namespace Aetherion.NPC
{
    [Serializable]
    public class NPCShopItem
    {
        public int itemId;
        public string itemName;
        public int stock;           // -1 = unlimited
        public float priceOverride; // 0 = use economy price
        public bool isExclusive;    // only this NPC sells it
        public int requiredReputation; // minimum reputation points
    }

    public class TradeSystem : MonoBehaviour
    {
        public static TradeSystem Instance { get; private set; }

        [Header("NPC Shop")]
        [SerializeField] private string _npcId;
        [SerializeField] private string _factionId;
        [SerializeField] private List<NPCShopItem> _shopInventory = new();
        [SerializeField] private float _basePriceMarkup = 1.2f; // 20% markup over base

        [Header("Bargaining")]
        [SerializeField] private bool _allowBargaining = true;
        [SerializeField] private float _maxBargainDiscount = 0.25f; // max 25% off
        [SerializeField] private int _bargainSkillRequired = 5;

        public event Action<int, int, float> OnItemSold;     // itemId, qty, price
        public event Action<int, int, float> OnItemBought;   // itemId, qty, price

        private void Awake()
        {
            if (Instance == null) Instance = this;
        }

        // ─── Buy from NPC ────────────────────────────────────────────────────

        public bool TryBuyFromNPC(int itemId, int quantity, out float totalCost)
        {
            totalCost = 0f;
            var shopItem = _shopInventory.Find(i => i.itemId == itemId);
            if (shopItem == null) { Debug.LogWarning($"[Trade] Item {itemId} not in shop"); return false; }
            if (shopItem.stock >= 0 && shopItem.stock < quantity) { Debug.LogWarning("[Trade] Not enough stock"); return false; }

            float unitPrice = GetBuyPrice(shopItem);
            totalCost = unitPrice * quantity;

            // Check player gold
            var playerStats = FindObjectOfType<Aetherion.Player.PlayerStats>();
            if (playerStats == null || playerStats.Gold < totalCost) { Debug.LogWarning("[Trade] Not enough gold"); return false; }

            // Execute transaction
            playerStats.SpendGold(totalCost);
            if (shopItem.stock >= 0) shopItem.stock -= quantity;

            // Add to player inventory
            var inventory = FindObjectOfType<Aetherion.Inventory.InventorySystem>();
            inventory?.AddItem(itemId, quantity);

            // Update economy
            EconomySystem.Instance?.PlayerBought(itemId, quantity);

            OnItemBought?.Invoke(itemId, quantity, totalCost);
            Debug.Log($"[Trade] Bought {quantity}x item {itemId} for {totalCost:F0}g");
            return true;
        }

        // ─── Sell to NPC ─────────────────────────────────────────────────────

        public bool TrySellToNPC(int itemId, int quantity, out float totalEarned)
        {
            totalEarned = 0f;
            float unitPrice = GetSellPrice(itemId);
            totalEarned = unitPrice * quantity;

            // Remove from player inventory
            var inventory = FindObjectOfType<Aetherion.Inventory.InventorySystem>();
            if (inventory == null || !inventory.HasItem(itemId, quantity)) { Debug.LogWarning("[Trade] Not enough items to sell"); return false; }

            inventory.RemoveItem(itemId, quantity);

            // Give gold to player
            var playerStats = FindObjectOfType<Aetherion.Player.PlayerStats>();
            playerStats?.AddGold(totalEarned);

            // Update economy
            EconomySystem.Instance?.PlayerSold(itemId, quantity);

            OnItemSold?.Invoke(itemId, quantity, totalEarned);
            Debug.Log($"[Trade] Sold {quantity}x item {itemId} for {totalEarned:F0}g");
            return true;
        }

        // ─── Bargaining ──────────────────────────────────────────────────────

        public float TryBargain(int itemId, int playerBargainSkill)
        {
            if (!_allowBargaining) return 0f;
            if (playerBargainSkill < _bargainSkillRequired) return 0f;

            // Success chance based on skill
            float successChance = Mathf.Clamp01((playerBargainSkill - _bargainSkillRequired) / 10f);
            if (UnityEngine.Random.value > successChance) return 0f;

            float discount = UnityEngine.Random.Range(0.05f, _maxBargainDiscount);
            Debug.Log($"[Trade] Bargain successful! {discount * 100:F0}% discount");
            return discount;
        }

        // ─── Price Calculation ───────────────────────────────────────────────

        public float GetBuyPrice(NPCShopItem item)
        {
            float basePrice = item.priceOverride > 0f
                ? item.priceOverride
                : EconomySystem.Instance?.GetBuyPrice(item.itemId) ?? item.itemId * 2f + 10f;

            float markup = basePrice * _basePriceMarkup;

            // Apply reputation discount
            float repDiscount = 0f;
            if (!string.IsNullOrEmpty(_factionId))
                repDiscount = ReputationSystem.Instance?.GetShopPriceMultiplier(_factionId) ?? 1f;

            return markup * repDiscount;
        }

        public float GetSellPrice(int itemId)
        {
            float buyPrice = EconomySystem.Instance?.GetBuyPrice(itemId) ?? itemId * 2f + 10f;
            return buyPrice * 0.6f;
        }

        // ─── Shop Management ─────────────────────────────────────────────────

        public void RestockShop()
        {
            foreach (var item in _shopInventory)
                if (item.stock >= 0 && item.stock < 5)
                    item.stock += UnityEngine.Random.Range(3, 8);
        }

        public List<NPCShopItem> GetAvailableItems(int playerReputation)
        {
            return _shopInventory.FindAll(i =>
                (i.stock > 0 || i.stock == -1) &&
                playerReputation >= i.requiredReputation);
        }

        public void AddShopItem(NPCShopItem item) => _shopInventory.Add(item);
        public List<NPCShopItem> GetAllShopItems() => _shopInventory;
    }
}
