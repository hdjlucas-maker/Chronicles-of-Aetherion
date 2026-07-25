# Chronicles of Aetherion — Unity 6 Project

## Overview
A AAA-quality Android voxel survival/exploration/building game with a fully original medieval fantasy universe.

## Requirements
- **Unity 6** (6000.0.x or later)
- **Android Build Support** module installed
- **URP** (Universal Render Pipeline) — included via Packages/manifest.json

## Setup Instructions

### 1. Open the Project
1. Launch Unity Hub
2. Click **Add** → **Add project from disk**
3. Select the `ChroniclesOfAetherion/` folder
4. Open with Unity 6

### 2. Install Packages
Unity will automatically install all packages from `Packages/manifest.json`:
- Universal Render Pipeline (URP) 17.0.3
- Input System 1.8.2
- Addressables 2.2.2
- TextMeshPro 3.2.0
- Cinemachine 3.1.2
- AI Navigation 2.0.5
- Newtonsoft.Json 3.2.1

### 3. Configure Android Build
1. Go to **File → Build Settings**
2. Select **Android** platform
3. Click **Switch Platform**
4. Set **Minimum API Level** to Android 10 (API 29)
5. Set **Target Architecture** to ARM64
6. Set **Scripting Backend** to IL2CPP

### 4. URP Setup
1. Go to **Edit → Project Settings → Graphics**
2. Assign the URP Asset from `Assets/Settings/URPAsset_Medium.asset`

### 5. Input System
The project uses Unity's new Input System. If prompted, select **Both** input systems.

## Project Structure

```
Assets/
├── Scripts/
│   ├── Core/           # GameManager, Events, ObjectPool, ServiceLocator
│   ├── Voxel/          # VoxelEngine, Chunk, ChunkMeshBuilder, BlockRegistry
│   ├── World/          # WorldGenerator, BiomeManager, DayNightCycle, Weather
│   ├── Player/         # PlayerController, Stats, Combat, Movement, Camera
│   ├── Combat/         # CombatSystem, MagicSystem, StatusEffects
│   ├── AI/             # CreatureAI, AIStateMachine, CreatureSpawner
│   ├── NPC/            # NPCBrain, Schedule, Memory, Dialogue, Trade
│   ├── Inventory/      # InventorySystem, ItemData, ItemDatabase, Equipment
│   ├── Crafting/       # CraftingSystem, Recipes, Stations
│   ├── Building/       # BuildingSystem, BlockPlacer, BlockBreaker
│   ├── Quest/          # QuestSystem, QuestData, Objectives
│   ├── RPG/            # LevelSystem, ClassSystem, AttributeSystem
│   ├── WorldSim/       # WorldSimulator, KingdomManager, FactionSystem
│   ├── Save/           # SaveSystem, SaveData
│   ├── Boss/           # BossController, BossPhaseManager, BossArena
│   ├── Traps/          # TrapSystem, TrapController
│   ├── Multiplayer/    # NetworkManager (stubs for future implementation)
│   ├── Achievements/   # AchievementSystem
│   ├── UI/             # UIManager, HUDController, MobileControls
│   ├── Audio/          # AudioManager
│   └── Optimization/   # MobileOptimizer, ChunkLoadManager, LODManager
├── Scenes/
│   ├── BootScene.unity
│   ├── MainMenuScene.unity
│   ├── GameScene.unity
│   └── LoadingScene.unity
├── Shaders/
│   ├── VoxelLit.shader         # Main voxel shader (URP PBR)
│   ├── Water.shader            # Animated water with depth fade
│   ├── SkyboxDayNight.shader   # Procedural day/night skybox
│   ├── Fog.shader              # Volumetric fog
│   └── ParticleWeather.shader  # Rain/snow particles
└── StreamingAssets/Data/
    ├── blocks.json     # 30+ block definitions
    ├── items.json      # 100+ item definitions
    ├── creatures.json  # 49 creature definitions
    ├── bosses.json     # 10 boss definitions
    ├── recipes.json    # 500 crafting recipes
    ├── quests.json     # 50 quest definitions
    ├── biomes.json     # 132 biome definitions
    └── dialogues.json  # 20 NPC dialogue trees
```

## Key Systems

### Voxel Engine
- Chunk-based world (16x256x16 blocks per chunk)
- Multithreaded mesh generation
- Greedy meshing for performance
- DDA raycasting for block interaction

### World Generation
- Procedural terrain using multi-octave Perlin noise
- 132+ biomes with temperature/humidity classification
- Automatic structure generation (castles, ruins, dungeons)
- 12 kingdoms with unique characteristics

### AI Systems
- Utility-based AI state machine (Idle, Patrol, Chase, Attack, Flee)
- NPC daily schedules (sleep, work, socialize)
- NPC memory and relationship systems
- Offline world simulation

### Mobile Optimization
- Dynamic quality scaling (Low/Medium/High)
- Target: 60 FPS on mid-range Android devices
- Chunk streaming based on player position
- Object pooling for all spawned entities

## Lore Reference
See the full GDD at:
https://static.teamily.ai/sites/4ddb3b32-d3c4-47e3-978d-2b774efa1052/webpages/aetherion-gdd/index.html

## Development Roadmap
1. **Phase 1** (Months 1-3): Core engine, voxel world, basic player
2. **Phase 2** (Months 4-6): Combat, AI, first biomes
3. **Phase 3** (Months 7-9): NPCs, quests, crafting
4. **Phase 4** (Months 10-12): Bosses, dungeons, world simulation
5. **Phase 5** (Months 13-18): Content expansion, polish, optimization
6. **Phase 6** (Months 19-24): Beta testing, multiplayer, launch

## License
All code is provided for educational and development purposes.
Chronicles of Aetherion is an original IP.
