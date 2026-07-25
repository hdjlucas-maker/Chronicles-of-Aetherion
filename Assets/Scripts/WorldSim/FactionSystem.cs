using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.WorldSim
{
    public enum ReputationRank { Hostile = 0, Unfriendly = 1, Neutral = 2, Friendly = 3, Honored = 4, Revered = 5, Exalted = 6 }

    [Serializable]
    public class FactionReward
    {
        public ReputationRank requiredRank;
        public string rewardDescription;
        public int[] itemIds;
        public float discountPercent;
        public bool unlocksArea;
        public string unlockedAreaName;
    }

    [Serializable]
    public class FactionDefinition
    {
        public string factionId;
        public string factionName;
        public string description;
        public string lore;
        public string headquarters;
        public string associatedKingdomId;
        public List<FactionReward> rewards;
        public List<string> factionQuestIds;
        public bool isHostileByDefault;
        public Sprite factionIcon;
    }

    [Serializable]
    public class PlayerFactionData
    {
        public string factionId;
        public int reputationPoints; // -42000 to +42000
        public ReputationRank currentRank;
    }

    public class FactionSystem : MonoBehaviour
    {
        public static FactionSystem Instance { get; private set; }

        [SerializeField] private List<FactionDefinition> _factions = new();
        [SerializeField] private List<PlayerFactionData> _playerData = new();

        // Reputation thresholds
        private static readonly int[] RankThresholds = { -42000, -6000, 0, 3000, 9000, 21000, 42000 };

        public event Action<string, ReputationRank, ReputationRank> OnRankChanged; // factionId, old, new

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            InitializeDefaultFactions();
            InitializePlayerData();
        }

        // ─── Reputation ──────────────────────────────────────────────────────

        public void AddReputation(string factionId, int amount)
        {
            var data = GetOrCreatePlayerData(factionId);
            var oldRank = data.currentRank;
            data.reputationPoints = Mathf.Clamp(data.reputationPoints + amount, -42000, 42000);
            data.currentRank = CalculateRank(data.reputationPoints);

            if (data.currentRank != oldRank)
            {
                OnRankChanged?.Invoke(factionId, oldRank, data.currentRank);
                Debug.Log($"[Factions] {factionId}: {oldRank} -> {data.currentRank} ({data.reputationPoints} pts)");
            }
        }

        public ReputationRank GetRank(string factionId)
        {
            var data = _playerData.Find(d => d.factionId == factionId);
            return data?.currentRank ?? ReputationRank.Neutral;
        }

        public int GetReputationPoints(string factionId)
        {
            var data = _playerData.Find(d => d.factionId == factionId);
            return data?.reputationPoints ?? 0;
        }

        public bool IsHostile(string factionId) => GetRank(factionId) == ReputationRank.Hostile;
        public bool IsFriendly(string factionId) => GetRank(factionId) >= ReputationRank.Friendly;
        public bool IsExalted(string factionId) => GetRank(factionId) == ReputationRank.Exalted;

        private ReputationRank CalculateRank(int points)
        {
            if (points < RankThresholds[1]) return ReputationRank.Hostile;
            if (points < RankThresholds[2]) return ReputationRank.Unfriendly;
            if (points < RankThresholds[3]) return ReputationRank.Neutral;
            if (points < RankThresholds[4]) return ReputationRank.Friendly;
            if (points < RankThresholds[5]) return ReputationRank.Honored;
            if (points < RankThresholds[6]) return ReputationRank.Revered;
            return ReputationRank.Exalted;
        }

        // ─── Rewards ─────────────────────────────────────────────────────────

        public List<FactionReward> GetUnlockedRewards(string factionId)
        {
            var faction = GetFaction(factionId);
            if (faction == null) return new List<FactionReward>();
            var rank = GetRank(factionId);
            return faction.rewards?.FindAll(r => r.requiredRank <= rank) ?? new List<FactionReward>();
        }

        public float GetShopDiscount(string factionId)
        {
            var rewards = GetUnlockedRewards(factionId);
            float maxDiscount = 0f;
            foreach (var r in rewards)
                maxDiscount = Mathf.Max(maxDiscount, r.discountPercent);
            return maxDiscount;
        }

        // ─── Queries ─────────────────────────────────────────────────────────

        public FactionDefinition GetFaction(string id) => _factions.Find(f => f.factionId == id);
        public List<FactionDefinition> GetAllFactions() => _factions;

        private PlayerFactionData GetOrCreatePlayerData(string factionId)
        {
            var data = _playerData.Find(d => d.factionId == factionId);
            if (data == null)
            {
                var faction = GetFaction(factionId);
                data = new PlayerFactionData
                {
                    factionId = factionId,
                    reputationPoints = faction?.isHostileByDefault == true ? -6001 : 0,
                    currentRank = faction?.isHostileByDefault == true ? ReputationRank.Hostile : ReputationRank.Neutral
                };
                _playerData.Add(data);
            }
            return data;
        }

        private void InitializePlayerData()
        {
            foreach (var faction in _factions)
                GetOrCreatePlayerData(faction.factionId);
        }

        // ─── Default Factions ────────────────────────────────────────────────

        private void InitializeDefaultFactions()
        {
            if (_factions.Count > 0) return;
            _factions = new List<FactionDefinition>
            {
                new FactionDefinition { factionId="f_order_light",   factionName="Ordem da Luz",          description="Paladinos e guerreiros sagrados que combatem a corrupção de Malachar.",  lore="Fundada pelos últimos Paladinos após a queda dos reinos, a Ordem da Luz é a principal força de resistência contra Malachar.", headquarters="Templo da Aurora, Valdoria",  associatedKingdomId="k01", isHostileByDefault=false, rewards=new List<FactionReward>{ new FactionReward{requiredRank=ReputationRank.Friendly, rewardDescription="Acesso à Forja Sagrada", discountPercent=10}, new FactionReward{requiredRank=ReputationRank.Exalted, rewardDescription="Espada da Luz Eterna", itemIds=new int[]{1001}} } },
                new FactionDefinition { factionId="f_shadow_guild",  factionName="Guilda das Sombras",    description="Ladinos e assassinos que operam nas sombras, neutros ao conflito.",         lore="A Guilda das Sombras sobreviveu à Grande Guerra vendendo seus serviços a todos os lados. Sua lealdade é ao ouro.", headquarters="Taverna do Corvo Negro, Galeport", associatedKingdomId="k06", isHostileByDefault=false, rewards=new List<FactionReward>{ new FactionReward{requiredRank=ReputationRank.Honored, rewardDescription="Acesso ao Mercado Negro", discountPercent=15} } },
                new FactionDefinition { factionId="f_mages_circle",  factionName="Círculo dos Magos",     description="Acadêmicos e pesquisadores de magia arcana.",                              lore="O Círculo dos Magos guarda o conhecimento dos Sábios que esconderam as relíquias. Eles sabem mais do que dizem.", headquarters="Torre de Cristal, Skyhaven",  associatedKingdomId="k11", isHostileByDefault=false, rewards=new List<FactionReward>{ new FactionReward{requiredRank=ReputationRank.Revered, rewardDescription="Grimório Arcano", itemIds=new int[]{2001}} } },
                new FactionDefinition { factionId="f_iron_forge",    factionName="Forja de Ferro",        description="Artesãos anões mestres em forja e construção.",                            lore="Os anões de Ironforge forjaram as armaduras que protegeram os heróis na Grande Guerra. Agora forjam para quem pagar.", headquarters="Grande Forja, Deepholm",      associatedKingdomId="k03", isHostileByDefault=false, rewards=new List<FactionReward>{ new FactionReward{requiredRank=ReputationRank.Friendly, rewardDescription="Desconto na Forja", discountPercent=20} } },
                new FactionDefinition { factionId="f_nature_druids", factionName="Druidas da Natureza",   description="Guardiões das florestas e da vida selvagem.",                              lore="Os Druidas conhecem os segredos das florestas encantadas e podem guiar o herói por caminhos ocultos.", headquarters="Círculo das Árvores Antigas, Verdania", associatedKingdomId="k10", isHostileByDefault=false, rewards=new List<FactionReward>{ new FactionReward{requiredRank=ReputationRank.Honored, rewardDescription="Amuleto da Floresta", itemIds=new int[]{3001}} } },
                new FactionDefinition { factionId="f_dark_cult",     factionName="Culto das Trevas",      description="Seguidores de Malachar, espalhados pelos reinos corrompidos.",              lore="O Culto das Trevas infiltrou-se em todos os reinos. Seus membros adoram Malachar e trabalham para acelerar a corrupção.", headquarters="Templo Sombrio, Shadowmere",  associatedKingdomId="k09", isHostileByDefault=true,  rewards=new List<FactionReward>() },
                new FactionDefinition { factionId="f_merchants",     factionName="Liga dos Mercadores",   description="Comerciantes que mantêm o comércio entre os reinos.",                      lore="A Liga dos Mercadores é a única organização que ainda mantém relações com todos os reinos, incluindo os corrompidos.", headquarters="Casa de Comércio, Galeport",  associatedKingdomId="k06", isHostileByDefault=false, rewards=new List<FactionReward>{ new FactionReward{requiredRank=ReputationRank.Friendly, rewardDescription="Preços especiais", discountPercent=25} } },
                new FactionDefinition { factionId="f_dragon_riders", factionName="Cavaleiros dos Dragões",description="Os últimos cavaleiros que ainda montam dragões não corrompidos.",           lore="Antes da corrupção, os Cavaleiros dos Dragões eram a força mais poderosa de Aetherion. Agora são apenas doze.", headquarters="Ninho dos Dragões, Wyrmrest",  associatedKingdomId="k12", isHostileByDefault=false, rewards=new List<FactionReward>{ new FactionReward{requiredRank=ReputationRank.Exalted, rewardDescription="Ovo de Dragão", itemIds=new int[]{9001}, unlocksArea=true, unlockedAreaName="Mundo dos Dragões"} } },
            };
        }

        // ─── Serialization ───────────────────────────────────────────────────

        public List<PlayerFactionData> GetSaveData() => new List<PlayerFactionData>(_playerData);
        public void LoadSaveData(List<PlayerFactionData> data) { _playerData = data ?? new List<PlayerFactionData>(); }
    }
}
