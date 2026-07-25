using UnityEngine;

namespace Aetherion.World
{
    /// <summary>
    /// Multi-octave Perlin noise utilities for terrain generation.
    /// All methods are static and thread-safe.
    /// </summary>
    public static class NoiseGenerator
    {
        // ─── Fractal Brownian Motion ──────────────────────────────────────────
        public static float FBM(float x, float z, int seed, int octaves = 6,
                                float frequency = 0.005f, float amplitude = 1f,
                                float lacunarity = 2f, float persistence = 0.5f)
        {
            float value = 0f;
            float maxValue = 0f;
            float freq = frequency;
            float amp  = amplitude;

            for (int i = 0; i < octaves; i++)
            {
                float sx = (x + seed * 1000f) * freq;
                float sz = (z + seed * 1000f) * freq;
                value    += Mathf.PerlinNoise(sx, sz) * amp;
                maxValue += amp;
                freq     *= lacunarity;
                amp      *= persistence;
            }

            return value / maxValue; // normalized 0-1
        }

        /// <summary>
        /// 3D FBM using two 2D samples offset by a constant.
        /// </summary>
        public static float FBM3D(float x, float y, float z, int seed, int octaves = 4,
                                   float frequency = 0.01f)
        {
            float a = FBM(x, z, seed, octaves, frequency);
            float b = FBM(x + 31.41f, z + 27.18f, seed + 1, octaves, frequency);
            float c = FBM(y + 17.32f, z + 53.67f, seed + 2, octaves, frequency);
            return (a + b + c) / 3f;
        }

        /// <summary>
        /// Domain-warped FBM for more organic terrain shapes.
        /// </summary>
        public static float WarpedFBM(float x, float z, int seed, int octaves = 5,
                                       float frequency = 0.004f, float warpStrength = 80f)
        {
            float wx = FBM(x, z, seed, 3, frequency * 2f);
            float wz = FBM(x + 5.2f, z + 1.3f, seed + 1, 3, frequency * 2f);
            return FBM(x + warpStrength * wx, z + warpStrength * wz, seed, octaves, frequency);
        }

        /// <summary>
        /// Ridged noise for mountain ridges.
        /// </summary>
        public static float Ridged(float x, float z, int seed, int octaves = 5,
                                    float frequency = 0.003f)
        {
            float value = 0f;
            float maxValue = 0f;
            float freq = frequency;
            float amp  = 1f;

            for (int i = 0; i < octaves; i++)
            {
                float sx = (x + seed * 1000f) * freq;
                float sz = (z + seed * 1000f) * freq;
                float n  = Mathf.PerlinNoise(sx, sz);
                n = 1f - Mathf.Abs(n * 2f - 1f); // ridge
                n = n * n;
                value    += n * amp;
                maxValue += amp;
                freq     *= 2f;
                amp      *= 0.5f;
            }

            return value / maxValue;
        }

        /// <summary>
        /// Voronoi-like cellular noise for biome boundaries.
        /// </summary>
        public static float Cellular(float x, float z, int seed, float scale = 0.01f)
        {
            float sx = x * scale + seed;
            float sz = z * scale + seed;

            int ix = Mathf.FloorToInt(sx);
            int iz = Mathf.FloorToInt(sz);

            float minDist = float.MaxValue;

            for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
            {
                int cx = ix + dx;
                int cz = iz + dz;

                // Deterministic random point in cell
                float px = cx + Hash(cx, cz, seed);
                float pz = cz + Hash(cx + 1000, cz + 2000, seed);

                float dist = (sx - px) * (sx - px) + (sz - pz) * (sz - pz);
                if (dist < minDist) minDist = dist;
            }

            return Mathf.Clamp01(Mathf.Sqrt(minDist));
        }

        private static float Hash(int x, int z, int seed)
        {
            int h = x * 374761393 + z * 668265263 + seed * 2246822519;
            h = (h ^ (h >> 13)) * 1274126177;
            return (float)((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }

        /// <summary>
        /// Smooth step interpolation.
        /// </summary>
        public static float SmoothStep(float a, float b, float t)
            => Mathf.Lerp(a, b, t * t * (3f - 2f * t));

        /// <summary>
        /// Remap a value from [inMin,inMax] to [outMin,outMax].
        /// </summary>
        public static float Remap(float value, float inMin, float inMax, float outMin, float outMax)
            => outMin + (value - inMin) / (inMax - inMin) * (outMax - outMin);
    }
}
