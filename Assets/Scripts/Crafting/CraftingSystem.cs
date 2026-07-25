using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;
using Aetherion.Core;
using Aetherion.Inventory;

namespace Aetherion.Crafting
{
    [Serializable]
    public class CraftingIngredient
    {
        public string ItemId;
        public int    Quantity;

        public string itemName => ItemDatabase.Instance?.GetItem(ItemId)?.Name ?? ItemId;
        public int quantity => Quantity;
    }

    [Serializable]
    public class CraftingRecipe
    {
        public string   Id;
        public string   Name;
        public string   Category;     // "Weapon","Armor","Tool","Food","Potion","Block","Magic"
        public string   StationType;  // "Workbench","Forge","Alchemy","Enchanting","Cooking",""=anywhere
        public CraftingIngredient[] Ingredients;
        public string   OutputItemId;
        public int      OutputQuantity;
        public float    CraftTime;    // seconds
        public int      RequiredLevel;
        public string   RequiredClass;
        public int      XPReward;
        public bool     IsDiscovered; // hidden until player finds recipe scroll

        public string recipeName => Name;
        public float craftTime => CraftTime;
        public CraftingIngredient[] ingredients => Ingredients;
    }

    /// <summary>
    /// Crafting system: validates ingredients, executes crafting, and manages recipe discovery.
    /// Supports 5000+ recipes loaded from JSON.
    /// </summary>
    public class CraftingSystem : AetherionSystem<CraftingSystem>
    {
        private Dictionary<string, CraftingRecipe> _recipes = new();
        private HashSet<string> _discoveredRecipes = new();
        private Queue<CraftingRecipe> _craftQueue = new();
 
        private InventorySystem _inventory;
        private RPG.LevelSystem _levelSystem;
 
        public event Action<string> OnRecipeDiscovered;
        public event Action<string> OnItemCrafted;
        public event Action<CraftingRecipe> OnCraftStarted;
        public event Action<CraftingRecipe> OnCraftCompleted;
        public event Action<List<CraftingRecipe>> OnQueueChanged;

        protected override void Awake()
        {
            base.Awake();
            LoadRecipes();
        }

        private void Start()
        {
            _inventory   = ServiceLocator.Get<InventorySystem>();
            _levelSystem = ServiceLocator.Get<RPG.LevelSystem>();
        }

        private void LoadRecipes()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Data", "recipes.json");
            if (!File.Exists(path)) { Debug.LogWarning("[CraftingSystem] recipes.json not found."); return; }

            var list = JsonConvert.DeserializeObject<List<CraftingRecipe>>(File.ReadAllText(path));
            foreach (var r in list)
            {
                _recipes[r.Id] = r;
                if (!r.IsDiscovered) _discoveredRecipes.Add(r.Id); // auto-discover basic recipes
            }
            Debug.Log($"[CraftingSystem] Loaded {_recipes.Count} recipes.");
        }

        // ─── Crafting ─────────────────────────────────────────────────────────
        public CraftResult TryCraft(string recipeId, string stationType = "")
        {
            if (!_recipes.TryGetValue(recipeId, out var recipe))
                return CraftResult.Fail("Recipe not found.");

            if (!_discoveredRecipes.Contains(recipeId))
                return CraftResult.Fail("Recipe not discovered.");

            // Check station
            if (!string.IsNullOrEmpty(recipe.StationType) && recipe.StationType != stationType)
                return CraftResult.Fail($"Requires {recipe.StationType}.");

            // Check level
            if (_levelSystem != null && _levelSystem.CurrentLevel < recipe.RequiredLevel)
                return CraftResult.Fail($"Requires level {recipe.RequiredLevel}.");

            // Check ingredients
            foreach (var ing in recipe.Ingredients)
            {
                if (!_inventory.HasItem(ing.ItemId, ing.Quantity))
                    return CraftResult.Fail($"Missing {ing.Quantity}x {ing.ItemId}.");
            }

            // Check output space
            var outputData = ItemDatabase.Instance?.GetItem(recipe.OutputItemId);
            if (outputData == null)
                return CraftResult.Fail("Output item not found.");

            // Consume ingredients
            foreach (var ing in recipe.Ingredients)
                _inventory.RemoveItem(ing.ItemId, ing.Quantity);

            // Add output
            _inventory.AddItem(recipe.OutputItemId, recipe.OutputQuantity);

            // XP reward
            _levelSystem?.AddXP(recipe.XPReward);

            GameEvents.Publish(new ItemCraftedEvent { RecipeId = recipeId, ItemId = recipe.OutputItemId });
            OnItemCrafted?.Invoke(recipe.OutputItemId);

            return CraftResult.Success(recipe.OutputItemId, recipe.OutputQuantity);
        }

        // ─── Recipe Discovery ─────────────────────────────────────────────────
        public void DiscoverRecipe(string recipeId)
        {
            if (_discoveredRecipes.Contains(recipeId)) return;
            if (!_recipes.ContainsKey(recipeId)) return;

            _discoveredRecipes.Add(recipeId);
            OnRecipeDiscovered?.Invoke(recipeId);
            Debug.Log($"[CraftingSystem] Recipe discovered: {recipeId}");
        }

        public bool IsDiscovered(string recipeId) => _discoveredRecipes.Contains(recipeId);

        // ─── Query ────────────────────────────────────────────────────────────
        public List<CraftingRecipe> GetCraftableRecipes(string stationType = "")
        {
            var result = new List<CraftingRecipe>();
            foreach (var id in _discoveredRecipes)
            {
                if (!_recipes.TryGetValue(id, out var recipe)) continue;
                if (!string.IsNullOrEmpty(stationType) && !string.IsNullOrEmpty(recipe.StationType)
                    && recipe.StationType != stationType) continue;
                if (CanCraft(id)) result.Add(recipe);
            }
            return result;
        }

        public bool CanCraft(string recipeId)
        {
            if (!_recipes.TryGetValue(recipeId, out var recipe)) return false;
            foreach (var ing in recipe.Ingredients)
                if (!_inventory.HasItem(ing.ItemId, ing.Quantity)) return false;
            return true;
        }
 
        public bool CanCraft(CraftingRecipe recipe)
            => recipe != null && CanCraft(recipe.Id);
 
        public List<CraftingRecipe> GetAvailableRecipes(string stationType = "")
            => GetCraftableRecipes(stationType);
 
        public bool AddToQueue(CraftingRecipe recipe)
        {
            if (recipe == null) return false;
            _craftQueue.Enqueue(recipe);
            OnQueueChanged?.Invoke(new List<CraftingRecipe>(_craftQueue));
            if (_craftQueue.Count == 1)
                StartCoroutine(ProcessCraftQueue());
            return true;
        }
 
        private IEnumerator ProcessCraftQueue()
        {
            while (_craftQueue.Count > 0)
            {
                var recipe = _craftQueue.Peek();
                OnCraftStarted?.Invoke(recipe);
                float elapsed = 0f;
                while (elapsed < recipe.CraftTime)
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }
 
                var result = TryCraft(recipe.Id);
                if (result.Success)
                    OnCraftCompleted?.Invoke(recipe);
                else
                    Debug.LogWarning($"[CraftingSystem] Failed to craft {recipe.Id}: {result.ErrorMessage}");
 
                _craftQueue.Dequeue();
                OnQueueChanged?.Invoke(new List<CraftingRecipe>(_craftQueue));
            }
        }
 
        public List<CraftingRecipe> GetQueueSnapshot()
            => new List<CraftingRecipe>(_craftQueue);
 
        public CraftingRecipe GetRecipe(string id)
            => _recipes.TryGetValue(id, out var r) ? r : null;

        public IEnumerable<CraftingRecipe> AllDiscoveredRecipes
        {
            get
            {
                foreach (var id in _discoveredRecipes)
                    if (_recipes.TryGetValue(id, out var r)) yield return r;
            }
        }

        // ─── Serialization ────────────────────────────────────────────────────
        public string[] SerializeDiscovered() => new List<string>(_discoveredRecipes).ToArray();

        public void DeserializeDiscovered(string[] ids)
        {
            _discoveredRecipes.Clear();
            foreach (var id in ids) _discoveredRecipes.Add(id);
        }
    }

    public struct CraftResult
    {
        public bool   Success;
        public string OutputItemId;
        public int    OutputQuantity;
        public string ErrorMessage;

        public static CraftResult Fail(string msg) => new CraftResult { Success = false, ErrorMessage = msg };
        public static CraftResult Success(string id, int qty) => new CraftResult { Success = true, OutputItemId = id, OutputQuantity = qty };
    }

    /// <summary>
    /// Crafting station component placed in the world.
    /// </summary>
    public class CraftingStation : MonoBehaviour, Player.IInteractable
    {
        [SerializeField] private string _stationType = "Workbench";
        [SerializeField] private string _stationName = "Workbench";

        public string StationType => _stationType;

        public void Interact(GameObject interactor)
        {
            ServiceLocator.Get<UI.UIManager>()?.ShowCraftingUI(_stationType);
        }

        public string GetInteractPrompt() => $"Use {_stationName}";
    }
}
