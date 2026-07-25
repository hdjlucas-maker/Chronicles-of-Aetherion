using System.Collections.Generic;
using UnityEngine;
using Aetherion.Core;
using Aetherion.NPC;

namespace Aetherion.UI
{
    /// <summary>
    /// Central UI manager. Controls all UI panels and HUD elements.
    /// Designed for mobile with touch-friendly layouts.
    /// </summary>
    public class UIManager : AetherionSystem<UIManager>
    {
        [Header("Panels")]
        [SerializeField] private GameObject _hudPanel;
        [SerializeField] private GameObject _inventoryPanel;
        [SerializeField] private GameObject _craftingPanel;
        [SerializeField] private GameObject _dialoguePanel;
        [SerializeField] private GameObject _mapPanel;
        [SerializeField] private GameObject _questLogPanel;
        [SerializeField] private GameObject _pauseMenuPanel;
        [SerializeField] private GameObject _settingsPanel;
        [SerializeField] private GameObject _mainMenuPanel;
        [SerializeField] private GameObject _loadingPanel;
        [SerializeField] private GameObject _deathPanel;
        [SerializeField] private GameObject _levelUpPanel;
        [SerializeField] private GameObject _achievementToastPanel;
        [SerializeField] private GameObject _buildModeIndicator;

        private Dictionary<string, GameObject> _panels = new();
        private Stack<string> _panelHistory = new();
        private string _currentPanel;

        protected override void Awake()
        {
            base.Awake();
            RegisterPanels();
        }

        private void RegisterPanels()
        {
            Register("HUD",         _hudPanel);
            Register("Inventory",   _inventoryPanel);
            Register("Crafting",    _craftingPanel);
            Register("Dialogue",    _dialoguePanel);
            Register("Map",         _mapPanel);
            Register("QuestLog",    _questLogPanel);
            Register("PauseMenu",   _pauseMenuPanel);
            Register("Settings",    _settingsPanel);
            Register("MainMenu",    _mainMenuPanel);
            Register("Loading",     _loadingPanel);
            Register("Death",       _deathPanel);
            Register("LevelUp",     _levelUpPanel);
            Register("Achievement", _achievementToastPanel);

            // Subscribe to events
            GameEvents.Subscribe<PlayerLevelUpEvent>(OnLevelUp);
            GameEvents.Subscribe<AchievementUnlockedEvent>(OnAchievementUnlocked);
            GameEvents.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void Register(string name, GameObject panel)
        {
            if (panel != null)
            {
                _panels[name] = panel;
                panel.SetActive(false);
            }
        }

        // ─── Panel Control ────────────────────────────────────────────────────
        public void ShowPanel(string panelName, bool hideOthers = false)
        {
            if (hideOthers) HideAllPanels();

            if (_panels.TryGetValue(panelName, out var panel))
            {
                panel.SetActive(true);
                _panelHistory.Push(panelName);
                _currentPanel = panelName;
            }
        }

        public void HidePanel(string panelName)
        {
            if (_panels.TryGetValue(panelName, out var panel))
                panel.SetActive(false);
        }

        public void HideAllPanels()
        {
            foreach (var kv in _panels)
                kv.Value?.SetActive(false);
        }

        public void GoBack()
        {
            if (_panelHistory.Count > 0)
            {
                HidePanel(_panelHistory.Pop());
                if (_panelHistory.Count > 0)
                    ShowPanel(_panelHistory.Peek());
            }
        }

        public bool IsPanelOpen(string name)
            => _panels.TryGetValue(name, out var p) && p != null && p.activeSelf;

        public bool IsAnyMenuOpen()
            => IsPanelOpen("Inventory") || IsPanelOpen("Crafting") || IsPanelOpen("Dialogue")
            || IsPanelOpen("Map") || IsPanelOpen("QuestLog") || IsPanelOpen("PauseMenu");

        // ─── Specific Panel Methods ───────────────────────────────────────────
        public void ShowHUD()         => ShowPanel("HUD");
        public void ShowInventory()   => ShowPanel("Inventory");
        public void ShowMap()         => ShowPanel("Map");
        public void ShowQuestLog()    => ShowPanel("QuestLog");
        public void ShowPauseMenu()   => ShowPanel("PauseMenu");
        public void ShowMainMenu()    => ShowPanel("MainMenu", true);
        public void ShowLoading()     => ShowPanel("Loading", true);
        public void HideLoading()     => HidePanel("Loading");

        public void ShowCraftingUI(string stationType)
        {
            ShowPanel("Crafting");
            _craftingPanel?.GetComponent<CraftingUI>()?.SetStation(stationType);
        }
 
        public void ToggleInventory()
        {
            if (IsPanelOpen("Inventory"))
                HidePanel("Inventory");
            else
                ShowPanel("Inventory");
        }
 
        public void SetBuildModeIndicator(bool active)
        {
            if (_buildModeIndicator != null)
                _buildModeIndicator.SetActive(active);
        }
 
        public void ShowDialogueUI(bool show)
        {
            if (show) ShowPanel("Dialogue");
            else HidePanel("Dialogue");
        }

        public void UpdateDialogueNode(NPC.DialogueData dialogue, NPC.DialogueNode node)
        {
            _dialoguePanel?.GetComponent<DialogueUI>()?.UpdateNode(dialogue, node);
        }

        // ─── Event Handlers ───────────────────────────────────────────────────
        private void OnLevelUp(PlayerLevelUpEvent evt)
        {
            ShowPanel("LevelUp");
            _levelUpPanel?.GetComponent<LevelUpUI>()?.Show(evt.NewLevel, evt.ClassName);
        }

        private void OnAchievementUnlocked(AchievementUnlockedEvent evt)
        {
            var ach = ServiceLocator.Get<Achievements.AchievementSystem>()?.GetAchievement(evt.AchievementId);
            if (ach != null)
                _achievementToastPanel?.GetComponent<AchievementToastUI>()?.Show(ach);
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            ShowPanel("Death", true);
        }

        private void OnDestroy()
        {
            GameEvents.Unsubscribe<PlayerLevelUpEvent>(OnLevelUp);
            GameEvents.Unsubscribe<AchievementUnlockedEvent>(OnAchievementUnlocked);
            GameEvents.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
        }
    }

}
