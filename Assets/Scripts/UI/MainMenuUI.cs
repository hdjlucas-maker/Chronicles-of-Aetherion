using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Aetherion.Core;
using Aetherion.Save;

namespace Aetherion.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject _mainPanel;
        [SerializeField] private GameObject _settingsPanel;
        [SerializeField] private GameObject _creditsPanel;
        [SerializeField] private GameObject _loadGamePanel;
        [SerializeField] private GameObject _newGamePanel;

        [Header("Main Buttons")]
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _newGameButton;
        [SerializeField] private Button _loadGameButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _creditsButton;
        [SerializeField] private Button _quitButton;

        [Header("Title")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _subtitleText;
        [SerializeField] private TextMeshProUGUI _versionText;

        [Header("Credits Panel")]
        [SerializeField] private TextMeshProUGUI _creditsText;
        [SerializeField] private Button _creditsPortfolioButton;
        [SerializeField] private Button _creditsCloseButton;

        [Header("Load Game Panel")]
        [SerializeField] private Transform _saveSlotContainer;
        [SerializeField] private GameObject _saveSlotPrefab;

        [Header("New Game Panel")]
        [SerializeField] private TMP_InputField _playerNameInput;
        [SerializeField] private Button _startNewGameButton;
        [SerializeField] private Button _cancelNewGameButton;

        [Header("Transition")]
        [SerializeField] private CanvasGroup _fadeGroup;
        [SerializeField] private float _fadeTime = 1f;

        private void Start()
        {
            SetupUI();
            SetupButtons();
            CheckContinueAvailable();
        }

        private void SetupUI()
        {
            if (_titleText    != null) _titleText.text    = "Chronicles of Aetherion";
            if (_subtitleText != null) _subtitleText.text = "Crônicas do Reino das Sombras";
            if (_versionText  != null) _versionText.text  = $"v{Application.version} | {GameManager.CREATOR_NAME}";

            if (_creditsText != null)
                _creditsText.text =
                    "<b>Chronicles of Aetherion</b>\n" +
                    "Crônicas do Reino das Sombras\n\n" +
                    "<b>Criado por:</b>\n" +
                    $"{GameManager.CREATOR_NAME}\n\n" +
                    "<b>Portfólio:</b>\n" +
                    $"{GameManager.CREATOR_URL}\n\n" +
                    "<b>Engine:</b> Unity 6 (URP)\n" +
                    "<b>Plataforma:</b> Android 10+\n\n" +
                    "<i>\"O destino do mundo está, mais uma vez,\nnas mãos de um único aventureiro.\"</i>\n\n" +
                    "Agradecimentos especiais a todos os\njogadores que embarcaram nesta aventura.";
        }

        private void SetupButtons()
        {
            _continueButton?.onClick.AddListener(OnContinue);
            _newGameButton?.onClick.AddListener(OnNewGame);
            _loadGameButton?.onClick.AddListener(OnLoadGame);
            _settingsButton?.onClick.AddListener(OnSettings);
            _creditsButton?.onClick.AddListener(OnCredits);
            _quitButton?.onClick.AddListener(OnQuit);
            _creditsCloseButton?.onClick.AddListener(() => ShowPanel(_mainPanel));
            _creditsPortfolioButton?.onClick.AddListener(() => Application.OpenURL(GameManager.CREATOR_URL));
            _startNewGameButton?.onClick.AddListener(OnStartNewGame);
            _cancelNewGameButton?.onClick.AddListener(() => ShowPanel(_mainPanel));
        }

        private void CheckContinueAvailable()
        {
            bool hasSave = SaveSystem.Instance != null && SaveSystem.Instance.HasSave;
            if (_continueButton != null) _continueButton.interactable = hasSave;
        }

        // ─── Button Handlers ─────────────────────────────────────────────────

        private void OnContinue()
        {
            GameManager.Instance?.LoadGame("slot_01");
            StartCoroutine(LoadScene("GameScene"));
        }

        private void OnNewGame() => ShowPanel(_newGamePanel);

        private void OnStartNewGame()
        {
            string playerName = _playerNameInput != null && !string.IsNullOrEmpty(_playerNameInput.text)
                ? _playerNameInput.text : "Aventureiro";
            GameManager.Instance?.StartNewGame(playerName);
            StartCoroutine(LoadScene("GameScene"));
        }

        private void OnLoadGame()
        {
            ShowPanel(_loadGamePanel);
            PopulateSaveSlots();
        }

        private void OnSettings() => ShowPanel(_settingsPanel);
        private void OnCredits()  => ShowPanel(_creditsPanel);

        private void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ─── Save Slots ──────────────────────────────────────────────────────

        private void PopulateSaveSlots()
        {
            if (_saveSlotContainer == null || _saveSlotPrefab == null) return;
            foreach (Transform child in _saveSlotContainer) Destroy(child.gameObject);

            var saves = SaveSystem.Instance?.GetAllSaveSlots();
            if (saves == null) return;

            foreach (var save in saves)
            {
                var slot = Instantiate(_saveSlotPrefab, _saveSlotContainer);
                var slotUI = slot.GetComponent<SaveSlotUI>();
                slotUI?.Setup(save, () => LoadSave(save.slotId));
            }
        }

        private void LoadSave(int slotId)
        {
            GameManager.Instance?.LoadGame($"slot_{slotId:D2}");
            StartCoroutine(LoadScene("GameScene"));
        }

        // ─── Panel Management ────────────────────────────────────────────────

        private void ShowPanel(GameObject panel)
        {
            _mainPanel?.SetActive(panel == _mainPanel);
            _settingsPanel?.SetActive(panel == _settingsPanel);
            _creditsPanel?.SetActive(panel == _creditsPanel);
            _loadGamePanel?.SetActive(panel == _loadGamePanel);
            _newGamePanel?.SetActive(panel == _newGamePanel);
        }

        // ─── Scene Loading ───────────────────────────────────────────────────

        private IEnumerator LoadScene(string sceneName)
        {
            if (_fadeGroup != null)
            {
                float t = 0f;
                while (t < _fadeTime)
                {
                    t += Time.deltaTime;
                    _fadeGroup.alpha = t / _fadeTime;
                    yield return null;
                }
            }
            SceneManager.LoadScene(sceneName);
        }
    }

    // Stub for save slot UI
    public class SaveSlotUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _slotText;
        [SerializeField] private Button _loadButton;
        public void Setup(SaveSlotInfo info, System.Action onLoad)
        {
            if (_slotText != null) _slotText.text = $"Slot {info.slotId} — {info.playerName} — Nv.{info.playerLevel}";
            _loadButton?.onClick.AddListener(() => onLoad?.Invoke());
        }
    }
}
