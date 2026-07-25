// Chronicles of Aetherion — BootLoader.cs
// Primeira cena — inicializa sistemas e vai para SplashScreen
// Criado por Lucas.dev | https://lucascorrea-portfolio.vercel.app/
using System.Collections; using UnityEngine; using UnityEngine.SceneManagement;
namespace Aetherion.Core {
    public class BootLoader : MonoBehaviour {
        [SerializeField] private float _minBootTime = 1.5f;
        [SerializeField] private string _nextScene = "SplashScreen";
        private void Start() => StartCoroutine(Boot());
        private IEnumerator Boot() {
            Debug.Log($"[BootLoader] {GameManager.GAME_TITLE} — {GameManager.GAME_SUBTITLE}");
            Debug.Log($"[BootLoader] Criado por {GameManager.CREATOR_NAME} | {GameManager.CREATOR_URL}");
            if (GameManager.Instance == null) { var gm = new GameObject("GameManager"); gm.AddComponent<GameManager>(); }
            yield return new WaitForSeconds(_minBootTime);
            SceneManager.LoadScene(_nextScene);
        }
    }
}
