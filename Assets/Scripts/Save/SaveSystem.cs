using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Newtonsoft.Json;
using Aetherion.Core;

namespace Aetherion.Save
{
    [Serializable]
    public class SaveData
    {
        public string   Version = "1.0.0";
        public string   SaveDate;
        public int      WorldSeed;
        public int      PlaytimeSeconds;
        public SettingsData Settings;
        public PlayerSaveData Player;
        public WorldSaveData  World;
    }

    [Serializable]
    public class SaveSlotInfo
    {
        public int    slotId;
        public string playerName;
        public int    playerLevel;
    }

    [Serializable]
    public class SettingsData
    {
        public int   QualityLevel = 1;
        public float MasterVolume = 1f;
        public float MusicVolume  = 0.8f;
        public float SFXVolume    = 1f;
        public bool  ShowFPS      = false;
        public int   RenderDistance = 8;
    }

    [Serializable]
    public class PlayerSaveData
    {
        public Vector3 Position;
        public float   Rotation;
        public Player.PlayerStatsData Stats;
        public Inventory.InventorySaveData Inventory;
        public int     Level;
        public float   XP;
        public string  ClassName;
        public string  PlayerName;
        public string[] DiscoveredRecipes;
        public System.Collections.Generic.Dictionary<string, Quest.QuestStatus> QuestStatus;
    }

    [Serializable]
    public class WorldSaveData
    {
        public float   TimeOfDay;
        public int     DayNumber;
        public string  CurrentSeason;
        public string  CurrentWeather;
        public System.Collections.Generic.Dictionary<string, float> FactionReputations;
        public System.Collections.Generic.Dictionary<string, object> KingdomStates;
    }

    /// <summary>
    /// Save system: serializes all game state to JSON on Android persistent storage.
    /// Supports multiple save slots and auto-save.
    /// </summary>
    public class SaveSystem : AetherionSystem<SaveSystem>
    {
        [Header("Save Settings")]
        [SerializeField] private string _saveSlot    = "slot_01";
        [SerializeField] private float  _autoSaveInterval = 300f; // 5 minutes

        private SaveData _currentSave;
        private float    _autoSaveTimer;
        private bool     _isSaving;

        public bool     HasSave     => File.Exists(GetSavePath(_saveSlot));
        public SaveData CurrentSave => _currentSave;

        private string SaveDirectory => Path.Combine(Application.persistentDataPath, "Saves");

        protected override void Awake()
        {
            base.Awake();
            Directory.CreateDirectory(SaveDirectory);
        }

        private void Update()
        {
            if (GameManager.Instance?.CurrentState != GameManager.GameState.Playing) return;

            _autoSaveTimer += Time.deltaTime;
            if (_autoSaveTimer >= _autoSaveInterval)
            {
                _autoSaveTimer = 0f;
                StartCoroutine(SaveAsync());
            }
        }

        // ─── New Game ─────────────────────────────────────────────────────────
        public void NewGame(int worldSeed)
        {
            _currentSave = new SaveData
            {
                WorldSeed = worldSeed,
                SaveDate  = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                Settings  = new SettingsData(),
                Player    = new PlayerSaveData { Level = 1, ClassName = "warrior", PlayerName = "Aventureiro" },
                World     = new WorldSaveData  { TimeOfDay = 0.25f, DayNumber = 1, CurrentSeason = "Spring" }
            };
        }

        // ─── Save ─────────────────────────────────────────────────────────────
        public IEnumerator SaveAsync()
        {
            if (_isSaving) yield break;
            _isSaving = true;

            CollectSaveData();

            var task = Task.Run(() => WriteSaveFile(_saveSlot, _currentSave));
            yield return new WaitUntil(() => task.IsCompleted);

            _isSaving = false;

            if (task.IsFaulted)
                Debug.LogError($"[SaveSystem] Save failed: {task.Exception}");
            else
            {
                GameEvents.Publish(new WorldSavedEvent { SlotName = _saveSlot });
                Debug.Log($"[SaveSystem] Saved to {_saveSlot}");
            }
        }

        public void SaveImmediate()
        {
            CollectSaveData();
            WriteSaveFile(_saveSlot, _currentSave);
        }

        public List<SaveSlotInfo> GetAllSaveSlots()
        {
            var slots = new List<SaveSlotInfo>();
            if (!Directory.Exists(SaveDirectory)) return slots;

            foreach (var file in Directory.GetFiles(SaveDirectory, "slot_*.json"))
            {
                var fileName = Path.GetFileNameWithoutExtension(file);
                if (fileName.StartsWith("slot_"))
                {
                    var suffix = fileName.Substring("slot_".Length);
                    if (int.TryParse(suffix, out int slotId))
                    {
                        try
                        {
                            var save = ReadSaveFile(fileName);
                            var playerName = save?.Player?.PlayerName ?? "Aventureiro";
                            var playerLevel = save?.Player?.Level ?? 1;
                            slots.Add(new SaveSlotInfo { slotId = slotId, playerName = playerName, playerLevel = playerLevel });
                        }
                        catch
                        {
                            slots.Add(new SaveSlotInfo { slotId = slotId, playerName = "Corrompido", playerLevel = 1 });
                        }
                    }
                }
            }
            slots.Sort((a, b) => a.slotId.CompareTo(b.slotId));
            return slots;
        }

        private void CollectSaveData()
        {
            if (_currentSave == null) return;

            _currentSave.SaveDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

            // Player
            var player = FindFirstObjectByType<Player.PlayerController>();
            if (player != null)
            {
                _currentSave.Player.Position = player.transform.position;
                _currentSave.Player.Rotation = player.transform.eulerAngles.y;
            }

            var stats = FindFirstObjectByType<Player.PlayerStats>();
            if (stats != null)
                _currentSave.Player.Stats = stats.Serialize();

            var inventory = ServiceLocator.Get<Inventory.InventorySystem>();
            if (inventory != null)
                _currentSave.Player.Inventory = inventory.Serialize();

            var levelSys = ServiceLocator.Get<RPG.LevelSystem>();
            if (levelSys != null)
            {
                _currentSave.Player.Level = levelSys.CurrentLevel;
                _currentSave.Player.XP    = levelSys.CurrentXP;
            }

            var craftSys = ServiceLocator.Get<Crafting.CraftingSystem>();
            if (craftSys != null)
                _currentSave.Player.DiscoveredRecipes = craftSys.SerializeDiscovered();

            var questSys = ServiceLocator.Get<Quest.QuestSystem>();
            if (questSys != null)
                _currentSave.Player.QuestStatus = questSys.SerializeStatus();

            // World
            var dayNight = ServiceLocator.Get<World.DayNightCycle>();
            if (dayNight != null)
            {
                _currentSave.World.TimeOfDay = dayNight.TimeOfDay;
                _currentSave.World.DayNumber = dayNight.DayNumber;
            }

            var season = ServiceLocator.Get<World.SeasonManager>();
            if (season != null)
                _currentSave.World.CurrentSeason = season.GetSeasonName();

            var weather = ServiceLocator.Get<World.WeatherSystem>();
            if (weather != null)
                _currentSave.World.CurrentWeather = weather.CurrentWeather.ToString();
        }

        // ─── Load ─────────────────────────────────────────────────────────────
        public IEnumerator LoadAsync()
        {
            string path = GetSavePath(_saveSlot);
            if (!File.Exists(path))
            {
                _currentSave = new SaveData();
                yield break;
            }

            var task = Task.Run(() => ReadSaveFile(_saveSlot));
            yield return new WaitUntil(() => task.IsCompleted);

            if (task.IsFaulted)
            {
                Debug.LogError($"[SaveSystem] Load failed: {task.Exception}");
                _currentSave = new SaveData();
            }
            else
            {
                _currentSave = task.Result;
                Debug.Log($"[SaveSystem] Loaded from {_saveSlot}");
            }
        }

        public void ApplySaveData()
        {
            if (_currentSave?.Player == null) return;

            // Apply player position
            var player = FindFirstObjectByType<Player.PlayerMovement>();
            player?.TeleportTo(_currentSave.Player.Position);

            // Apply stats
            var stats = FindFirstObjectByType<Player.PlayerStats>();
            if (stats != null && _currentSave.Player.Stats != null)
                stats.Deserialize(_currentSave.Player.Stats);

            // Apply inventory
            var inventory = ServiceLocator.Get<Inventory.InventorySystem>();
            if (inventory != null && _currentSave.Player.Inventory != null)
                inventory.Deserialize(_currentSave.Player.Inventory);

            // Apply level
            var levelSys = ServiceLocator.Get<RPG.LevelSystem>();
            levelSys?.SetLevel(_currentSave.Player.Level, _currentSave.Player.XP);

            // Apply class
            var classSys = ServiceLocator.Get<RPG.ClassSystem>();
            classSys?.SelectClass(_currentSave.Player.ClassName ?? "warrior");

            // Apply recipes
            var craftSys = ServiceLocator.Get<Crafting.CraftingSystem>();
            if (craftSys != null && _currentSave.Player.DiscoveredRecipes != null)
                craftSys.DeserializeDiscovered(_currentSave.Player.DiscoveredRecipes);

            // Apply quests
            var questSys = ServiceLocator.Get<Quest.QuestSystem>();
            if (questSys != null && _currentSave.Player.QuestStatus != null)
                questSys.DeserializeStatus(_currentSave.Player.QuestStatus);

            // Apply world state
            var dayNight = ServiceLocator.Get<World.DayNightCycle>();
            dayNight?.SetTime(_currentSave.World.TimeOfDay);
        }

        // ─── Chunk Save ───────────────────────────────────────────────────────
        public void SaveChunk(Vector2Int coord, Voxel.Chunk chunk)
        {
            string path = Path.Combine(SaveDirectory, _saveSlot, $"chunk_{coord.x}_{coord.y}.bin");
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            var blocks = chunk.GetBlocksRaw();
            var bytes  = new byte[blocks.Length * 2];
            Buffer.BlockCopy(blocks, 0, bytes, 0, bytes.Length);
            File.WriteAllBytes(path, bytes);
        }

        public bool LoadChunk(Vector2Int coord, Voxel.Chunk chunk)
        {
            string path = Path.Combine(SaveDirectory, _saveSlot, $"chunk_{coord.x}_{coord.y}.bin");
            if (!File.Exists(path)) return false;

            var bytes  = File.ReadAllBytes(path);
            var blocks = new Voxel.BlockState[bytes.Length / 2];
            Buffer.BlockCopy(bytes, 0, blocks, 0, bytes.Length);
            chunk.SetBlocksRaw(blocks);
            return true;
        }

        // ─── File I/O ─────────────────────────────────────────────────────────
        private void WriteSaveFile(string slot, SaveData data)
        {
            string path = GetSavePath(slot);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string json = JsonConvert.SerializeObject(data, Formatting.Indented);
            File.WriteAllText(path, json);
        }

        private SaveData ReadSaveFile(string slot)
        {
            string path = GetSavePath(slot);
            string json = File.ReadAllText(path);
            return JsonConvert.DeserializeObject<SaveData>(json);
        }

        private string GetSavePath(string slot)
            => Path.Combine(SaveDirectory, $"{slot}.json");

        public void DeleteSave(string slot)
        {
            string path = GetSavePath(slot);
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
