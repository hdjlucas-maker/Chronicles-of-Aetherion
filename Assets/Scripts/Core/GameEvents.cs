// Chronicles of Aetherion — GameEvents.cs
// Event Bus global desacoplado
// Criado por Lucas.dev | https://lucascorrea-portfolio.vercel.app/
using System; using System.Collections.Generic; using UnityEngine;
namespace Aetherion.Core {
    public enum GameEventType {
        GameStateChanged, LoadingStarted, LoadingProgress, LoadingFinished,
        LoadGameRequested, GameQuit, CreditsRequested,
        PlayerSpawned, PlayerDied, PlayerLevelUp, PlayerDamaged, PlayerHealed,
        PlayerPickedItem, PlayerDroppedItem, PlayerEnteredZone, PlayerExitedZone,
        EntityDamaged, EntityDied, EntitySpawned, EntityDespawned,
        BossPhaseChanged, BossDefeated,
        ItemAdded, ItemRemoved, ItemEquipped, ItemUnequipped,
        CraftingStarted, CraftingCompleted, CraftingFailed,
        QuestStarted, QuestUpdated, QuestCompleted, QuestFailed,
        ObjectiveCompleted, RewardGranted,
        NPCDialogueStarted, NPCDialogueEnded, NPCRelationshipChanged,
        NPCDied, NPCSpawned, FactionReputationChanged,
        DayStarted, NightStarted, SeasonChanged, WeatherChanged,
        ChunkLoaded, ChunkUnloaded, StructureDiscovered, RelicFound, RelicActivated,
        CutsceneStarted, CutsceneEnded, LoreBookFound, LoreBookRead,
        MainQuestProgressed, EndingTriggered,
        GameSaved, GameLoaded, AutoSaveTriggered,
        MenuOpened, MenuClosed, HUDUpdated, NotificationShown,
        AchievementUnlocked
    }

    public enum DamageType {
        Physical, Fire, Ice, Lightning, Poison, Arcane, Earth, Wind, Holy, Shadow
    }

    public enum Season {
        Spring, Summer, Autumn, Winter
    }

    public enum WeatherType {
        Clear, Cloudy, Rain, HeavyRain, Storm, Snow, Blizzard, Fog, MagicStorm, AcidicRain
    }

    public enum ActivityType {
        Work, Sleep, Wander, Socialize, Trade
    }

    public enum EquipSlot {
        Head, Chest, Legs, Feet, MainHand, OffHand, Accessory
    }

    public static class GameEvents {
        private static Dictionary<GameEventType, List<Action<object>>> _listeners;
        private static Dictionary<Type, List<Delegate>> _typedListeners;
        private static bool _initialized;

        public static void Initialize() {
            if (_initialized) return;
            _listeners = new Dictionary<GameEventType, List<Action<object>>>();
            _typedListeners = new Dictionary<Type, List<Delegate>>();
            _initialized = true;
        }

        public static void Subscribe(GameEventType t, Action<object> cb) {
            Initialize();
            if (!_listeners.ContainsKey(t)) _listeners[t] = new List<Action<object>>();
            if (!_listeners[t].Contains(cb)) _listeners[t].Add(cb);
        }

        public static void Unsubscribe(GameEventType t, Action<object> cb) {
            Initialize();
            if (_listeners.TryGetValue(t, out var l)) l.Remove(cb);
        }

        public static void Publish(GameEventType t, object data = null) {
            Initialize();
            if (!_listeners.TryGetValue(t, out var l)) return;
            var snap = new List<Action<object>>(l);
            foreach (var cb in snap) {
                try { cb?.Invoke(data); }
                catch (Exception e) { Debug.LogError($"[GameEvents] {t}: {e.Message}"); }
            }
        }

        public static void Subscribe<T>(Action<T> cb) {
            Initialize();
            var type = typeof(T);
            if (!_typedListeners.ContainsKey(type)) _typedListeners[type] = new List<Delegate>();
            if (!_typedListeners[type].Contains(cb)) _typedListeners[type].Add(cb);
        }

        public static void Unsubscribe<T>(Action<T> cb) {
            Initialize();
            var type = typeof(T);
            if (_typedListeners.TryGetValue(type, out var list)) list.Remove(cb);
        }

        public static void Publish<T>(T evt) {
            if (evt == null) return;
            Initialize();
            var type = typeof(T);
            if (!_typedListeners.TryGetValue(type, out var list)) return;
            var snap = new List<Delegate>(list);
            foreach (var listener in snap) {
                try {
                    if (listener is Action<T> cb) cb(evt);
                }
                catch (Exception e) { Debug.LogError($"[GameEvents] {type.Name}: {e.Message}"); }
            }
        }

        public static void Clear() {
            _listeners?.Clear();
            _typedListeners?.Clear();
        }
    }

    public class AchievementUnlockedEvent { public string AchievementId; }
    public class BlockBrokenEvent { public Vector3Int Position; public int BlockId; }
    public class BlockPlacedEvent { public Vector3Int Position; public int BlockId; }
    public class BossDefeatedEvent { public string BossId; }
    public class BossPhaseChangedEvent { public string BossId; public int Phase; }
    public class CreatureDiedEvent { public string CreatureId; public Vector3 Position; public int XPValue; }
    public class CreatureSpawnedEvent { public string CreatureId; public Vector3 Position; }
    public class DayStartedEvent { public int DayNumber; }
    public class DialogueEndedEvent { public string NpcId; }
    public class DialogueStartedEvent { public string NpcId; }
    public class ItemCraftedEvent { public string RecipeId; public string ItemId; }
    public class ItemEquippedEvent { public string ItemId; public EquipSlot Slot; }
    public class ItemPickedUpEvent { public string ItemId; public int Quantity; }
    public class ItemUnequippedEvent { public string ItemId; public EquipSlot Slot; }
    public class NightStartedEvent { public int DayNumber; }
    public class PlayerDamagedEvent { public float Amount; public DamageType Type; public Vector3 HitPoint; }
    public class PlayerDiedEvent { public GameObject Player; }
    public class PlayerHealedEvent { public float Amount; }
    public class PlayerLevelUpEvent { public int NewLevel; public string ClassName; }
    public class QuestCompletedEvent { public string QuestId; public int XPReward; }
    public class QuestFailedEvent { public string QuestId; }
    public class QuestObjectiveUpdatedEvent { public string QuestId; public string ObjectiveId; public int Current; public int Target; }
    public class QuestStartedEvent { public string QuestId; }
    public class SeasonChangedEvent { public Season NewSeason; }
    public class WeatherChangedEvent { public WeatherType NewWeather; }
    public class WorldSavedEvent { public string SlotName; }
}
