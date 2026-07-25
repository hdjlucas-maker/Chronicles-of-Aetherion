using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Aetherion.Quest;

namespace Aetherion.UI
{
    public class QuestLogUI : MonoBehaviour
    {
        public static QuestLogUI Instance { get; private set; }

        [Header("Panel")]
        [SerializeField] private GameObject _questLogPanel;
        [SerializeField] private Transform _questListContainer;
        [SerializeField] private GameObject _questListItemPrefab;

        [Header("Category Tabs")]
        [SerializeField] private Button _tabMain;
        [SerializeField] private Button _tabSide;
        [SerializeField] private Button _tabDaily;
        [SerializeField] private Button _tabWorld;
        [SerializeField] private Button _tabHidden;

        [Header("Quest Detail")]
        [SerializeField] private TextMeshProUGUI _questNameText;
        [SerializeField] private TextMeshProUGUI _questDescriptionText;
        [SerializeField] private TextMeshProUGUI _questObjectivesText;
        [SerializeField] private TextMeshProUGUI _questRewardsText;
        [SerializeField] private Button _trackButton;
        [SerializeField] private Button _abandonButton;

        [Header("Close")]
        [SerializeField] private Button _closeButton;

        private QuestCategory _currentCategory = QuestCategory.Main;
        private QuestData _selectedQuest;
        private List<GameObject> _questItems = new();

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            _tabMain?.onClick.AddListener(() => SetCategory(QuestCategory.Main));
            _tabSide?.onClick.AddListener(() => SetCategory(QuestCategory.Side));
            _tabDaily?.onClick.AddListener(() => SetCategory(QuestCategory.Daily));
            _tabWorld?.onClick.AddListener(() => SetCategory(QuestCategory.World));
            _tabHidden?.onClick.AddListener(() => SetCategory(QuestCategory.Hidden));
            _trackButton?.onClick.AddListener(TrackSelected);
            _abandonButton?.onClick.AddListener(AbandonSelected);
            _closeButton?.onClick.AddListener(CloseQuestLog);
            _questLogPanel?.SetActive(false);
        }

        public void OpenQuestLog()
        {
            _questLogPanel?.SetActive(true);
            Time.timeScale = 0f;
            RefreshQuestList();
        }

        public void CloseQuestLog()
        {
            _questLogPanel?.SetActive(false);
            Time.timeScale = 1f;
        }

        private void SetCategory(QuestCategory cat)
        {
            _currentCategory = cat;
            RefreshQuestList();
        }

        private void RefreshQuestList()
        {
            foreach (var item in _questItems) Destroy(item);
            _questItems.Clear();

            var qs = FindObjectOfType<QuestSystem>();
            if (qs == null) return;

            var quests = qs.GetQuestsByCategory(_currentCategory);
            foreach (var quest in quests)
            {
                var item = Instantiate(_questListItemPrefab, _questListContainer);
                _questItems.Add(item);
                var text = item.GetComponentInChildren<TextMeshProUGUI>();
                if (text != null) text.text = $"{quest.questName} [{quest.status}]";
                var btn = item.GetComponent<Button>();
                var capturedQuest = quest;
                btn?.onClick.AddListener(() => SelectQuest(capturedQuest));
            }
        }

        private void SelectQuest(QuestData quest)
        {
            _selectedQuest = quest;
            if (_questNameText != null)        _questNameText.text        = quest.questName;
            if (_questDescriptionText != null) _questDescriptionText.text = quest.description;

            // Objectives
            if (_questObjectivesText != null)
            {
                string obj = "";
                foreach (var o in quest.objectives)
                    obj += $"{(o.isCompleted ? "✓" : "○")} {o.description} ({o.currentCount}/{o.requiredCount})\n";
                _questObjectivesText.text = obj;
            }

            // Rewards
            if (_questRewardsText != null)
                _questRewardsText.text = $"XP: {quest.rewardXP}\nOuro: {quest.rewardGold}g\nItens: {quest.rewardItems?.Count ?? 0}";

            bool isActive = quest.status == QuestStatus.Active;
            _trackButton?.gameObject.SetActive(isActive);
            _abandonButton?.gameObject.SetActive(isActive && quest.questCategory != QuestCategory.Main);
        }

        private void TrackSelected()
        {
            if (_selectedQuest == null) return;
            FindObjectOfType<QuestSystem>()?.SetTrackedQuest(_selectedQuest.questId);
            HUDController.Instance?.ShowNotification($"Rastreando: {_selectedQuest.questName}");
        }

        private void AbandonSelected()
        {
            if (_selectedQuest == null) return;
            FindObjectOfType<QuestSystem>()?.AbandonQuest(_selectedQuest.questId);
            RefreshQuestList();
        }
    }
}
