using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.WorldSim
{
    [Serializable]
    public class MarketItem
    {
        public int itemId;
        public string itemName;
        public float basePrice;
        public float currentPrice;
        public int supply;          // units available in market
        public int demand;          // units demanded per tick
        public float priceVolatility; // 0-1, how much price fluctuates
        public string regionId;
    }

    [Serializable]
    public class TradeRoute
    {
        public string routeId;
        public string fromKingdomId;
        public string toKingdomId;
        public bool isActive;
        public float incomePerTick;
        public List<int> tradedItemIds;
    }

    public class EconomySystem : MonoBehaviour
    {
        public static EconomySystem Instance { get; private set; }

        [SerializeField] private List<MarketItem> _marketItems = new();
        [SerializeField] private List<TradeRoute> _tradeRoutes = new();
        [SerializeField] private float _globalInflation = 1f;
        [SerializeField] private float _inflationRate = 0.001f; // per tick
        [SerializeField] private float _tickInterval = 300f;

        private float _tickTimer;

        public event Action<MarketItem> OnPriceChanged;
        public event Action<float> OnInflationChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            InitializeDefaultMarket();
        }

        private void Update()
        {
            _tickTimer += Time.deltaTime;
            if (_tickTimer >= _tickInterval)
            {
                _tickTimer = 0f;
                SimulateEconomyTick();
            }
        }

        // ─── Economy Simulation ──────────────────────────────────────────────

        private void SimulateEconomyTick()
        {
            // Update inflation
            _globalInflation = Mathf.Min(3f, _globalInflation + _inflationRate);
            OnInflationChanged?.Invoke(_globalInflation);

            // Update supply/demand for each item
            foreach (var item in _marketItems)
            {
                // Supply decreases by demand
                item.supply = Mathf.Max(0, item.supply - item.demand);

                // Replenish supply slowly
                item.supply += UnityEngine.Random.Range(1, 5);

                // Recalculate price based on supply/demand
                RecalculatePrice(item);
            }

            // Process trade routes
            foreach (var route in _tradeRoutes)
            {
                if (!route.isActive) continue;
                var k1 = KingdomManager.Instance?.GetKingdom(route.fromKingdomId);
                var k2 = KingdomManager.Instance?.GetKingdom(route.toKingdomId);
                if (k1 != null) k1.treasury += route.incomePerTick * 0.5f;
                if (k2 != null) k2.treasury += route.incomePerTick * 0.5f;
            }
        }

        private void RecalculatePrice(MarketItem item)
        {
            float supplyDemandRatio = item.supply > 0 ? (float)item.demand / item.supply : 3f;
            float priceMultiplier = Mathf.Clamp(supplyDemandRatio, 0.3f, 3f);

            // Add random volatility
            float volatility = UnityEngine.Random.Range(-item.priceVolatility, item.priceVolatility);
            priceMultiplier += volatility;

            float newPrice = item.basePrice * priceMultiplier * _globalInflation;
            if (Mathf.Abs(newPrice - item.currentPrice) > 0.01f)
            {
                item.currentPrice = Mathf.Max(1f, newPrice);
                OnPriceChanged?.Invoke(item);
            }
        }

        // ─── Price Queries ───────────────────────────────────────────────────

        public float GetBuyPrice(int itemId, string regionId = "", float reputationDiscount = 0f)
        {
            var item = GetMarketItem(itemId, regionId);
            if (item == null) return GetDefaultPrice(itemId);
            return item.currentPrice * (1f - reputationDiscount);
        }

        public float GetSellPrice(int itemId, string regionId = "")
        {
            float buyPrice = GetBuyPrice(itemId, regionId);
            return buyPrice * 0.6f; // Sell for 60% of buy price
        }

        public float GetDefaultPrice(int itemId) => itemId * 2f + 10f; // Fallback formula

        // ─── Market Manipulation ─────────────────────────────────────────────

        public void PlayerBought(int itemId, int quantity, string regionId = "")
        {
            var item = GetMarketItem(itemId, regionId);
            if (item == null) return;
            item.supply = Mathf.Max(0, item.supply - quantity);
            item.demand += quantity / 2;
            RecalculatePrice(item);
        }

        public void PlayerSold(int itemId, int quantity, string regionId = "")
        {
            var item = GetMarketItem(itemId, regionId);
            if (item == null) return;
            item.supply += quantity;
            RecalculatePrice(item);
        }

        public void DisruptTradeRoute(string routeId)
        {
            var route = _tradeRoutes.Find(r => r.routeId == routeId);
            if (route != null)
            {
                route.isActive = false;
                // Increase prices for traded items
                foreach (int itemId in route.tradedItemIds)
                {
                    var item = _marketItems.Find(m => m.itemId == itemId);
                    if (item != null) item.demand += 10;
                }
                Debug.Log($"[Economy] Trade route {routeId} disrupted!");
            }
        }

        // ─── Queries ─────────────────────────────────────────────────────────

        public MarketItem GetMarketItem(int itemId, string regionId = "")
        {
            if (!string.IsNullOrEmpty(regionId))
            {
                var regional = _marketItems.Find(m => m.itemId == itemId && m.regionId == regionId);
                if (regional != null) return regional;
            }
            return _marketItems.Find(m => m.itemId == itemId);
        }

        public float GetInflation() => _globalInflation;
        public List<MarketItem> GetAllMarketItems() => _marketItems;

        // ─── Default Market ──────────────────────────────────────────────────

        private void InitializeDefaultMarket()
        {
            if (_marketItems.Count > 0) return;
            _marketItems = new List<MarketItem>
            {
                new MarketItem { itemId=101, itemName="Pão",              basePrice=2f,    currentPrice=2f,    supply=100, demand=20, priceVolatility=0.05f },
                new MarketItem { itemId=102, itemName="Carne",            basePrice=5f,    currentPrice=5f,    supply=50,  demand=15, priceVolatility=0.10f },
                new MarketItem { itemId=201, itemName="Madeira",          basePrice=3f,    currentPrice=3f,    supply=200, demand=30, priceVolatility=0.08f },
                new MarketItem { itemId=202, itemName="Pedra",            basePrice=2f,    currentPrice=2f,    supply=300, demand=25, priceVolatility=0.05f },
                new MarketItem { itemId=203, itemName="Minério de Ferro", basePrice=8f,    currentPrice=8f,    supply=80,  demand=20, priceVolatility=0.15f },
                new MarketItem { itemId=204, itemName="Minério de Ouro",  basePrice=50f,   currentPrice=50f,   supply=20,  demand=10, priceVolatility=0.20f },
                new MarketItem { itemId=301, itemName="Poção de Vida",    basePrice=25f,   currentPrice=25f,   supply=40,  demand=15, priceVolatility=0.10f },
                new MarketItem { itemId=302, itemName="Poção de Mana",    basePrice=30f,   currentPrice=30f,   supply=30,  demand=12, priceVolatility=0.10f },
                new MarketItem { itemId=401, itemName="Espada de Ferro",  basePrice=120f,  currentPrice=120f,  supply=15,  demand=5,  priceVolatility=0.12f },
                new MarketItem { itemId=402, itemName="Armadura de Couro",basePrice=80f,   currentPrice=80f,   supply=20,  demand=6,  priceVolatility=0.10f },
                new MarketItem { itemId=501, itemName="Cristal Arcano",   basePrice=200f,  currentPrice=200f,  supply=10,  demand=8,  priceVolatility=0.25f },
                new MarketItem { itemId=502, itemName="Relíquia Menor",   basePrice=1000f, currentPrice=1000f, supply=2,   demand=3,  priceVolatility=0.30f },
            };

            _tradeRoutes = new List<TradeRoute>
            {
                new TradeRoute { routeId="tr01", fromKingdomId="k01", toKingdomId="k03", isActive=true, incomePerTick=200f, tradedItemIds=new List<int>{201,202,203} },
                new TradeRoute { routeId="tr02", fromKingdomId="k06", toKingdomId="k01", isActive=true, incomePerTick=300f, tradedItemIds=new List<int>{101,102} },
                new TradeRoute { routeId="tr03", fromKingdomId="k11", toKingdomId="k04", isActive=true, incomePerTick=150f, tradedItemIds=new List<int>{501,502} },
            };
        }
    }
}
