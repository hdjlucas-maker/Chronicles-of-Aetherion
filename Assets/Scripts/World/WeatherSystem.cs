using System.Collections;
using UnityEngine;
using Aetherion.Core;

namespace Aetherion.World
{
    /// <summary>
    /// Manages dynamic weather: rain, snow, storms, fog, acid rain, magic storms.
    /// Integrates with SeasonManager for seasonal weather probabilities.
    /// </summary>
    public class WeatherSystem : AetherionSystem<WeatherSystem>
    {
        [Header("Weather")]
        [SerializeField] private WeatherType _currentWeather = WeatherType.Clear;
        [SerializeField] private float _weatherChangeCooldown = 300f; // seconds

        [Header("Particle Systems")]
        [SerializeField] private ParticleSystem _rainParticles;
        [SerializeField] private ParticleSystem _snowParticles;
        [SerializeField] private ParticleSystem _stormParticles;
        [SerializeField] private ParticleSystem _fogParticles;
        [SerializeField] private ParticleSystem _magicParticles;

        [Header("Audio")]
        [SerializeField] private AudioSource _weatherAudio;
        [SerializeField] private AudioClip   _rainSound;
        [SerializeField] private AudioClip   _stormSound;
        [SerializeField] private AudioClip   _blizzardSound;

        [Header("Lighting")]
        [SerializeField] private Light _sunLight;

        private float _weatherTimer;
        private SeasonManager _seasonManager;

        public WeatherType CurrentWeather => _currentWeather;

        protected override void Awake()
        {
            base.Awake();
        }

        private void Start()
        {
            _seasonManager = ServiceLocator.Get<SeasonManager>();
            ApplyWeather(_currentWeather);
            StartCoroutine(WeatherChangeLoop());
        }

        // ─── Weather Loop ─────────────────────────────────────────────────────
        private IEnumerator WeatherChangeLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(_weatherChangeCooldown + Random.Range(-60f, 60f));
                var newWeather = PickNextWeather();
                if (newWeather != _currentWeather)
                    StartCoroutine(TransitionWeather(newWeather));
            }
        }

        private WeatherType PickNextWeather()
        {
            var season = _seasonManager?.CurrentSeason ?? Season.Summer;

            // Weighted random based on season
            float roll = Random.value;
            return season switch
            {
                Season.Spring => roll < 0.4f ? WeatherType.Rain
                              : roll < 0.6f ? WeatherType.Cloudy
                              : roll < 0.7f ? WeatherType.Storm
                              : WeatherType.Clear,

                Season.Summer => roll < 0.6f ? WeatherType.Clear
                              : roll < 0.75f ? WeatherType.Cloudy
                              : roll < 0.85f ? WeatherType.Rain
                              : roll < 0.9f  ? WeatherType.Storm
                              : WeatherType.Fog,

                Season.Autumn => roll < 0.35f ? WeatherType.Rain
                              : roll < 0.55f ? WeatherType.Fog
                              : roll < 0.7f  ? WeatherType.Cloudy
                              : roll < 0.8f  ? WeatherType.Storm
                              : WeatherType.Clear,

                Season.Winter => roll < 0.5f ? WeatherType.Snow
                              : roll < 0.7f ? WeatherType.Blizzard
                              : roll < 0.85f ? WeatherType.Cloudy
                              : WeatherType.Clear,

                _ => WeatherType.Clear
            };
        }

        private IEnumerator TransitionWeather(WeatherType newWeather)
        {
            // Fade out current
            yield return FadeParticles(false);

            _currentWeather = newWeather;
            ApplyWeather(newWeather);

            // Fade in new
            yield return FadeParticles(true);

            GameEvents.Publish(new WeatherChangedEvent { NewWeather = newWeather });
        }

        // ─── Apply ────────────────────────────────────────────────────────────
        private void ApplyWeather(WeatherType weather)
        {
            // Stop all
            StopAllParticles();
            if (_weatherAudio != null) _weatherAudio.Stop();

            switch (weather)
            {
                case WeatherType.Clear:
                    SetFog(0.002f, Color.white);
                    SetSunIntensityMultiplier(1f);
                    break;

                case WeatherType.Cloudy:
                    SetFog(0.005f, new Color(0.7f, 0.7f, 0.8f));
                    SetSunIntensityMultiplier(0.7f);
                    break;

                case WeatherType.Rain:
                case WeatherType.HeavyRain:
                    PlayParticles(_rainParticles, weather == WeatherType.HeavyRain ? 2f : 1f);
                    PlayAudio(_rainSound);
                    SetFog(0.015f, new Color(0.5f, 0.55f, 0.6f));
                    SetSunIntensityMultiplier(0.4f);
                    break;

                case WeatherType.Storm:
                    PlayParticles(_rainParticles, 3f);
                    PlayParticles(_stormParticles, 1f);
                    PlayAudio(_stormSound);
                    SetFog(0.03f, new Color(0.3f, 0.3f, 0.35f));
                    SetSunIntensityMultiplier(0.2f);
                    StartCoroutine(LightningLoop());
                    break;

                case WeatherType.Snow:
                    PlayParticles(_snowParticles, 1f);
                    SetFog(0.01f, new Color(0.85f, 0.9f, 1f));
                    SetSunIntensityMultiplier(0.6f);
                    break;

                case WeatherType.Blizzard:
                    PlayParticles(_snowParticles, 4f);
                    PlayAudio(_blizzardSound);
                    SetFog(0.05f, new Color(0.8f, 0.85f, 1f));
                    SetSunIntensityMultiplier(0.1f);
                    break;

                case WeatherType.Fog:
                    PlayParticles(_fogParticles, 1f);
                    SetFog(0.04f, new Color(0.7f, 0.75f, 0.8f));
                    SetSunIntensityMultiplier(0.5f);
                    break;

                case WeatherType.MagicStorm:
                    PlayParticles(_magicParticles, 2f);
                    SetFog(0.02f, new Color(0.4f, 0.2f, 0.6f));
                    SetSunIntensityMultiplier(0.3f);
                    break;

                case WeatherType.AcidicRain:
                    PlayParticles(_rainParticles, 1.5f);
                    SetFog(0.02f, new Color(0.4f, 0.6f, 0.2f));
                    SetSunIntensityMultiplier(0.4f);
                    break;
            }
        }

        // ─── Helpers ──────────────────────────────────────────────────────────
        private void StopAllParticles()
        {
            _rainParticles?.Stop();
            _snowParticles?.Stop();
            _stormParticles?.Stop();
            _fogParticles?.Stop();
            _magicParticles?.Stop();
        }

        private void PlayParticles(ParticleSystem ps, float rateMultiplier = 1f)
        {
            if (ps == null) return;
            var emission = ps.emission;
            emission.rateOverTimeMultiplier = rateMultiplier;
            ps.Play();
        }

        private void PlayAudio(AudioClip clip)
        {
            if (_weatherAudio == null || clip == null) return;
            _weatherAudio.clip = clip;
            _weatherAudio.loop = true;
            _weatherAudio.Play();
        }

        private void SetFog(float density, Color color)
        {
            RenderSettings.fogDensity = density;
            RenderSettings.fogColor   = color;
        }

        private void SetSunIntensityMultiplier(float mult)
        {
            if (_sunLight != null)
                _sunLight.intensity = Mathf.Lerp(_sunLight.intensity, mult, Time.deltaTime * 0.5f);
        }

        private IEnumerator FadeParticles(bool fadeIn)
        {
            yield return new WaitForSeconds(fadeIn ? 0f : 2f);
        }

        private IEnumerator LightningLoop()
        {
            while (_currentWeather == WeatherType.Storm)
            {
                yield return new WaitForSeconds(Random.Range(5f, 20f));
                if (_sunLight != null)
                {
                    float orig = _sunLight.intensity;
                    _sunLight.intensity = 3f;
                    yield return new WaitForSeconds(0.1f);
                    _sunLight.intensity = orig;
                }
            }
        }

        public void ForceWeather(WeatherType weather)
        {
            StopAllCoroutines();
            StartCoroutine(TransitionWeather(weather));
            StartCoroutine(WeatherChangeLoop());
        }
    }
}
