using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Aetherion.Core;

namespace Aetherion.WorldSim
{
    /// <summary>
    /// World Simulator: runs the living world simulation.
    /// Kingdoms wage wars, NPCs find artifacts, dragons destroy fortresses,
    /// villages grow, and kings die — all while the player is offline.
    /// </summary>
    public class WorldSimulator : AetherionSystem<WorldSimulator>
    {
        [Header("Simulation")]
        [SerializeField] private float _simulationTickInterval = 60f; // real seconds per tick
        [SerializeField] private bool  _simulateOffline = true;

        private KingdomManager  _kingdomManager;
        private FactionSystem   _factionSystem;
        private EconomySystem   _economySystem;
        private WarSystem       _warSystem;

        private DateTime _lastSimulationTime;

        protected override void Awake()
        {
            base.Awake();
        }

        private void Start()
        {
            _kingdomManager = ServiceLocator.Get<KingdomManager>();
            _factionSystem  = ServiceLocator.Get<FactionSystem>();
            _economySystem  = ServiceLocator.Get<EconomySystem>();
            _warSystem      = ServiceLocator.Get<WarSystem>();

            _lastSimulationTime = DateTime.Now;
            StartCoroutine(SimulationLoop());
        }

        // ─── Simulation Loop ──────────────────────────────────────────────────
        private IEnumerator SimulationLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(_simulationTickInterval);
                SimulateTick(1f); // 1 in-game hour per tick
            }
        }

        public void SimulateTick(float hours)
        {
            _kingdomManager?.SimulateTick(hours);
            _warSystem?.SimulateTick(hours);
            _economySystem?.SimulateTick(hours);

            // Random world events
            if (UnityEngine.Random.value < 0.05f * hours)
                TriggerRandomWorldEvent();
        }

        // ─── Offline Simulation ───────────────────────────────────────────────
        public void OnApplicationPause()
        {
            _lastSimulationTime = DateTime.Now;
        }

        public void SimulateOfflineTime()
        {
            if (!_simulateOffline) return;

            var elapsed = DateTime.Now - _lastSimulationTime;
            float hours = (float)elapsed.TotalHours;

            if (hours < 0.1f) return;
            hours = Mathf.Min(hours, 72f); // cap at 3 days

            Debug.Log($"[WorldSimulator] Simulating {hours:F1} offline hours...");

            // Simulate in chunks
            int ticks = Mathf.FloorToInt(hours);
            for (int i = 0; i < ticks; i++)
                SimulateTick(1f);

            // Simulate NPCs
            var npcs = FindObjectsByType<NPC.NPCBrain>(FindObjectsSortMode.None);
            foreach (var npc in npcs)
                npc.SimulateOfflineTime(hours);

            _lastSimulationTime = DateTime.Now;
        }

        // ─── World Events ─────────────────────────────────────────────────────
        private void TriggerRandomWorldEvent()
        {
            int roll = UnityEngine.Random.Range(0, 10);
            switch (roll)
            {
                case 0: _warSystem?.StartRandomWar(); break;
                case 1: _kingdomManager?.KillRandomKing(); break;
                case 2: TriggerDragonAttack(); break;
                case 3: TriggerPlague(); break;
                case 4: TriggerArtifactDiscovery(); break;
                case 5: _economySystem?.TriggerMarketCrash(); break;
            }
        }

        private void TriggerDragonAttack()
        {
            Debug.Log("[WorldSimulator] A dragon attacks a fortress!");
            // TODO: Destroy random structure, spawn dragon creature
        }

        private void TriggerPlague()
        {
            Debug.Log("[WorldSimulator] A plague spreads through a kingdom!");
            // TODO: Reduce kingdom population, affect NPC happiness
        }

        private void TriggerArtifactDiscovery()
        {
            Debug.Log("[WorldSimulator] An NPC discovers an ancient artifact!");
            // TODO: Give random NPC a powerful item, trigger quest
        }
    }

}
