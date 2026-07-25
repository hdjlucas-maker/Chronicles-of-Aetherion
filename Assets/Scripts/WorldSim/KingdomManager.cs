using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.WorldSim
{
    public enum DiplomaticRelation { War = -2, Hostile = -1, Neutral = 0, Friendly = 1, Allied = 2 }
    public enum KingdomState { Stable, Unstable, AtWar, Fallen, Corrupted }

    [Serializable]
    public class KingdomData
    {
        public string kingdomId;
        public string kingdomName;
        public string capital;
        public string rulerName;
        public string rulerTitle;
        public string primaryRace;
        public string biomeType;
        public KingdomState state;

        [Header("Military")]
        public int armySize;
        public int armyStrength;   // 1-100
        public int fortificationLevel; // 1-10

        [Header("Economy")]
        public float treasury;
        public float taxRate;       // 0-1
        public float tradeIncome;
        public float militaryUpkeep;
        public List<string> exportGoods;
        public List<string> importGoods;

        [Header("Territory")]
        public List<Vector2Int> controlledChunks; // chunk coordinates
        public int populationSize;
        public int settlementCount;

        [Header("Diplomacy")]
        public Dictionary<string, DiplomaticRelation> relations; // kingdomId -> relation

        [Header("Lore")]
        public string loreDescription;
        public bool isCorrupted;
        public float corruptionLevel; // 0-1
    }

    public class KingdomManager : MonoBehaviour
    {
        public static KingdomManager Instance { get; private set; }

        [SerializeField] private List<KingdomData> _kingdoms = new();
        [SerializeField] private float _simulationTickInterval = 300f; // 5 min real time = 1 game day

        private float _tickTimer;

        public event Action<KingdomData> OnKingdomFallen;
        public event Action<KingdomData, KingdomData> OnWarDeclared;
        public event Action<KingdomData, KingdomData> OnPeaceMade;
        public event Action<KingdomData> OnKingdomCorrupted;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            InitializeDefaultKingdoms();
        }

        private void Update()
        {
            _tickTimer += Time.deltaTime;
            if (_tickTimer >= _simulationTickInterval)
            {
                _tickTimer = 0f;
                SimulateTick();
            }
        }

        // ─── Simulation Tick ─────────────────────────────────────────────────

        private void SimulateTick()
        {
            foreach (var kingdom in _kingdoms)
            {
                if (kingdom.state == KingdomState.Fallen) continue;
                SimulateEconomy(kingdom);
                SimulateCorruption(kingdom);
                SimulateMilitary(kingdom);
            }
            SimulateDiplomacy();
        }

        private void SimulateEconomy(KingdomData k)
        {
            float income = k.populationSize * k.taxRate * 0.01f + k.tradeIncome;
            k.treasury += income - k.militaryUpkeep;
            if (k.treasury < 0)
            {
                k.armySize = Mathf.Max(0, k.armySize - 10);
                k.treasury = 0;
                k.state = KingdomState.Unstable;
            }
        }

        private void SimulateCorruption(KingdomData k)
        {
            if (!k.isCorrupted) return;
            k.corruptionLevel = Mathf.Min(1f, k.corruptionLevel + 0.01f);
            if (k.corruptionLevel >= 1f)
            {
                k.state = KingdomState.Corrupted;
                OnKingdomCorrupted?.Invoke(k);
                Debug.Log($"[Kingdoms] {k.kingdomName} fully corrupted by Malachar's darkness!");
            }
        }

        private void SimulateMilitary(KingdomData k)
        {
            if (k.state == KingdomState.AtWar)
            {
                k.armySize = Mathf.Max(0, k.armySize - UnityEngine.Random.Range(5, 20));
                if (k.armySize <= 0)
                {
                    k.state = KingdomState.Fallen;
                    OnKingdomFallen?.Invoke(k);
                    Debug.Log($"[Kingdoms] {k.kingdomName} has FALLEN!");
                }
            }
        }

        private void SimulateDiplomacy()
        {
            // Random chance of diplomatic events
            if (UnityEngine.Random.value < 0.05f)
            {
                var k1 = GetRandomActiveKingdom();
                var k2 = GetRandomActiveKingdom();
                if (k1 == null || k2 == null || k1 == k2) return;

                var rel = GetRelation(k1.kingdomId, k2.kingdomId);
                if (rel == DiplomaticRelation.Hostile && UnityEngine.Random.value < 0.3f)
                    DeclareWar(k1, k2);
                else if (rel == DiplomaticRelation.War && UnityEngine.Random.value < 0.1f)
                    MakePeace(k1, k2);
            }
        }

        // ─── Diplomacy ───────────────────────────────────────────────────────

        public void DeclareWar(KingdomData aggressor, KingdomData defender)
        {
            SetRelation(aggressor.kingdomId, defender.kingdomId, DiplomaticRelation.War);
            aggressor.state = KingdomState.AtWar;
            defender.state  = KingdomState.AtWar;
            OnWarDeclared?.Invoke(aggressor, defender);
            Debug.Log($"[Kingdoms] WAR: {aggressor.kingdomName} vs {defender.kingdomName}!");
        }

        public void MakePeace(KingdomData k1, KingdomData k2)
        {
            SetRelation(k1.kingdomId, k2.kingdomId, DiplomaticRelation.Neutral);
            if (k1.state == KingdomState.AtWar) k1.state = KingdomState.Stable;
            if (k2.state == KingdomState.AtWar) k2.state = KingdomState.Stable;
            OnPeaceMade?.Invoke(k1, k2);
            Debug.Log($"[Kingdoms] PEACE: {k1.kingdomName} and {k2.kingdomName}");
        }

        public DiplomaticRelation GetRelation(string k1Id, string k2Id)
        {
            var k1 = GetKingdom(k1Id);
            if (k1?.relations == null) return DiplomaticRelation.Neutral;
            return k1.relations.TryGetValue(k2Id, out var rel) ? rel : DiplomaticRelation.Neutral;
        }

        public void SetRelation(string k1Id, string k2Id, DiplomaticRelation rel)
        {
            var k1 = GetKingdom(k1Id);
            var k2 = GetKingdom(k2Id);
            if (k1 == null || k2 == null) return;
            k1.relations ??= new Dictionary<string, DiplomaticRelation>();
            k2.relations ??= new Dictionary<string, DiplomaticRelation>();
            k1.relations[k2Id] = rel;
            k2.relations[k1Id] = rel;
        }

        // ─── Queries ─────────────────────────────────────────────────────────

        public KingdomData GetKingdom(string id) => _kingdoms.Find(k => k.kingdomId == id);
        public List<KingdomData> GetAllKingdoms() => _kingdoms;
        public List<KingdomData> GetActiveKingdoms() => _kingdoms.FindAll(k => k.state != KingdomState.Fallen);

        private KingdomData GetRandomActiveKingdom()
        {
            var active = GetActiveKingdoms();
            return active.Count == 0 ? null : active[UnityEngine.Random.Range(0, active.Count)];
        }

        public KingdomData GetKingdomAtChunk(Vector2Int chunk)
        {
            foreach (var k in _kingdoms)
                if (k.controlledChunks != null && k.controlledChunks.Contains(chunk))
                    return k;
            return null;
        }

        // ─── Default Data ────────────────────────────────────────────────────

        private void InitializeDefaultKingdoms()
        {
            if (_kingdoms.Count > 0) return;
            _kingdoms = new List<KingdomData>
            {
                new KingdomData { kingdomId="k01", kingdomName="Valdoria",      capital="Valdor",      rulerName="Rei Aldric",    rulerTitle="Rei",          primaryRace="Humanos",    biomeType="Planícies",       state=KingdomState.Stable,    armySize=5000, armyStrength=65, treasury=50000, taxRate=0.15f, tradeIncome=800, militaryUpkeep=500, populationSize=80000, settlementCount=12, isCorrupted=false, corruptionLevel=0f, loreDescription="O maior reino humano de Aetherion, outrora glorioso, agora lutando para sobreviver." },
                new KingdomData { kingdomId="k02", kingdomName="Thornwall",     capital="Thornkeep",   rulerName="Rainha Mira",   rulerTitle="Rainha",       primaryRace="Humanos",    biomeType="Florestas",       state=KingdomState.Stable,    armySize=3500, armyStrength=70, treasury=35000, taxRate=0.12f, tradeIncome=600, militaryUpkeep=350, populationSize=55000, settlementCount=9,  isCorrupted=false, corruptionLevel=0f, loreDescription="Reino das florestas, aliado dos elfos e guardiões da natureza." },
                new KingdomData { kingdomId="k03", kingdomName="Ironforge",     capital="Deepholm",    rulerName="Rei Durgin",    rulerTitle="Alto Rei",     primaryRace="Anões",      biomeType="Montanhas",       state=KingdomState.Stable,    armySize=4000, armyStrength=80, treasury=80000, taxRate=0.20f, tradeIncome=1200, militaryUpkeep=600, populationSize=40000, settlementCount=7,  isCorrupted=false, corruptionLevel=0f, loreDescription="Os anões de Ironforge forjam as melhores armas de Aetherion." },
                new KingdomData { kingdomId="k04", kingdomName="Sylvara",       capital="Moongrove",   rulerName="Rainha Aelindra",rulerTitle="Rainha Eterna",primaryRace="Elfos",      biomeType="Floresta Encantada",state=KingdomState.Stable,   armySize=2500, armyStrength=75, treasury=45000, taxRate=0.08f, tradeIncome=900, militaryUpkeep=250, populationSize=30000, settlementCount=6,  isCorrupted=false, corruptionLevel=0f, loreDescription="Os elfos de Sylvara guardam os segredos mágicos do mundo." },
                new KingdomData { kingdomId="k05", kingdomName="Ashenveil",     capital="Cinderhold",  rulerName="Lorde Kael",    rulerTitle="Lorde das Cinzas",primaryRace="Humanos", biomeType="Terra Corrompida", state=KingdomState.Corrupted, armySize=6000, armyStrength=85, treasury=20000, taxRate=0.30f, tradeIncome=200, militaryUpkeep=800, populationSize=25000, settlementCount=5,  isCorrupted=true,  corruptionLevel=0.7f,loreDescription="Ashenveil caiu sob a influência de Malachar. Seus habitantes são sombras do que foram." },
                new KingdomData { kingdomId="k06", kingdomName="Stormreach",    capital="Galeport",    rulerName="Almirante Voss", rulerTitle="Almirante",   primaryRace="Humanos",    biomeType="Ilhas Costeiras", state=KingdomState.Stable,    armySize=3000, armyStrength=60, treasury=60000, taxRate=0.10f, tradeIncome=2000, militaryUpkeep=400, populationSize=45000, settlementCount=8,  isCorrupted=false, corruptionLevel=0f, loreDescription="Mestres do mar, controlam as rotas comerciais de Aetherion." },
                new KingdomData { kingdomId="k07", kingdomName="Embervast",     capital="Pyrehollow",  rulerName="Lorde Ignar",   rulerTitle="Senhor do Fogo",primaryRace="Humanos",   biomeType="Vulcões",         state=KingdomState.Unstable,  armySize=2000, armyStrength=70, treasury=15000, taxRate=0.25f, tradeIncome=400, militaryUpkeep=300, populationSize=20000, settlementCount=4,  isCorrupted=false, corruptionLevel=0.2f,loreDescription="Construído nas encostas de vulcões ativos, Embervast extrai metais raros." },
                new KingdomData { kingdomId="k08", kingdomName="Frostheim",     capital="Glacierhold", rulerName="Jarl Bjorn",    rulerTitle="Jarl",         primaryRace="Humanos",    biomeType="Geleiras",        state=KingdomState.Stable,    armySize=3500, armyStrength=75, treasury=30000, taxRate=0.15f, tradeIncome=500, militaryUpkeep=400, populationSize=35000, settlementCount=6,  isCorrupted=false, corruptionLevel=0f, loreDescription="Guerreiros do norte, endurecidos pelo frio eterno." },
                new KingdomData { kingdomId="k09", kingdomName="Shadowmere",    capital="Duskfall",    rulerName="Rei Sombra",    rulerTitle="Rei das Sombras",primaryRace="Mortos-vivos",biomeType="Reino Sombrio",  state=KingdomState.Corrupted, armySize=8000, armyStrength=90, treasury=5000,  taxRate=0f,    tradeIncome=0,   militaryUpkeep=0,   populationSize=10000, settlementCount=3,  isCorrupted=true,  corruptionLevel=0.9f,loreDescription="O reino mais próximo de Malachar. Seus exércitos de mortos-vivos aterrorizam os vizinhos." },
                new KingdomData { kingdomId="k10", kingdomName="Verdania",      capital="Greenwatch",  rulerName="Druida Mestre Orin",rulerTitle="Druida Mestre",primaryRace="Humanos/Elfos",biomeType="Pântanos",    state=KingdomState.Stable,    armySize=1500, armyStrength=55, treasury=25000, taxRate=0.10f, tradeIncome=700, militaryUpkeep=200, populationSize=28000, settlementCount=5,  isCorrupted=false, corruptionLevel=0f, loreDescription="Guardiões dos pântanos sagrados, conhecedores de alquimia e venenos." },
                new KingdomData { kingdomId="k11", kingdomName="Skyhaven",      capital="Cloudspire",  rulerName="Arquimago Zephyr",rulerTitle="Arquimago",   primaryRace="Humanos/Magos",biomeType="Ilhas Flutuantes",state=KingdomState.Stable,   armySize=1000, armyStrength=85, treasury=70000, taxRate=0.05f, tradeIncome=1500, militaryUpkeep=300, populationSize=15000, settlementCount=4,  isCorrupted=false, corruptionLevel=0f, loreDescription="A academia de magia mais poderosa de Aetherion, suspensa nas nuvens." },
                new KingdomData { kingdomId="k12", kingdomName="Dragonspine",   capital="Wyrmrest",    rulerName="Ancião Drakar",  rulerTitle="Ancião",      primaryRace="Draconatos",  biomeType="Mundo dos Dragões",state=KingdomState.Stable,   armySize=500,  armyStrength=95, treasury=100000,taxRate=0f,    tradeIncome=0,   militaryUpkeep=100, populationSize=5000,  settlementCount=2,  isCorrupted=false, corruptionLevel=0f, loreDescription="Os últimos draconatos guardam os ovos dos dragões livres, antes que Malachar os corrompesse." },
            };

            // Set initial relations
            SetRelation("k01","k02", DiplomaticRelation.Allied);
            SetRelation("k01","k03", DiplomaticRelation.Friendly);
            SetRelation("k01","k05", DiplomaticRelation.Hostile);
            SetRelation("k01","k09", DiplomaticRelation.War);
            SetRelation("k05","k09", DiplomaticRelation.Allied);
            SetRelation("k04","k02", DiplomaticRelation.Allied);
            SetRelation("k11","k04", DiplomaticRelation.Friendly);
            SetRelation("k12","k09", DiplomaticRelation.War);
        }
    }
}
