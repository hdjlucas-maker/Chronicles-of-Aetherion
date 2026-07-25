using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using Aetherion.Inventory;
using Aetherion.RPG;

namespace Aetherion.UI
{
    public class InventoryUI : MonoBehaviour
    {
        public static InventoryUI Instance { get; private set; }

        [Header("Panels")]
        [SerializeField] private GameObject _inventoryPanel;
        [SerializeField] private Transform _gridContainer;
        [SerializeField] private GameObject _itemSlotPrefab;

        [Header("Filters")]
        [SerializeField] private Button _filterAllBtn;
        [SerializeField] private Button _filterWeaponsBtn;
        [SerializeField] private Button _filterArmorBtn;
        [SerializeField] private Button _filterConsumablesBtn;
        [SerializeField] private Button _filterMaterialsBtn;

        [Header("Sort")]
        [SerializeField] private Button _sortByNameBtn;
        [SerializeField] private Button _sortByRarityBtn;
        [SerializeField] private Button _sortByTypeBtn;

        [Header("Tooltip")]
        [SerializeField] private GameObject _tooltipPanel;
        [SerializeField] private TextMeshProUGUI _tooltipName;
        [SerializeField] private TextMeshProUGUI _tooltipDescription;
        [SerializeField] private TextMeshProUGUI _tooltipStats;
        [SerializeField] private TextMeshProUGUI _tooltipRarity;
        [SerializeField] private Image _tooltipIcon;

        [Header("Equipment Slots")]
        [SerializeField] private Image[] _equipmentSlotImages = new Image[10];

        [Header("Close")]
        [SerializeField] private Button _closeButton;

        private List<InventorySlotUI> _slotUIs = new();
        private ItemType _currentFilter = ItemType.None;
        private bool _isOpen;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            _filterAllBtn?.onClick.AddListener(() => SetFilter(ItemType.None));
            _filterWeaponsBtn?.onClick.AddListener(() => SetFilter(ItemType.Weapon));
            _filterArmorBtn?.onClick.AddListener(() => SetFilter(ItemType.Chestplate));
            _filterConsumablesBtn?.onClick.AddListener(() => SetFilter(ItemType.Consumable));
            _filterMaterialsBtn?.onClick.AddListener(() => SetFilter(ItemType.Material));
            _sortByNameBtn?.onClick.AddListener(() => SortInventory("name"));
            _sortByRarityBtn?.onClick.AddListener(() => SortInventory("rarity"));
            _sortByTypeBtn?.onClick.AddListener(() => SortInventory("type"));
            _closeButton?.onClick.AddListener(CloseInventory);
            _inventoryPanel?.SetActive(false);
            _tooltipPanel?.SetActive(false);

            var inv = FindObjectOfType<InventorySystem>();
            if (inv != null) inv.OnInventoryChanged += RefreshUI;
        }

        public void ToggleInventory()
        {
            if (_isOpen) CloseInventory();
            else OpenInventory();
        }

        public void OpenInventory()
        {
            _isOpen = true;
            _inventoryPanel?.SetActive(true);
            Time.timeScale = 0f;
            RefreshUI();
        }

        public void CloseInventory()
        {
            _isOpen = false;
            _inventoryPanel?.SetActive(false);
            _tooltipPanel?.SetActive(false);
            Time.timeScale = 1f;
        }

        private void RefreshUI()
        {
            if (!_isOpen) return;
            ClearSlots();

            var inv = FindObjectOfType<InventorySystem>();
            if (inv == null) return;

            var items = inv.GetAllItems();
            foreach (var item in items)
            {
                if (_currentFilter != ItemType.None && item.itemData?.itemType != _currentFilter) continue;
                CreateSlot(item);
            }
        }

        private void CreateSlot(InventoryItem item)
        {
            if (_gridContainer == null || _itemSlotPrefab == null) return;
            var slot = Instantiate(_itemSlotPrefab, _gridContainer);
            var slotUI = slot.GetComponent<InventorySlotUI>();
            if (slotUI != null)
            {
                slotUI.Setup(item, ShowTooltip, HideTooltip);
                _slotUIs.Add(slotUI);
            }
        }

        private void ClearSlots()
        {
            foreach (var s in _slotUIs) if (s != null) Destroy(s.gameObject);
            _slotUIs.Clear();
        }

        private void SetFilter(ItemType type)
        {
            _currentFilter = type;
            RefreshUI();
        }

        private void SortInventory(string by)
        {
            var inv = FindObjectOfType<InventorySystem>();
            inv?.SortItems(by);
            RefreshUI();
        }

        public void ShowTooltip(ItemData item, Vector2 screenPos)
        {
            if (_tooltipPanel == null || item == null) return;
            _tooltipPanel.SetActive(true);
            if (_tooltipName != null)        _tooltipName.text        = item.itemName;
            if (_tooltipDescription != null) _tooltipDescription.text = item.description;
            if (_tooltipRarity != null)      _tooltipRarity.text      = LootTable.GetRarityName(item.rarity);
            if (_tooltipRarity != null)      _tooltipRarity.color     = LootTable.GetRarityColor(item.rarity);
            if (_tooltipIcon != null)        _tooltipIcon.sprite      = item.icon;

            // Build stats text
            if (_tooltipStats != null && item.statModifiers != null)
            {
                string stats = "";
                foreach (var mod in item.statModifiers)
                {
                    if (mod.flatBonus != 0)    stats += $"+{mod.flatBonus} {mod.statName}\n";
                    if (mod.percentBonus != 0) stats += $"+{mod.percentBonus}% {mod.statName}\n";
                }
                _tooltipStats.text = stats;
            }

            // Position tooltip near touch
            var rt = _tooltipPanel.GetComponent<RectTransform>();
            if (rt != null) rt.position = screenPos + new Vector2(10f, -10f);
        }

        public void HideTooltip() => _tooltipPanel?.SetActive(false);
    }

    // ─── Inventory Slot UI ───────────────────────────────────────────────────

    public class InventorySlotUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _quantityText;
        [SerializeField] private Image _rarityBorder;

        private InventoryItem _item;
        private System.Action<ItemData, Vector2> _onShowTooltip;
        private System.Action _onHideTooltip;

        public void Setup(InventoryItem item, System.Action<ItemData, Vector2> showTooltip, System.Action hideTooltip)
        {
            _item = item;
            _onShowTooltip = showTooltip;
            _onHideTooltip = hideTooltip;

            if (_icon != null && item.itemData?.icon != null) _icon.sprite = item.itemData.icon;
            if (_quantityText != null) _quantityText.text = item.quantity > 1 ? item.quantity.ToString() : "";
            if (_rarityBorder != null && item.itemData != null)
                _rarityBorder.color = LootTable.GetRarityColor(item.itemData.rarity);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                // Use or equip item
                var inv = FindObjectOfType<InventorySystem>();
                inv?.UseItem(_item.itemData.itemId);
            }
        }

        public void OnPointerEnter(PointerEventData eventData) =>
            _onShowTooltip?.Invoke(_item.itemData, eventData.position);

        public void OnPointerExit(PointerEventData eventData) => _onHideTooltip?.Invoke();
    }
}
