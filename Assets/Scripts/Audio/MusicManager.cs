using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherion.Audio
{
    public enum MusicContext { MainMenu, Exploration, Combat, Boss, Dungeon, Town, Night, Storm, Victory, Defeat }

    [Serializable]
    public class MusicTrack
    {
        public string trackId;
        public string trackName;
        public AudioClip clip;
        public MusicContext context;
        public string biomeId;
        public float volume = 1f;
        public bool loop = true;
    }

    public class MusicManager : MonoBehaviour
    {
        public static MusicManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource _sourceA;
        [SerializeField] private AudioSource _sourceB;

        [Header("Tracks")]
        [SerializeField] private List<MusicTrack> _tracks = new();

        [Header("Settings")]
        [SerializeField] private float _crossfadeDuration = 2f;
        [SerializeField] private float _masterVolume = 0.8f;

        private AudioSource _activeSource;
        private AudioSource _inactiveSource;
        private MusicContext _currentContext = MusicContext.MainMenu;
        private string _currentBiomeId = "";
        private Coroutine _crossfadeCoroutine;

        public event Action<MusicTrack> OnTrackChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (_sourceA == null) _sourceA = gameObject.AddComponent<AudioSource>();
            if (_sourceB == null) _sourceB = gameObject.AddComponent<AudioSource>();
            _activeSource   = _sourceA;
            _inactiveSource = _sourceB;
        }

        // ─── Context Changes ─────────────────────────────────────────────────

        public void SetContext(MusicContext context, string biomeId = "")
        {
            if (context == _currentContext && biomeId == _currentBiomeId) return;
            _currentContext = context;
            _currentBiomeId = biomeId;
            PlayBestTrack();
        }

        public void OnEnterCombat()  => SetContext(MusicContext.Combat);
        public void OnExitCombat()   => SetContext(MusicContext.Exploration, _currentBiomeId);
        public void OnBossEncounter()=> SetContext(MusicContext.Boss);
        public void OnEnterTown()    => SetContext(MusicContext.Town);
        public void OnEnterDungeon() => SetContext(MusicContext.Dungeon);
        public void OnNightfall()    => SetContext(MusicContext.Night, _currentBiomeId);
        public void OnStorm()        => SetContext(MusicContext.Storm, _currentBiomeId);
        public void OnVictory()      => PlayOneShot(MusicContext.Victory);
        public void OnDefeat()       => PlayOneShot(MusicContext.Defeat);

        // ─── Track Selection ─────────────────────────────────────────────────

        private void PlayBestTrack()
        {
            // Try biome-specific first
            MusicTrack track = null;
            if (!string.IsNullOrEmpty(_currentBiomeId))
                track = _tracks.Find(t => t.context == _currentContext && t.biomeId == _currentBiomeId);

            // Fall back to context-only
            if (track == null)
                track = _tracks.Find(t => t.context == _currentContext && string.IsNullOrEmpty(t.biomeId));

            if (track == null) return;
            CrossfadeTo(track);
        }

        private void PlayOneShot(MusicContext context)
        {
            var track = _tracks.Find(t => t.context == context);
            if (track?.clip == null) return;
            _activeSource.PlayOneShot(track.clip, track.volume * _masterVolume);
        }

        // ─── Crossfade ───────────────────────────────────────────────────────

        private void CrossfadeTo(MusicTrack track)
        {
            if (track?.clip == null) return;
            if (_crossfadeCoroutine != null) StopCoroutine(_crossfadeCoroutine);
            _crossfadeCoroutine = StartCoroutine(CrossfadeCoroutine(track));
        }

        private IEnumerator CrossfadeCoroutine(MusicTrack track)
        {
            // Setup inactive source with new track
            _inactiveSource.clip   = track.clip;
            _inactiveSource.loop   = track.loop;
            _inactiveSource.volume = 0f;
            _inactiveSource.Play();

            float elapsed = 0f;
            float startVol = _activeSource.volume;

            while (elapsed < _crossfadeDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / _crossfadeDuration;
                _activeSource.volume   = Mathf.Lerp(startVol, 0f, t);
                _inactiveSource.volume = Mathf.Lerp(0f, track.volume * _masterVolume, t);
                yield return null;
            }

            _activeSource.Stop();
            _activeSource.volume = 0f;

            // Swap sources
            (_activeSource, _inactiveSource) = (_inactiveSource, _activeSource);
            OnTrackChanged?.Invoke(track);
        }

        // ─── Volume ──────────────────────────────────────────────────────────

        public void SetVolume(float volume)
        {
            _masterVolume = Mathf.Clamp01(volume);
            _activeSource.volume = _masterVolume;
        }

        public void FadeOut(float duration = 1f) => StartCoroutine(FadeOutCoroutine(duration));

        private IEnumerator FadeOutCoroutine(float duration)
        {
            float startVol = _activeSource.volume;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                _activeSource.volume = Mathf.Lerp(startVol, 0f, elapsed / duration);
                yield return null;
            }
            _activeSource.Stop();
        }
    }
}
