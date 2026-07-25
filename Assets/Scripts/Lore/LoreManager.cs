// Chronicles of Aetherion — LoreManager.cs
// Gerencia livros de lore e capítulos do Codex Aetherion
// Criado por Lucas.dev | https://lucascorrea-portfolio.vercel.app/
using System; using System.Collections.Generic; using UnityEngine;
namespace Aetherion.Lore {
    [Serializable] public class LoreBook {
        public string id, title, era, location, content, audioClipPath;
        public int chapterNumber;
        public bool isFound, isRead;
    }
    [Serializable] public class LoreDatabase { public List<LoreBook> books = new(); }

    public class LoreManager : MonoBehaviour {
        public static LoreManager Instance { get; private set; }
        [SerializeField] private TextAsset _loreDatabaseJson;
        private LoreDatabase _database;
        private Dictionary<string, LoreBook> _bookById;
        public static event Action<LoreBook> OnBookFound;
        public static event Action<LoreBook> OnBookRead;

        public static readonly string OfficialPrologue =
            "Muito antes dos homens erguerem castelos e cidades, o mundo era governado por antigos reis, " +
            "magos e criaturas extraordinarias. Havia paz entre os povos, e os dragoes voavam livremente pelos ceus.\n\n" +
            "Mas, das profundezas da terra, surgiu um Senhor das Trevas. Seu exercito era formado por orcs, " +
            "trolls, aranhas gigantes e outras criaturas corrompidas. Em poucos anos, fortalezas cairam, " +
            "florestas foram queimadas e montanhas se tornaram lares de monstros.\n\n" +
            "Os sabios reuniram suas ultimas forcas para esconder reliquias capazes de derrotar a escuridao. " +
            "Espadas antigas, armaduras encantadas, aneis de poder e livros de magia foram espalhados pelo mundo, " +
            "protegidos por armadilhas e guardioes.\n\n" +
            "Muitos herois tentaram recuperar essas reliquias, mas nenhum retornou.\n\n" +
            "Agora, uma nova era comecou.\n\n" +
            "Voce desperta sem memoria em um reino devastado. A sua frente existe apenas um caminho: " +
            "explorar terras esquecidas, sobreviver aos perigos, enfrentar criaturas terriveis e descobrir " +
            "a verdade por tras da queda do reino.\n\n" +
            "Cada castelo guarda um segredo. Cada caverna esconde um perigo. Cada vitoria aproxima voce da batalha final.\n\n" +
            "O destino do mundo esta, mais uma vez, nas maos de um unico aventureiro.";

        private void Awake() {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this; DontDestroyOnLoad(gameObject); LoadDatabase();
        }
        private void LoadDatabase() {
            _bookById = new Dictionary<string, LoreBook>();
            if (_loreDatabaseJson != null) {
                _database = JsonUtility.FromJson<LoreDatabase>(_loreDatabaseJson.text);
                foreach (var b in _database.books) _bookById[b.id] = b;
                Debug.Log($"[LoreManager] {_database.books.Count} livros carregados.");
            } else { _database = new LoreDatabase(); }
        }
        public void DiscoverBook(string id) {
            if (!_bookById.TryGetValue(id, out var b) || b.isFound) return;
            b.isFound = true; OnBookFound?.Invoke(b);
            Core.GameEvents.Publish(Core.GameEventType.LoreBookFound, b);
        }
        public void ReadBook(string id) {
            if (!_bookById.TryGetValue(id, out var b) || !b.isFound) return;
            b.isRead = true; OnBookRead?.Invoke(b);
            Core.GameEvents.Publish(Core.GameEventType.LoreBookRead, b);
        }
        public LoreBook GetBook(string id) => _bookById.TryGetValue(id, out var b) ? b : null;
        public int TotalBooks => _database?.books.Count ?? 0;
    }
}
