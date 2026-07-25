// Chronicles of Aetherion — LoadingTips.cs
// Dicas de loading screen baseadas na lore oficial
// Criado por Lucas.dev | https://lucascorrea-portfolio.vercel.app/
using UnityEngine; using TMPro;
namespace Aetherion.Lore {
    public class LoadingTips : MonoBehaviour {
        [SerializeField] private TextMeshProUGUI _tipText;
        [SerializeField] private float _changeTipInterval = 4f;
        private float _timer; private int _currentIndex;

        private static readonly string[] TIPS = {
            "Os dragoes nao foram destruidos - foram corrompidos. Procure a verdade nas cavernas mais profundas.",
            "Os sabios morreram para proteger as reliquias. Honre seu sacrificio encontrando-as.",
            "Malachar nao pode ser derrotado com forca bruta. Voce precisara das oito reliquias.",
            "Cada NPC que voce encontra tem uma historia. Ouca-os - eles guardam segredos do mundo antigo.",
            "As armadilhas nos castelos foram criadas pelos proprios sabios. Elas protegem as reliquias.",
            "Os herois que vieram antes de voce nao falharam por falta de coragem. Falharam por falta de conhecimento.",
            "O mundo continua vivendo mesmo quando voce descansa. Reinos caem. Dragoes atacam. Volte logo.",
            "Sua amnesia nao e acidente. Alguem nao quer que voce se lembre de quem voce e.",
            "Cada castelo guarda um segredo. Cada caverna esconde um perigo.",
            "Os mortos-vivos sao guerreiros que cairam em batalha. Eles merecem descanso.",
            "A Espada da Aurora foi forjada com o fogo dos dragoes ancestrais.",
            "Os doze reinos foram destruidos um por um. Mas sobreviventes ainda existem.",
            "A Grande Alianca foi quebrada quando o primeiro rei foi corrompido.",
            "Os orcs que voce enfrenta nao sao naturais. Algo os transformou.",
            "Construa uma fortaleza antes de explorar as terras mais perigosas.",
            "Explore a noite apenas se estiver preparado. As criaturas das trevas sao mais fortes.",
            "Craft e sobrevivencia. Aprenda as receitas dos sabios nos livros do Codex.",
            "Cada bioma tem criaturas unicas. Estude seus inimigos antes de enfrenta-los.",
            "Os NPCs tem memoria. Trate-os bem - eles podem ser seus aliados mais valiosos.",
            "O Senhor das Trevas esta esperando. Mas ele nao esta com pressa. Voce deveria estar."
        };

        private void Start() { _currentIndex = Random.Range(0, TIPS.Length); ShowTip(); }
        private void Update() {
            _timer += Time.deltaTime;
            if (_timer >= _changeTipInterval) { _timer = 0f; _currentIndex = (_currentIndex + 1) % TIPS.Length; ShowTip(); }
        }
        private void ShowTip() { if (_tipText) _tipText.text = "Dica: " + TIPS[_currentIndex]; }
        public static string GetRandomTip() => TIPS[Random.Range(0, TIPS.Length)];
    }
}
