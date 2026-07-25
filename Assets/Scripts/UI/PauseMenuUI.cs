using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Aetherion.Save;

namespace Aetherion.UI
{
    public class PauseMenuUI : MonoBehaviour
    {
        public static PauseMenuUI Instance { get; private set; }

        [Header("Panels")]
        [SerializeField] private GameObject _pausePanel;
        [SerializeField] private GameObject _settingsPanel;
        [SerializeField] private GameObject _confirmQuitPanel;

        [Header("Buttons")]
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _saveButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _mainMenuButton;
        [SerializeField] private Button _quitButton;
        [SerializeField] private Button _confirmQuitYes;
        [SerializeField] private Button _confirmQuitNo;

        [Header("Save Feedback")]
        [SerializeField] private TextMeshProUGUI _saveStatusText;

        private bool _isPaused;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            _resumeButton?.onClick.AddListener(Resume);
            _saveButton?.onClick.AddListener(SaveGame);
            _settingsButton?.onClick.AddListener(OpenSettings);
            _mainMenuButton?.onClick.AddListener(GoToMainMenu);
            _quitButton?.onClick.AddListener(ShowQuitConfirm);
            _confirmQuitYes?.onClick.AddListener(QuitGame);
            _confirmQuitNo?.onClick.AddListener(() => { _confirmQuitPanel?.SetActive(false); });

            _pausePanel?.SetActive(false);
        }

        private void Update()
        {
            // Android back button
            if (Input.GetKeyDown(KeyCode.Escape))
                TogglePause();
        }

        public void TogglePause()
        {
            if (_isPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            _isPaused = true;
            Time.timeScale = 0f;
            _pausePanel?.SetActive(true);
            MobileControls.Instance?.SetControlsVisible(false);
        }

        public void Resume()
        {
            _isPaused = false;
            Time.timeScale = 1f;
            _pausePanel?.SetActive(false);
            _settingsPanel?.SetActive(false);
            _confirmQuitPanel?.SetActive(false);
            MobileControls.Instance?.SetControlsVisible(true);
        }

        private void SaveGame()
        {
            SaveSystem.Instance?.SaveGame();
            if (_saveStatusText != null)
            {
                _saveStatusText.text = "Jogo salvo!";
                Invoke(nameof(ClearSaveStatus), 2f);
            }
        }

        private void ClearSaveStatus()
        {
            if (_saveStatusText != null) _saveStatusText.text = "";
        }

        private void OpenSettings()
        {
            _settingsPanel?.SetActive(true);
        }

        private void GoToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenuScene");
        }

        private void ShowQuitConfirm() => _confirmQuitPanel?.SetActive(true);

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public bool IsPaused => _isPaused;
    }
}
