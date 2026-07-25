using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Aetherion.Player;
using Aetherion.Quest;

namespace Aetherion.UI
{
    public class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        [Header("Vital Bars")]
        [SerializeField] private Slider _healthBar;
        [SerializeField] private Slider _manaBar;
        [SerializeField] private Slider _staminaBar;
        [SerializeField] private TextMeshProUGUI _healthText;
        [SerializeField] private TextMeshProUGUI _manaText;
        [SerializeField] private TextMeshProUGUI _staminaText;

        [Header("Hotbar")]
        [SerializeField] private Transform _hotbarContainer;
        [SerializeField] private GameObject _hotbarSlotPrefab;
        [SerializeField] private int _hotbarSlots = 8;
        private HotbarSlot[] _hotbarSlotComponents;

        [Header("Quest Tracker")]
        [SerializeField] private TextMeshProUGUI _questTitle;
        [SerializeField] private TextMeshProUGUI _questObjective;
        [SerializeField] private GameObject _questTrackerPanel;

        [Header("Compass")]
        [SerializeField] private RawImage _compassImage;
        [SerializeField] private Transform _playerTransform;

        [Header("Minimap")]
        [SerializeField] private RawImage _minimapImage;
        [SerializeField] private Camera _minimapCamera;

        [Header("Notifications")]
        [SerializeField] private TextMeshProUGUI _notificationText;
        [SerializeField] private CanvasGroup _notificationGroup;

        [Header("Level / XP")]
        [SerializeField] private TextMeshProUGUI _levelText;
        [SerializeField] private Slider _xpBar;

        [Header("Gold")]
        [SerializeField] private TextMeshProUGUI _goldText;

        private PlayerStats _playerStats;
        private Coroutine _notificationCoroutine;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            _playerStats = FindObjectOfType<PlayerStats>();
            if (_playerStats != null)
            {
                _playerStats.OnHealthChanged  += UpdateHealthBar;
                _playerStats.OnManaChanged    += UpdateManaBar;
                _playerStats.OnStaminaChanged += UpdateStaminaBar;
                _playerStats.OnLevelUp        += UpdateLevel;
                _playerStats.OnGoldChanged    += UpdateGold;
            }

            var questSystem = FindObjectOfType<QuestSystem>();
            if (questSystem != null)
                questSystem.OnActiveQuestChanged += UpdateQuestTracker;

            InitHotbar();
        }

        private void Update()
        {
            UpdateCompass();
        }

        // ─── Vital Bars ──────────────────────────────────────────────────────

        private void UpdateHealthBar(float current, float max)
        {
            if (_healthBar != null) { _healthBar.maxValue = max; _healthBar.value = current; }
            if (_healthText != null) _healthText.text = $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }

        private void UpdateManaBar(float current, float max)
        {
            if (_manaBar != null) { _manaBar.maxValue = max; _manaBar.value = current; }
            if (_manaText != null) _manaText.text = $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }

        private void UpdateStaminaBar(float current, float max)
        {
            if (_staminaBar != null) { _staminaBar.maxValue = max; _staminaBar.value = current; }
            if (_staminaText != null) _staminaText.text = $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }

        // ─── Hotbar ──────────────────────────────────────────────────────────

        private void InitHotbar()
        {
            if (_hotbarContainer == null || _hotbarSlotPrefab == null) return;
            _hotbarSlotComponents = new HotbarSlot[_hotbarSlots];
            for (int i = 0; i < _hotbarSlots; i++)
            {
                var slot = Instantiate(_hotbarSlotPrefab, _hotbarContainer);
                _hotbarSlotComponents[i] = slot.GetComponent<HotbarSlot>();
                if (_hotbarSlotComponents[i] != null)
                    _hotbarSlotComponents[i].SetSlotIndex(i);
            }
        }

        public void SetHotbarItem(int slot, Sprite icon, int itemId)
        {
            if (_hotbarSlotComponents == null || slot >= _hotbarSlotComponents.Length) return;
            _hotbarSlotComponents[slot]?.SetItem(icon, itemId);
        }

        // ─── Quest Tracker ───────────────────────────────────────────────────

        private void UpdateQuestTracker(QuestData quest)
        {
            if (_questTrackerPanel == null) return;
            if (quest == null) { _questTrackerPanel.SetActive(false); return; }

            _questTrackerPanel.SetActive(true);
            if (_questTitle != null)     _questTitle.text = quest.questName;
            if (_questObjective != null) _questObjective.text = quest.GetCurrentObjectiveText();
        }

        // ─── Compass ─────────────────────────────────────────────────────────

        private void UpdateCompass()
        {
            if (_compassImage == null || _playerTransform == null) return;
            float yRot = _playerTransform.eulerAngles.y;
            _compassImage.uvRect = new Rect(yRot / 360f, 0f, 1f, 1f);
        }

        // ─── Level / XP ──────────────────────────────────────────────────────

        private void UpdateLevel(int level, float xp, float xpRequired)
        {
            if (_levelText != null) _levelText.text = $"Nv.{level}";
            if (_xpBar != null) { _xpBar.maxValue = xpRequired; _xpBar.value = xp; }
        }

        // ─── Gold ────────────────────────────────────────────────────────────

        private void UpdateGold(float gold)
        {
            if (_goldText != null) _goldText.text = $"{Mathf.FloorToInt(gold)}g";
        }

        // ─── Notifications ───────────────────────────────────────────────────

        public void ShowNotification(string message, float duration = 3f)
        {
            if (_notificationCoroutine != null) StopCoroutine(_notificationCoroutine);
            _notificationCoroutine = StartCoroutine(ShowNotificationCoroutine(message, duration));
        }

        private IEnumerator ShowNotificationCoroutine(string message, float duration)
        {
            if (_notificationText != null) _notificationText.text = message;
            if (_notificationGroup != null)
            {
                _notificationGroup.alpha = 1f;
                yield return new WaitForSeconds(duration);
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime;
                    _notificationGroup.alpha = 1f - t;
                    yield return null;
                }
                _notificationGroup.alpha = 0f;
            }
        }

        // ─── Visibility ──────────────────────────────────────────────────────

        public void SetHUDVisible(bool visible) => gameObject.SetActive(visible);
        public void SetCombatMode(bool inCombat) { /* pulse health bar, show stamina */ }
    }

    // ─── Hotbar Slot Helper ──────────────────────────────────────────────────

    public class HotbarSlot : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _slotNumber;
        private int _slotIndex;
        private int _itemId;

        public void SetSlotIndex(int idx)
        {
            _slotIndex = idx;
            if (_slotNumber != null) _slotNumber.text = (idx + 1).ToString();
        }

        public void SetItem(Sprite icon, int itemId)
        {
            _itemId = itemId;
            if (_icon != null) { _icon.sprite = icon; _icon.enabled = icon != null; }
        }

        public void OnTap()
        {
            // Use item in slot
            var inventory = FindObjectOfType<Aetherion.Inventory.InventorySystem>();
            inventory?.UseItem(_itemId);
        }
    }
}
