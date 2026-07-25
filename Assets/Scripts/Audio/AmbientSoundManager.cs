using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.Audio
{
    [Serializable]
    public class AmbientLayer
    {
        public string layerId;
        public string biomeId;
        public bool isNightVariant;
        public AudioClip clip;
        public float volume = 0.5f;
        public bool loop = true;
        [HideInInspector] public AudioSource source;
    }

    public class AmbientSoundManager : MonoBehaviour
    {
        public static AmbientSoundManager Instance { get; private set; }

        [Header("Ambient Layers")]
        [SerializeField] private List<AmbientLayer> _layers = new();
        [SerializeField] private float _fadeDuration = 3f;

        [Header("SFX")]
        [SerializeField] private AudioSource _sfxSource;
        [SerializeField] private float _sfxVolume = 1f;

        private string _currentBiomeId = "";
        private bool _isNight;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Create audio sources for each layer
            foreach (var layer in _layers)
            {
                layer.source = gameObject.AddComponent<AudioSource>();
                layer.source.clip   = layer.clip;
                layer.source.loop   = layer.loop;
                layer.source.volume = 0f;
                layer.source.spatialBlend = 0f; // 2D
            }

            if (_sfxSource == null) _sfxSource = gameObject.AddComponent<AudioSource>();
        }

        // ─── Biome / Time Changes ────────────────────────────────────────────

        public void SetBiome(string biomeId)
        {
            if (biomeId == _currentBiomeId) return;
            _currentBiomeId = biomeId;
            UpdateActiveLayers();
        }

        public void SetNight(bool isNight)
        {
            if (isNight == _isNight) return;
            _isNight = isNight;
            UpdateActiveLayers();
        }

        private void UpdateActiveLayers()
        {
            foreach (var layer in _layers)
            {
                bool shouldPlay = layer.biomeId == _currentBiomeId && layer.isNightVariant == _isNight;
                if (shouldPlay && !layer.source.isPlaying)
                    StartCoroutine(FadeLayer(layer, layer.volume));
                else if (!shouldPlay && layer.source.isPlaying)
                    StartCoroutine(FadeLayer(layer, 0f, stopOnComplete: true));
            }
        }

        private IEnumerator FadeLayer(AmbientLayer layer, float targetVolume, bool stopOnComplete = false)
        {
            if (!layer.source.isPlaying && targetVolume > 0f)
            {
                layer.source.volume = 0f;
                layer.source.Play();
            }

            float startVol = layer.source.volume;
            float elapsed = 0f;
            while (elapsed < _fadeDuration)
            {
                elapsed += Time.deltaTime;
                layer.source.volume = Mathf.Lerp(startVol, targetVolume, elapsed / _fadeDuration);
                yield return null;
            }
            layer.source.volume = targetVolume;
            if (stopOnComplete) layer.source.Stop();
        }

        // ─── SFX ─────────────────────────────────────────────────────────────

        public void PlaySFX(AudioClip clip, float volume = 1f)
        {
            if (clip == null) return;
            _sfxSource.PlayOneShot(clip, volume * _sfxVolume);
        }

        public void SetSFXVolume(float volume)
        {
            _sfxVolume = Mathf.Clamp01(volume);
        }

        // ─── Weather Sounds ──────────────────────────────────────────────────

        public void PlayRainAmbient()  => SetBiome("rain");
        public void PlayStormAmbient() => SetBiome("storm");
        public void PlaySnowAmbient()  => SetBiome("snow");
        public void StopWeatherAmbient() => SetBiome(_currentBiomeId);

        // ─── Default Layers ──────────────────────────────────────────────────

        public void RegisterLayer(string biomeId, AudioClip clip, bool isNight = false, float volume = 0.5f)
        {
            var layer = new AmbientLayer
            {
                layerId = $"{biomeId}_{(isNight ? "night" : "day")}",
                biomeId = biomeId,
                isNightVariant = isNight,
                clip = clip,
                volume = volume
            };
            layer.source = gameObject.AddComponent<AudioSource>();
            layer.source.clip = clip;
            layer.source.loop = true;
            layer.source.volume = 0f;
            _layers.Add(layer);
        }
    }
}
