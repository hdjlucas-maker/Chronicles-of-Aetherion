using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Aetherion.NPC;

namespace Aetherion.UI
{
    public class DialogueUI : MonoBehaviour
    {
        public static DialogueUI Instance { get; private set; }

        [Header("Dialogue Panel")]
        [SerializeField] private GameObject _dialoguePanel;
        [SerializeField] private Image _npcPortrait;
        [SerializeField] private TextMeshProUGUI _npcNameText;
        [SerializeField] private TextMeshProUGUI _dialogueText;
        [SerializeField] private Button _skipButton;
        [SerializeField] private Button _nextButton;

        [Header("Response Options")]
        [SerializeField] private Transform _optionsContainer;
        [SerializeField] private GameObject _optionButtonPrefab;

        [Header("Typing Effect")]
        [SerializeField] private float _typingSpeed = 0.04f;
        [SerializeField] private bool _enableTypingEffect = true;

        private DialogueData _currentDialogue;
        private DialogueNode _currentNode;
        private Coroutine _typingCoroutine;
        private bool _isTyping;
        private List<GameObject> _optionButtons = new();

        public event Action OnDialogueStarted;
        public event Action OnDialogueEnded;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            _skipButton?.onClick.AddListener(OnSkipOrNext);
            _nextButton?.onClick.AddListener(OnSkipOrNext);
            _dialoguePanel?.SetActive(false);
        }

        // ─── Start Dialogue ──────────────────────────────────────────────────

        public void StartDialogue(DialogueData dialogue, Sprite npcPortrait = null, string npcName = "")
        {
            if (dialogue == null) return;
            _currentDialogue = dialogue;

            _dialoguePanel?.SetActive(true);
            if (_npcPortrait != null) { _npcPortrait.sprite = npcPortrait; _npcPortrait.enabled = npcPortrait != null; }
            if (_npcNameText != null) _npcNameText.text = npcName;

            // Pause game
            Time.timeScale = 0f;
            MobileControls.Instance?.SetControlsVisible(false);

            OnDialogueStarted?.Invoke();
            ShowNode(dialogue.GetStartNode());
        }
 
        public void UpdateNode(DialogueData dialogue, DialogueNode node)
        {
            if (dialogue == null || node == null) return;
            _currentDialogue = dialogue;
            _currentNode = node;
            _dialoguePanel?.SetActive(true);
            ShowNode(node);
        }
 
        // ─── Node Display ────────────────────────────────────────────────────

        private void ShowNode(DialogueNode node)
        {
            if (node == null) { EndDialogue(); return; }
            _currentNode = node;

            // Clear options
            ClearOptions();

            // Show text
            if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
            if (_enableTypingEffect)
                _typingCoroutine = StartCoroutine(TypeText(node.text));
            else
            {
                if (_dialogueText != null) _dialogueText.text = node.text;
                ShowOptions(node);
            }
        }

        private IEnumerator TypeText(string text)
        {
            _isTyping = true;
            if (_dialogueText != null) _dialogueText.text = "";
            _nextButton?.gameObject.SetActive(false);

            foreach (char c in text)
            {
                if (_dialogueText != null) _dialogueText.text += c;
                yield return new WaitForSecondsRealtime(_typingSpeed);
            }

            _isTyping = false;
            ShowOptions(_currentNode);
        }

        private void ShowOptions(DialogueNode node)
        {
            if (node.responses == null || node.responses.Count == 0)
            {
                // No options — show Next/End button
                _nextButton?.gameObject.SetActive(true);
                return;
            }

            _nextButton?.gameObject.SetActive(false);
            foreach (var response in node.responses)
            {
                if (!response.IsAvailable()) continue;
                var btn = Instantiate(_optionButtonPrefab, _optionsContainer);
                _optionButtons.Add(btn);
                var btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null) btnText.text = response.text;
                var btnComp = btn.GetComponent<Button>();
                var capturedResponse = response;
                btnComp?.onClick.AddListener(() => OnResponseSelected(capturedResponse));
            }
        }

        // ─── Interaction ─────────────────────────────────────────────────────

        private void OnSkipOrNext()
        {
            if (_isTyping)
            {
                // Skip typing — show full text immediately
                if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
                _isTyping = false;
                if (_dialogueText != null) _dialogueText.text = _currentNode?.text ?? "";
                ShowOptions(_currentNode);
            }
            else
            {
                // Advance to next node (if no options)
                if (_currentNode?.nextNodeId != null)
                    ShowNode(_currentDialogue.GetNode(_currentNode.nextNodeId));
                else
                    EndDialogue();
            }
        }

        private void OnResponseSelected(DialogueResponse response)
        {
            // Execute response effects
            response.Execute();

            // Advance to next node
            if (!string.IsNullOrEmpty(response.nextNodeId))
                ShowNode(_currentDialogue.GetNode(response.nextNodeId));
            else
                EndDialogue();
        }

        // ─── End Dialogue ────────────────────────────────────────────────────

        public void EndDialogue()
        {
            _dialoguePanel?.SetActive(false);
            Time.timeScale = 1f;
            MobileControls.Instance?.SetControlsVisible(true);
            _currentDialogue = null;
            _currentNode = null;
            ClearOptions();
            OnDialogueEnded?.Invoke();
        }

        private void ClearOptions()
        {
            foreach (var btn in _optionButtons) Destroy(btn);
            _optionButtons.Clear();
        }
    }
}
