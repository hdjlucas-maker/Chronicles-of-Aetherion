using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;
using Aetherion.Core;

namespace Aetherion.World
{
    [Serializable]
    public class BiomeData
    {
        public int    Id;
        public string Name;
        public string Category;       // "Forest","Desert","Mountain","Swamp","Ocean","Special"...
        public int    KingdomId;      // which of the 12 kingdoms this biome belongs to

        // ─── Climate ──────────────────────────────────────────────────────────
        public float TemperatureMin;  // -1 (arctic) to 1 (volcanic)
        public float TemperatureMax;
        public float HumidityMin;     // 0 (arid) to 1 (rainforest)
        public float HumidityMax;
        public float AltitudeMin;     // 0-1 normalized
        public float AltitudeMax;
        public float MagicMin;        // 0 (mundane) to 1 (pure magic)
        public float MagicMax;

        // ─── Terrain ──────────────────────────────────────────────────────────
        public int   SurfaceBlockId;
        public int   SubSurfaceBlockId;
        public int   StoneBlockId;
        public int   WaterBlockId;
        public int   BedrockBlockId;
        public float HeightScale;     // multiplier for terrain height
        public float HeightOffset;    // base height
        public float TerrainRoughness;
        public float CaveFrequency;
        public float OreFrequency;

        // ─── Decoration ───────────────────────────────────────────────────────
        public string[] TreeTypes;
        public float    TreeDensity;
        public string[] PlantTypes;
        public float    PlantDensity;
        public string[] StructureIds;
        public float    StructureFrequency;

        // ─── Creatures ────────────────────────────────────────────────────────
        public string[] DayCreatures;
        public string[] NightCreatures;
        public string[] BossIds;
        public float    CreatureDensity;

        // ─── Atmosphere ───────────────────────────────────────────────────────
        public Color  FogColor;
        public float  FogDensity;
        public Color  SkyColor;
        public Color  AmbientLight;
        public string AmbientSoundId;
        public string MusicTrackId;

        // ─── Special ──────────────────────────────────────────────────────────
        public bool   IsUnderground;
        public bool   IsFloating;
        public bool   IsDangerous;    // hostile by default
        public float  CorruptionLevel; // 0-1
        public string SpecialEffect;  // "MagicParticles","AcidRain","Blizzard"...
    }

    /// <summary>
    /// Loads all 200+ biome definitions and selects the correct biome
    /// for any world position using temperature/humidity/altitude/magic sampling.
    /// </summary>
    public class BiomeManager : AetherionSystem<BiomeManager>
    {
        private List<BiomeData> _biomes = new();
        private int _seed;

        protected override void Awake()
        {
            base.Awake();
            LoadBiomes();
        }

        public void SetSeed(int seed) => _seed = seed;

        private void LoadBiomes()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Data", "biomes.json");
            string json;
#if UNITY_ANDROID && !UNITY_EDITOR
            var www = new UnityEngine.Networking.UnityWebRequest(path);
            www.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
            www.SendWebRequest();
            while (!www.isDone) { }
            json = www.downloadHandler.text;
#else
            json = File.ReadAllText(path);
#endif
            _biomes = JsonConvert.DeserializeObject<List<BiomeData>>(json);
            Debug.Log($"[BiomeManager] Loaded {_biomes.Count} biomes.");
        }

        // ─── Biome Selection ──────────────────────────────────────────────────

        /// <summary>
        /// Returns the biome at a given world XZ position.
        /// Uses 4D climate space: temperature, humidity, altitude, magic.
        /// </summary>
        public BiomeData GetBiome(float worldX, float worldZ)
        {
            float temp     = SampleTemperature(worldX, worldZ);
            float humidity = SampleHumidity(worldX, worldZ);
            float altitude = SampleAltitude(worldX, worldZ);
            float magic    = SampleMagic(worldX, worldZ);

            return FindBestBiome(temp, humidity, altitude, magic);
        }

        public BiomeData GetBiomeById(int id)
            => _biomes.Find(b => b.Id == id);

        // ─── Climate Sampling ─────────────────────────────────────────────────

        public float SampleTemperature(float x, float z)
            => NoiseGenerator.FBM(x, z, _seed + 100, 4, 0.002f);

        public float SampleHumidity(float x, float z)
            => NoiseGenerator.FBM(x, z, _seed + 200, 4, 0.002f);

        public float SampleAltitude(float x, float z)
            => NoiseGenerator.WarpedFBM(x, z, _seed + 300, 5, 0.003f);

        public float SampleMagic(float x, float z)
            => NoiseGenerator.Cellular(x, z, _seed + 400, 0.005f);

        // ─── Biome Matching ───────────────────────────────────────────────────

        private BiomeData FindBestBiome(float temp, float humidity, float altitude, float magic)
        {
            BiomeData best = _biomes[0];
            float bestScore = float.MaxValue;

            foreach (var biome in _biomes)
            {
                // Check if within range
                if (temp     < biome.TemperatureMin || temp     > biome.TemperatureMax) continue;
                if (humidity < biome.HumidityMin    || humidity > biome.HumidityMax)    continue;
                if (altitude < biome.AltitudeMin    || altitude > biome.AltitudeMax)    continue;
                if (magic    < biome.MagicMin       || magic    > biome.MagicMax)       continue;

                // Score = distance to biome center in climate space
                float tc = (biome.TemperatureMin + biome.TemperatureMax) * 0.5f;
                float hc = (biome.HumidityMin    + biome.HumidityMax)    * 0.5f;
                float ac = (biome.AltitudeMin    + biome.AltitudeMax)    * 0.5f;
                float mc = (biome.MagicMin       + biome.MagicMax)       * 0.5f;

                float score = (temp - tc) * (temp - tc)
                            + (humidity - hc) * (humidity - hc)
                            + (altitude - ac) * (altitude - ac)
                            + (magic - mc) * (magic - mc);

                if (score < bestScore)
                {
                    bestScore = score;
                    best = biome;
                }
            }

            return best;
        }

        /// <summary>
        /// Returns a blended set of up to 4 biomes for smooth transitions.
        /// </summary>
        public (BiomeData biome, float weight)[] GetBlendedBiomes(float worldX, float worldZ, int count = 4)
        {
            float temp     = SampleTemperature(worldX, worldZ);
            float humidity = SampleHumidity(worldX, worldZ);
            float altitude = SampleAltitude(worldX, worldZ);
            float magic    = SampleMagic(worldX, worldZ);

            var scored = new List<(BiomeData, float)>();
            foreach (var biome in _biomes)
            {
                float tc = (biome.TemperatureMin + biome.TemperatureMax) * 0.5f;
                float hc = (biome.HumidityMin    + biome.HumidityMax)    * 0.5f;
                float ac = (biome.AltitudeMin    + biome.AltitudeMax)    * 0.5f;
                float mc = (biome.MagicMin       + biome.MagicMax)       * 0.5f;

                float dist = Mathf.Sqrt(
                    (temp - tc) * (temp - tc) +
                    (humidity - hc) * (humidity - hc) +
                    (altitude - ac) * (altitude - ac) +
                    (magic - mc) * (magic - mc));

                scored.Add((biome, dist));
            }

            scored.Sort((a, b) => a.Item2.CompareTo(b.Item2));

            var result = new (BiomeData, float)[Mathf.Min(count, scored.Count)];
            float totalWeight = 0f;

            for (int i = 0; i < result.Length; i++)
            {
                float w = 1f / (scored[i].Item2 + 0.001f);
                result[i] = (scored[i].Item1, w);
                totalWeight += w;
            }

            // Normalize weights
            for (int i = 0; i < result.Length; i++)
                result[i] = (result[i].Item1, result[i].Item2 / totalWeight);

            return result;
        }

        public IReadOnlyList<BiomeData> AllBiomes => _biomes;
    }
}
