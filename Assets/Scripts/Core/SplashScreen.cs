// Chronicles of Aetherion — SplashScreen.cs
// Exibe logo, prólogo oficial e créditos Lucas.dev
// Criado por Lucas.dev | https://lucascorrea-portfolio.vercel.app/
using System.Collections; using UnityEngine; using UnityEngine.UI; using TMPro;
namespace Aetherion.Core {
    public class SplashScreen : MonoBehaviour {
        [Header("UI")]
        [SerializeField] private CanvasGroup _logoGroup;
        [SerializeField] private CanvasGroup _prologueGroup;
        [SerializeField] private CanvasGroup _creditsGroup;
        [SerializeField] private TextMeshProUGUI _prologueText;
        [SerializeField] private TextMeshProUGUI _creditsText;
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _subtitleText;
        [Header("Timing")]
        [SerializeField] private float _logoFadeTime = 1.5f;
        [SerializeField] private float _logoHoldTime = 2.0f;
        [SerializeField] private float _prologueFadeTime = 1.0f;
        [SerializeField] private float _prologueReadTime = 8.0f;
        [SerializeField] private float _creditsFadeTime = 0.8f;
        [SerializeField] private float _creditsHoldTime = 2.5f;

        private const string PROLOGUE =
            "Muito antes dos homens erguerem castelos e cidades, o mundo era governado por antigos reis, " +
            "magos e criaturas extraordinarias. Havia paz entre os povos, e os dragoes voavam livremente pelos ceus.\n\n" +
            "Mas, das profundezas da terra, surgiu um Senhor das Trevas. Seu exercito era formado por orcs, " +
            "trolls, aranhas gigantes e outras criaturas corrompidas.\n\n" +
            "Os sabios reuniram suas ultimas forcas para esconder reliquias capazes de derrotar a escuridao.\n\n" +
            "Muitos herois tentaram recuperar essas reliquias, mas nenhum retornou.\n\n" +
            "Agora, uma nova era comecou.\n\n" +
            "O destino do mundo esta, mais uma vez, nas maos de um unico aventureiro.";

        private void Start() {
            if (_titleText)    _titleText.text    = GameManager.GAME_TITLE;
            if (_subtitleText) _subtitleText.text = GameManager.GAME_SUBTITLE;
            if (_creditsText)  _creditsText.text  = $"Criado por {GameManager.CREATOR_NAME}\n{GameManager.CREATOR_URL}";
            if (_prologueText) _prologueText.text = PROLOGUE;
            SetAlpha(_logoGroup, 0f); SetAlpha(_prologueGroup, 0f); SetAlpha(_creditsGroup, 0f);
            StartCoroutine(PlaySplash());
        }

        private IEnumerator PlaySplash() {
            yield return Fade(_logoGroup, 0f, 1f, _logoFadeTime);
            yield return new WaitForSeconds(_logoHoldTime);
            yield return Fade(_logoGroup, 1f, 0f, _prologueFadeTime);
            yield return Fade(_prologueGroup, 0f, 1f, _prologueFadeTime);
            yield return new WaitForSeconds(_prologueReadTime);
            yield return Fade(_prologueGroup, 1f, 0f, _prologueFadeTime);
            yield return Fade(_creditsGroup, 0f, 1f, _creditsFadeTime);
            yield return new WaitForSeconds(_creditsHoldTime);
            yield return Fade(_creditsGroup, 1f, 0f, _creditsFadeTime);
            GameManager.Instance?.SetState(GameState.MainMenu);
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }

        private IEnumerator Fade(CanvasGroup g, float from, float to, float dur) {
            if (g == null) yield break;
            float e = 0f; g.alpha = from;
            while (e < dur) { e += Time.deltaTime; g.alpha = Mathf.Lerp(from, to, e / dur); yield return null; }
            g.alpha = to;
        }
        private void SetAlpha(CanvasGroup g, float a) { if (g != null) g.alpha = a; }
        private void Update() {
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began) Skip();
            if (Input.GetKeyDown(KeyCode.Space)) Skip();
        }
        private void Skip() {
            StopAllCoroutines();
            GameManager.Instance?.SetState(GameState.MainMenu);
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }
    }
}
