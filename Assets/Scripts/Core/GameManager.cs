// ============================================================
// Chronicles of Aetherion — "Crônicas do Reino das Sombras"
// GameManager.cs — Singleton central do jogo
// Criado por Lucas.dev | https://lucascorrea-portfolio.vercel.app/
// Unity 6 · URP · Android 10+ · C#
// ============================================================

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aetherion.Core
{
    public enum GameState
    {
        Boot, SplashScreen, MainMenu, Loading,
        Playing, Paused, Cutscene, GameOver, Credits
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        // Créditos obrigatórios
        public const string GAME_TITLE    = "Chronicles of Aetherion";
        public const string GAME_SUBTITLE = "Crônicas do Reino das Sombras";
        public const string CREATOR_NAME  = "Lucas.dev";
        public const string CREATOR_URL   = "https://lucascorrea-portfolio.vercel.app/";
        public const string GAME_VERSION  = "0.1.0-alpha";

        [Header("Estado")]
        [SerializeField] private GameState _currentState = GameState.Boot;
        public GameState CurrentState => _currentState;

        public static event Action<GameState> OnStateChanged;
        public static event Action OnGamePaused;
        public static event Action OnGameResumed;

        [Header("Mobile")]
        [SerializeField] private int _targetFrameRate = 60;
        [SerializeField] private bool _keepScreenOn   = true;

        private float _totalPlayTime;
        public float TotalPlayTime => _totalPlayTime;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            ApplyMobileSettings();
            GameEvents.Initialize();
            Debug.Log($"[GameManager] {GAME_TITLE} — {GAME_SUBTITLE} v{GAME_VERSION}");
            Debug.Log($"[GameManager] Criado por {CREATOR_NAME} | {CREATOR_URL}");
        }

        private void Start() => StartCoroutine(InitializeSystems());

        private void Update()
        {
            if (_currentState == GameState.Playing)
                _totalPlayTime += Time.deltaTime;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && _currentState == GameState.Playing) PauseGame();
        }

        private IEnumerator InitializeSystems()
        {
            SetState(GameState.Boot);
            yield return new WaitForSeconds(0.1f);
            SetState(GameState.SplashScreen);
        }

        private void ApplyMobileSettings()
        {
            Application.targetFrameRate = _targetFrameRate;
            Screen.sleepTimeout = _keepScreenOn ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
#if UNITY_ANDROID
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 2;
#endif
        }

        public void SetState(GameState newState)
        {
            if (_currentState == newState) return;
            var prev = _currentState;
            _currentState = newState;
            OnStateChanged?.Invoke(newState);
            GameEvents.Publish(GameEventType.GameStateChanged, newState);
            Debug.Log($"[GameManager] Estado: {prev} → {newState}");
        }

        public void StartNewGame()
        {
            SetState(GameState.Loading);
            StartCoroutine(LoadGameScene("World_01"));
        }

        public void StartNewGame(string playerName)
        {
            // Player name is currently stored elsewhere or can be used by the save system in future.
            StartNewGame();
        }

        public void LoadGame(string saveSlot)
        {
            SetState(GameState.Loading);
            GameEvents.Publish(GameEventType.LoadGameRequested, saveSlot);
            StartCoroutine(LoadGameScene("World_01"));
        }

        public void PauseGame()
        {
            if (_currentState != GameState.Playing) return;
            SetState(GameState.Paused);
            Time.timeScale = 0f;
            OnGamePaused?.Invoke();
        }

        public void ResumeGame()
        {
            if (_currentState != GameState.Paused) return;
            SetState(GameState.Playing);
            Time.timeScale = 1f;
            OnGameResumed?.Invoke();
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            SetState(GameState.MainMenu);
            SceneManager.LoadScene("MainMenu");
        }

        public void ShowCredits()
        {
            SetState(GameState.Credits);
            GameEvents.Publish(GameEventType.CreditsRequested, null);
        }

        public void QuitGame()
        {
            GameEvents.Publish(GameEventType.GameQuit, null);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private IEnumerator LoadGameScene(string sceneName)
        {
            GameEvents.Publish(GameEventType.LoadingStarted, sceneName);
            var op = SceneManager.LoadSceneAsync(sceneName);
            op.allowSceneActivation = false;
            while (op.progress < 0.9f)
            {
                GameEvents.Publish(GameEventType.LoadingProgress, op.progress);
                yield return null;
            }
            GameEvents.Publish(GameEventType.LoadingProgress, 1f);
            yield return new WaitForSeconds(0.5f);
            op.allowSceneActivation = true;
            yield return new WaitUntil(() => op.isDone);
            SetState(GameState.Playing);
            GameEvents.Publish(GameEventType.LoadingFinished, sceneName);
        }
    }
}
