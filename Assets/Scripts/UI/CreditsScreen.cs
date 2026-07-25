// Chronicles of Aetherion — CreditsScreen.cs
// Tela de créditos com destaque para Lucas.dev e link para portfólio
// Criado por Lucas.dev | https://lucascorrea-portfolio.vercel.app/

using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Aetherion.UI
{
    public class CreditsScreen : MonoBehaviour
    {
        [Header("UI — Títulos")]
        [SerializeField] private TextMeshProUGUI _gameTitleText;
        [SerializeField] private TextMeshProUGUI _gameSubtitleText;
        [SerializeField] private TextMeshProUGUI _versionText;

        [Header("UI — Criador")]
        [SerializeField] private TextMeshProUGUI _creatorLabel;
        [SerializeField] private TextMeshProUGUI _creatorName;
        [SerializeField] private TextMeshProUGUI _portfolioUrl;
        [SerializeField] private Button          _portfolioButton;

        [Header("UI — Scroll")]
        [SerializeField] private RectTransform _creditsContainer;
        [SerializeField] private Button        _closeButton;
        [SerializeField] private Button        _skipButton;

        [Header("Configuração")]
        [SerializeField] private float _scrollSpeed = 60f;
        [SerializeField] private float _endPause    = 3f;

        private Coroutine _scrollCoroutine;

        private void Start()
        {
            // Preencher dados dos créditos
            if (_gameTitleText)    _gameTitleText.text    = Core.GameManager.GAME_TITLE;
            if (_gameSubtitleText) _gameSubtitleText.text = $"\"{Core.GameManager.GAME_SUBTITLE}\"";
            if (_versionText)      _versionText.text      = $"Versão {Core.GameManager.GAME_VERSION}";
            if (_creatorLabel)     _creatorLabel.text     = "Criado por";
            if (_creatorName)      _creatorName.text      = Core.GameManager.CREATOR_NAME;
            if (_portfolioUrl)     _portfolioUrl.text     = Core.GameManager.CREATOR_URL;

            // Botões
            _portfolioButton?.onClick.AddListener(OpenPortfolio);
            _closeButton?.onClick.AddListener(Close);
            _skipButton?.onClick.AddListener(SkipToEnd);

            // Iniciar scroll
            _scrollCoroutine = StartCoroutine(ScrollCredits());
        }

        private IEnumerator ScrollCredits()
        {
            if (_creditsContainer == null) yield break;

            float startY = _creditsContainer.anchoredPosition.y;
            float endY   = startY + _creditsContainer.rect.height + Screen.height;

            while (_creditsContainer.anchoredPosition.y < endY)
            {
                _creditsContainer.anchoredPosition += Vector2.up * _scrollSpeed * Time.unscaledDeltaTime;
                yield return null;
            }

            yield return new WaitForSecondsRealtime(_endPause);
            Close();
        }

        private void SkipToEnd()
        {
            if (_scrollCoroutine != null) StopCoroutine(_scrollCoroutine);
            if (_creditsContainer != null)
            {
                float endY = _creditsContainer.anchoredPosition.y + _creditsContainer.rect.height + Screen.height;
                _creditsContainer.anchoredPosition = new Vector2(0, endY);
            }
            StartCoroutine(DelayedClose());
        }

        private IEnumerator DelayedClose()
        {
            yield return new WaitForSecondsRealtime(_endPause);
            Close();
        }

        private void OpenPortfolio()
        {
            Application.OpenURL(Core.GameManager.CREATOR_URL);
        }

        private void Close()
        {
            Core.GameManager.Instance?.GoToMainMenu();
            gameObject.SetActive(false);
        }

        // Pular com toque
        private void Update()
        {
            if (Input.touchCount > 0 && Input.GetTouch(0).tapCount == 2)
                SkipToEnd();
        }
    }
}
