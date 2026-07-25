using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Aetherion.Core;

namespace Aetherion.Audio
{
    /// <summary>
    /// Central audio manager. Handles SFX (pooled AudioSources), music, and ambient sounds.
    /// Supports 3D positional audio and volume categories.
    /// </summary>
    public class AudioManager : AetherionSystem<AudioManager>
    {
        [Header("Volume")]
        [SerializeField] private float _masterVolume = 1f;
        [SerializeField] private float _musicVolume  = 0.8f;
        [SerializeField] private float _sfxVolume    = 1f;
        [SerializeField] private float _ambientVolume = 0.6f;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource _musicSource;
        [SerializeField] private AudioSource _ambientSource;
        [SerializeField] private int         _sfxPoolSize = 20;

        [Header("Audio Clips")]
        [SerializeField] private AudioClip[] _musicTracks;
        [SerializeField] private AudioClip[] _sfxClips;

        private Queue<AudioSource>           _sfxPool = new();
        private Dictionary<string, AudioClip> _clipMap = new();
        private string _currentBossMusic;

        protected override void Awake()
        {
            base.Awake();
            InitializeSFXPool();
            BuildClipMap();
        }

        private void InitializeSFXPool()
        {
            for (int i = 0; i < _sfxPoolSize; i++)
            {
                var go = new GameObject($"SFX_Source_{i}");
                go.transform.SetParent(transform);
                var src = go.AddComponent<AudioSource>();
                src.spatialBlend = 1f; // 3D
                src.rolloffMode  = AudioRolloffMode.Linear;
                src.maxDistance  = 50f;
                _sfxPool.Enqueue(src);
            }
        }

        private void BuildClipMap()
        {
            if (_sfxClips == null) return;
            foreach (var clip in _sfxClips)
                if (clip != null) _clipMap[clip.name] = clip;
        }

        // ─── SFX ──────────────────────────────────────────────────────────────
        public void PlaySFX(string clipName, Vector3 position = default)
        {
            if (string.IsNullOrEmpty(clipName)) return;

            if (!_clipMap.TryGetValue(clipName, out var clip))
            {
                clip = Resources.Load<AudioClip>($"Audio/SFX/{clipName}");
                if (clip != null) _clipMap[clipName] = clip;
                else return;
            }

            if (_sfxPool.Count == 0) return;

            var src = _sfxPool.Dequeue();
            src.transform.position = position;
            src.clip    = clip;
            src.volume  = _sfxVolume * _masterVolume;
            src.Play();

            StartCoroutine(ReturnSFXSource(src, clip.length));
        }

        private IEnumerator ReturnSFXSource(AudioSource src, float delay)
        {
            yield return new WaitForSeconds(delay + 0.1f);
            src.Stop();
            _sfxPool.Enqueue(src);
        }

        // ─── Music ────────────────────────────────────────────────────────────
        public void PlayMusic(string trackName, bool loop = true, float fadeTime = 1f)
        {
            if (_musicSource == null) return;
            StartCoroutine(CrossfadeMusic(trackName, loop, fadeTime));
        }

        private IEnumerator CrossfadeMusic(string trackName, bool loop, float fadeTime)
        {
            // Fade out current
            float startVol = _musicSource.volume;
            float t = 0f;
            while (t < fadeTime)
            {
                t += Time.deltaTime;
                _musicSource.volume = Mathf.Lerp(startVol, 0f, t / fadeTime);
                yield return null;
            }

            // Switch track
            var clip = Resources.Load<AudioClip>($"Audio/Music/{trackName}");
            if (clip != null)
            {
                _musicSource.clip = clip;
                _musicSource.loop = loop;
                _musicSource.Play();
            }

            // Fade in
            t = 0f;
            float targetVol = _musicVolume * _masterVolume;
            while (t < fadeTime)
            {
                t += Time.deltaTime;
                _musicSource.volume = Mathf.Lerp(0f, targetVol, t / fadeTime);
                yield return null;
            }
        }

        public void PlayBossMusic(string bossId)
        {
            _currentBossMusic = bossId;
            PlayMusic($"Boss_{bossId}", true, 0.5f);
        }

        public void StopBossMusic()
        {
            _currentBossMusic = null;
            PlayMusic("Ambient_Exploration", true, 1f);
        }

        public void StopMusic(float fadeTime = 1f)
        {
            StartCoroutine(FadeOutMusic(fadeTime));
        }

        private IEnumerator FadeOutMusic(float fadeTime)
        {
            float startVol = _musicSource.volume;
            float t = 0f;
            while (t < fadeTime)
            {
                t += Time.deltaTime;
                _musicSource.volume = Mathf.Lerp(startVol, 0f, t / fadeTime);
                yield return null;
            }
            _musicSource.Stop();
        }

        // ─── Ambient ──────────────────────────────────────────────────────────
        public void PlayAmbient(string clipName)
        {
            if (_ambientSource == null) return;
            var clip = Resources.Load<AudioClip>($"Audio/Ambient/{clipName}");
            if (clip == null) return;
            _ambientSource.clip   = clip;
            _ambientSource.loop   = true;
            _ambientSource.volume = _ambientVolume * _masterVolume;
            _ambientSource.Play();
        }

        // ─── Volume Control ───────────────────────────────────────────────────
        public void SetMasterVolume(float v)
        {
            _masterVolume = Mathf.Clamp01(v);
            AudioListener.volume = _masterVolume;
        }

        public void SetMusicVolume(float v)
        {
            _musicVolume = Mathf.Clamp01(v);
            if (_musicSource != null) _musicSource.volume = _musicVolume * _masterVolume;
        }

        public void SetSFXVolume(float v) => _sfxVolume = Mathf.Clamp01(v);
    }
}
