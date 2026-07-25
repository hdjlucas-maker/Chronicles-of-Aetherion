using System;
using System.Collections.Generic;
using UnityEngine;
using Aetherion.WorldSim;

namespace Aetherion.WorldSim
{
    public enum BattleOutcome { AttackerWins, DefenderWins, Draw }

    [Serializable]
    public class WarConflict
    {
        public string conflictId;
        public string attackerKingdomId;
        public string defenderKingdomId;
        public float startTime;
        public int attackerCasualties;
        public int defenderCasualties;
        public List<string> destroyedSettlements;
        public bool siegeInProgress;
        public string siegeTargetSettlement;
        public bool isActive;
    }

    [Serializable]
    public class RefugeeNPC
    {
        public string npcId;
        public string name;
        public string originKingdomId;
        public string currentLocationId;
        public string profession;
        public bool hasQuest;
        public string questId;
    }

    public class WarSystem : MonoBehaviour
    {
        public static WarSystem Instance { get; private set; }

        [SerializeField] private List<WarConflict> _activeConflicts = new();
        [SerializeField] private List<RefugeeNPC> _refugees = new();
        [SerializeField] private float _battleTickInterval = 600f; // 10 min

        private float _battleTimer;

        public event Action<WarConflict, BattleOutcome> OnBattleResolved;
        public event Action<string> OnSettlementDestroyed;
        public event Action<RefugeeNPC> OnRefugeeSpawned;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Update()
        {
            _battleTimer += Time.deltaTime;
            if (_battleTimer >= _battleTickInterval)
            {
                _battleTimer = 0f;
                SimulateBattles();
            }
        }

        // ─── War Declaration ─────────────────────────────────────────────────

        public WarConflict DeclareWar(string attackerId, string defenderId)
        {
            // Check if already at war
            if (GetConflict(attackerId, defenderId) != null) return null;

            var conflict = new WarConflict
            {
                conflictId = $"war_{attackerId}_{defenderId}_{Time.time:F0}",
                attackerKingdomId = attackerId,
                defenderKingdomId = defenderId,
                startTime = Time.time,
                destroyedSettlements = new List<string>(),
                isActive = true
            };
            _activeConflicts.Add(conflict);

            KingdomManager.Instance?.DeclareWar(
                KingdomManager.Instance.GetKingdom(attackerId),
                KingdomManager.Instance.GetKingdom(defenderId));

            Debug.Log($"[WarSystem] War declared: {attackerId} vs {defenderId}");
            return conflict;
        }

        // ─── Battle Simulation ───────────────────────────────────────────────

        private void SimulateBattles()
        {
            foreach (var conflict in _activeConflicts)
            {
                if (!conflict.isActive) continue;
                SimulateBattle(conflict);
            }
        }

        private void SimulateBattle(WarConflict conflict)
        {
            var attacker = KingdomManager.Instance?.GetKingdom(conflict.attackerKingdomId);
            var defender = KingdomManager.Instance?.GetKingdom(conflict.defenderKingdomId);
            if (attacker == null || defender == null) return;

            // Calculate battle strength
            float attackStrength = attacker.armySize * (attacker.armyStrength / 100f);
            float defenseStrength = defender.armySize * (defender.armyStrength / 100f) * (1f + defender.fortificationLevel * 0.1f);

            // Add randomness
            attackStrength *= UnityEngine.Random.Range(0.8f, 1.2f);
            defenseStrength *= UnityEngine.Random.Range(0.8f, 1.2f);

            BattleOutcome outcome;
            int attackerLoss, defenderLoss;

            if (attackStrength > defenseStrength * 1.2f)
            {
                outcome = BattleOutcome.AttackerWins;
                attackerLoss = UnityEngine.Random.Range(50, 150);
                defenderLoss = UnityEngine.Random.Range(150, 300);
                // Attacker gains territory
                TransferTerritory(attacker, defender);
            }
            else if (defenseStrength > attackStrength * 1.2f)
            {
                outcome = BattleOutcome.DefenderWins;
                attackerLoss = UnityEngine.Random.Range(150, 300);
                defenderLoss = UnityEngine.Random.Range(50, 150);
            }
            else
            {
                outcome = BattleOutcome.Draw;
                attackerLoss = UnityEngine.Random.Range(80, 200);
                defenderLoss = UnityEngine.Random.Range(80, 200);
            }

            attacker.armySize = Mathf.Max(0, attacker.armySize - attackerLoss);
            defender.armySize = Mathf.Max(0, defender.armySize - defenderLoss);
            conflict.attackerCasualties += attackerLoss;
            conflict.defenderCasualties += defenderLoss;

            // Chance to destroy a settlement
            if (outcome == BattleOutcome.AttackerWins && UnityEngine.Random.value < 0.3f)
                DestroySettlement(conflict, defender);

            // Spawn refugees
            if (defenderLoss > 100)
                SpawnRefugees(defender, UnityEngine.Random.Range(1, 4));

            OnBattleResolved?.Invoke(conflict, outcome);

            // Check if war ends
            if (attacker.armySize <= 0 || defender.armySize <= 0)
                EndWar(conflict);
        }

        private void TransferTerritory(KingdomData attacker, KingdomData defender)
        {
            if (defender.controlledChunks == null || defender.controlledChunks.Count == 0) return;
            int transferCount = Mathf.Min(3, defender.controlledChunks.Count);
            for (int i = 0; i < transferCount; i++)
            {
                var chunk = defender.controlledChunks[0];
                defender.controlledChunks.RemoveAt(0);
                attacker.controlledChunks ??= new List<Vector2Int>();
                attacker.controlledChunks.Add(chunk);
            }
        }

        private void DestroySettlement(WarConflict conflict, KingdomData defender)
        {
            string settlement = $"{defender.kingdomName}_Settlement_{UnityEngine.Random.Range(1, 10)}";
            conflict.destroyedSettlements.Add(settlement);
            defender.settlementCount = Mathf.Max(0, defender.settlementCount - 1);
            defender.populationSize -= UnityEngine.Random.Range(500, 2000);
            OnSettlementDestroyed?.Invoke(settlement);
            Debug.Log($"[WarSystem] Settlement destroyed: {settlement}");
        }

        private void SpawnRefugees(KingdomData origin, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var refugee = new RefugeeNPC
                {
                    npcId = $"refugee_{Guid.NewGuid()}",
                    name = GenerateRefugeeName(),
                    originKingdomId = origin.kingdomId,
                    currentLocationId = "wilderness",
                    profession = GetRandomProfession(),
                    hasQuest = UnityEngine.Random.value < 0.4f
                };
                _refugees.Add(refugee);
                OnRefugeeSpawned?.Invoke(refugee);
            }
        }

        private void EndWar(WarConflict conflict)
        {
            conflict.isActive = false;
            KingdomManager.Instance?.MakePeace(
                KingdomManager.Instance.GetKingdom(conflict.attackerKingdomId),
                KingdomManager.Instance.GetKingdom(conflict.defenderKingdomId));
            Debug.Log($"[WarSystem] War ended: {conflict.conflictId}");
        }

        // ─── Siege ───────────────────────────────────────────────────────────

        public void StartSiege(string conflictId, string targetSettlement)
        {
            var conflict = _activeConflicts.Find(c => c.conflictId == conflictId);
            if (conflict == null) return;
            conflict.siegeInProgress = true;
            conflict.siegeTargetSettlement = targetSettlement;
            Debug.Log($"[WarSystem] Siege started on {targetSettlement}");
        }

        // ─── Queries ─────────────────────────────────────────────────────────

        public WarConflict GetConflict(string k1Id, string k2Id) =>
            _activeConflicts.Find(c => c.isActive &&
                ((c.attackerKingdomId == k1Id && c.defenderKingdomId == k2Id) ||
                 (c.attackerKingdomId == k2Id && c.defenderKingdomId == k1Id)));

        public List<WarConflict> GetActiveConflicts() => _activeConflicts.FindAll(c => c.isActive);
        public List<RefugeeNPC> GetRefugees() => _refugees;

        // ─── Helpers ─────────────────────────────────────────────────────────

        private string GenerateRefugeeName()
        {
            string[] names = { "Aldric","Mira","Bjorn","Elara","Gareth","Lyra","Theron","Syla","Doran","Vessa" };
            return names[UnityEngine.Random.Range(0, names.Length)];
        }

        private string GetRandomProfession()
        {
            string[] profs = { "Ferreiro","Fazendeiro","Comerciante","Curandeiro","Soldado","Carpinteiro","Pescador","Minerador" };
            return profs[UnityEngine.Random.Range(0, profs.Length)];
        }
    }
}
