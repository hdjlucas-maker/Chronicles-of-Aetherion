using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Aetherion.Crafting;
using Aetherion.Inventory;

namespace Aetherion.UI
{
    public class CraftingUI : MonoBehaviour
    {
        public static CraftingUI Instance { get; private set; }

        [Header("Panels")]
        [SerializeField] private GameObject _craftingPanel;
        [SerializeField] private Transform _recipeListContainer;
        [SerializeField] private GameObject _recipeItemPrefab;

        [Header("Search")]
        [SerializeField] private TMP_InputField _searchInput;

        [Header("Recipe Detail")]
        [SerializeField] private TextMeshProUGUI _recipeNameText;
        [SerializeField] private Image _recipeResultIcon;
        [SerializeField] private Transform _ingredientsContainer;
        [SerializeField] private GameObject _ingredientPrefab;
        [SerializeField] private Button _craftButton;
        [SerializeField] private TextMeshProUGUI _craftButtonText;

        [Header("Craft Queue")]
        [SerializeField] private Transform _queueContainer;
        [SerializeField] private GameObject _queueItemPrefab;
        [SerializeField] private Slider _craftProgressBar;

        [Header("Close")]
        [SerializeField] private Button _closeButton;

        private CraftingRecipe _selectedRecipe;
        private List<GameObject> _recipeItems = new();
        private List<GameObject> _ingredientItems = new();

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private string _stationType;
 
        private void Start()
        {
            _searchInput?.onValueChanged.AddListener(FilterRecipes);
            _craftButton?.onClick.AddListener(CraftSelected);
            _closeButton?.onClick.AddListener(CloseCrafting);
            _craftingPanel?.SetActive(false);
 
            var cs = FindObjectOfType<CraftingSystem>();
            if (cs != null)
            {
                cs.OnCraftStarted    += OnCraftStarted;
                cs.OnCraftCompleted  += OnCraftCompleted;
                cs.OnQueueChanged    += RefreshQueue;
            }
        }

        public void OpenCrafting()
        {
            _craftingPanel?.SetActive(true);
            Time.timeScale = 0f;
            PopulateRecipeList("");
        }

        public void SetStation(string stationType)
        {
            _stationType = stationType;
            if (_craftingPanel != null && _craftingPanel.activeSelf)
                PopulateRecipeList(_searchInput?.text ?? "");
        }

        public void CloseCrafting()
        {
            _craftingPanel?.SetActive(false);
            Time.timeScale = 1f;
        }

        private void PopulateRecipeList(string filter)
        {
            foreach (var item in _recipeItems) Destroy(item);
            _recipeItems.Clear();

            var cs = FindObjectOfType<CraftingSystem>();
            if (cs == null) return;
 
            var recipes = cs.GetAvailableRecipes(_stationType);
            foreach (var recipe in recipes)
            {
                if (!string.IsNullOrEmpty(filter) &&
                    !recipe.recipeName.ToLower().Contains(filter.ToLower())) continue;

                var item = Instantiate(_recipeItemPrefab, _recipeListContainer);
                _recipeItems.Add(item);
                var text = item.GetComponentInChildren<TextMeshProUGUI>();
                if (text != null) text.text = recipe.recipeName;
                var btn = item.GetComponent<Button>();
                var capturedRecipe = recipe;
                btn?.onClick.AddListener(() => SelectRecipe(capturedRecipe));
            }
        }

        private void FilterRecipes(string filter) => PopulateRecipeList(filter);

        private void SelectRecipe(CraftingRecipe recipe)
        {
            _selectedRecipe = recipe;
            if (_recipeNameText != null) _recipeNameText.text = recipe.recipeName;
            if (_recipeResultIcon != null) _recipeResultIcon.sprite = recipe.resultIcon;

            // Show ingredients
            foreach (var item in _ingredientItems) Destroy(item);
            _ingredientItems.Clear();

            var inv = FindObjectOfType<InventorySystem>();
            foreach (var ingredient in recipe.ingredients)
            {
                var item = Instantiate(_ingredientPrefab, _ingredientsContainer);
                _ingredientItems.Add(item);
                var text = item.GetComponentInChildren<TextMeshProUGUI>();
                int have = inv?.GetItemCount(ingredient.itemId) ?? 0;
                bool enough = have >= ingredient.quantity;
                if (text != null)
                {
                    text.text = $"{ingredient.itemName} x{ingredient.quantity} ({have}/{ingredient.quantity})";
                    text.color = enough ? Color.green : Color.red;
                }
            }

            // Update craft button
            bool canCraft = FindObjectOfType<CraftingSystem>()?.CanCraft(recipe) ?? false;
            if (_craftButton != null) _craftButton.interactable = canCraft;
            if (_craftButtonText != null) _craftButtonText.text = canCraft ? "Craftar" : "Materiais insuficientes";
        }

        private void CraftSelected()
        {
            if (_selectedRecipe == null) return;
            FindObjectOfType<CraftingSystem>()?.AddToQueue(_selectedRecipe);
        }

        private void OnCraftStarted(CraftingRecipe recipe)
        {
            if (_craftProgressBar != null) _craftProgressBar.value = 0f;
            StartCoroutine(UpdateCraftProgress(recipe.craftTime));
        }

        private IEnumerator UpdateCraftProgress(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                if (_craftProgressBar != null) _craftProgressBar.value = elapsed / duration;
                yield return null;
            }
        }

        private void OnCraftCompleted(CraftingRecipe recipe)
        {
            if (_craftProgressBar != null) _craftProgressBar.value = 1f;
            HUDController.Instance?.ShowNotification($"Craftado: {recipe.recipeName}!");
        }

        private void RefreshQueue(List<CraftingRecipe> queue)
        {
            if (_queueContainer == null) return;
            foreach (Transform child in _queueContainer) Destroy(child.gameObject);
            foreach (var recipe in queue)
            {
                var item = Instantiate(_queueItemPrefab, _queueContainer);
                var text = item.GetComponentInChildren<TextMeshProUGUI>();
                if (text != null) text.text = recipe.recipeName;
            }
        }
    }
}
