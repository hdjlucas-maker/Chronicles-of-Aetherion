using UnityEngine;
using Aetherion.Core;

namespace Aetherion.World
{
    /// <summary>
    /// Controls the day/night cycle: sun/moon rotation, sky color, ambient light,
    /// fog, and time-of-day events. One in-game day = 20 real minutes by default.
    /// </summary>
    public class DayNightCycle : AetherionSystem<DayNightCycle>
    {
        // ─── Settings ─────────────────────────────────────────────────────────
        [Header("Time")]
        [SerializeField] private float _dayLengthMinutes = 20f;
        [SerializeField] [Range(0f, 1f)] private float _timeOfDay = 0.25f; // 0=midnight, 0.25=dawn
        [SerializeField] private int _dayNumber = 1;

        [Header("Sun")]
        [SerializeField] private Light _sunLight;
        [SerializeField] private Light _moonLight;
        [SerializeField] private Gradient _sunColor;
        [SerializeField] private AnimationCurve _sunIntensity;

        [Header("Sky")]
        [SerializeField] private Gradient _skyColor;
        [SerializeField] private Gradient _horizonColor;
        [SerializeField] private Gradient _fogColor;
        [SerializeField] private AnimationCurve _fogDensity;

        [Header("Ambient")]
        [SerializeField] private Gradient _ambientColor;

        // ─── State ────────────────────────────────────────────────────────────
        private float _dayLengthSeconds;
        private bool  _isDaytime = true;
        private bool  _paused    = false;

        // Time constants
        public const float DAWN  = 0.20f;
        public const float NOON  = 0.50f;
        public const float DUSK  = 0.75f;
        public const float NIGHT = 0.90f;

        // ─── Properties ───────────────────────────────────────────────────────
        public float TimeOfDay   => _timeOfDay;
        public int   DayNumber   => _dayNumber;
        public bool  IsDaytime   => _timeOfDay >= DAWN && _timeOfDay < DUSK;
        public bool  IsNight     => !IsDaytime;
        public float HourOfDay   => _timeOfDay * 24f;

        // ─── Init ─────────────────────────────────────────────────────────────
        protected override void Awake()
        {
            base.Awake();
            _dayLengthSeconds = _dayLengthMinutes * 60f;
        }

        private void Start()
        {
            ApplyTimeOfDay(_timeOfDay);
        }

        // ─── Update ───────────────────────────────────────────────────────────
        private void Update()
        {
            if (_paused) return;

            float prevTime = _timeOfDay;
            _timeOfDay += Time.deltaTime / _dayLengthSeconds;

            if (_timeOfDay >= 1f)
            {
                _timeOfDay -= 1f;
                _dayNumber++;
                OnNewDay();
            }

            // Day/Night transition events
            if (prevTime < DAWN && _timeOfDay >= DAWN)
                OnDawnStart();
            else if (prevTime < DUSK && _timeOfDay >= DUSK)
                OnDuskStart();

            ApplyTimeOfDay(_timeOfDay);
        }

        // ─── Apply ────────────────────────────────────────────────────────────
        private void ApplyTimeOfDay(float t)
        {
            // Sun rotation: 0=midnight (below horizon), 0.5=noon (overhead)
            float sunAngle = (t - 0.25f) * 360f;
            if (_sunLight != null)
            {
                _sunLight.transform.rotation = Quaternion.Euler(sunAngle, -30f, 0f);
                _sunLight.color     = _sunColor.Evaluate(t);
                _sunLight.intensity = _sunIntensity.Evaluate(t);
            }

            // Moon is opposite the sun
            if (_moonLight != null)
            {
                _moonLight.transform.rotation = Quaternion.Euler(sunAngle + 180f, -30f, 0f);
                _moonLight.intensity = IsNight ? 0.15f : 0f;
            }

            // Ambient
            RenderSettings.ambientLight = _ambientColor.Evaluate(t);

            // Fog
            RenderSettings.fogColor   = _fogColor.Evaluate(t);
            RenderSettings.fogDensity = _fogDensity.Evaluate(t);

            // Skybox material properties
            if (RenderSettings.skybox != null)
            {
                RenderSettings.skybox.SetColor("_SkyColor",     _skyColor.Evaluate(t));
                RenderSettings.skybox.SetColor("_HorizonColor", _horizonColor.Evaluate(t));
                RenderSettings.skybox.SetFloat("_TimeOfDay",    t);
            }
        }

        // ─── Events ───────────────────────────────────────────────────────────
        private void OnNewDay()
        {
            _isDaytime = true;
            GameEvents.Publish(new DayStartedEvent { DayNumber = _dayNumber });
            Debug.Log($"[DayNightCycle] Day {_dayNumber} started.");
        }

        private void OnDawnStart()
        {
            GameEvents.Publish(new DayStartedEvent { DayNumber = _dayNumber });
        }

        private void OnDuskStart()
        {
            _isDaytime = false;
            GameEvents.Publish(new NightStartedEvent { DayNumber = _dayNumber });
        }

        // ─── Public API ───────────────────────────────────────────────────────
        public void SetTime(float t)
        {
            _timeOfDay = Mathf.Clamp01(t);
            ApplyTimeOfDay(_timeOfDay);
        }

        public void SetTimeHour(float hour)
            => SetTime(hour / 24f);

        public void Pause()  => _paused = true;
        public void Resume() => _paused = false;

        public void SetDayLength(float minutes)
        {
            _dayLengthMinutes = minutes;
            _dayLengthSeconds = minutes * 60f;
        }

        /// <summary>
        /// Returns a string like "06:30" for the current in-game time.
        /// </summary>
        public string GetTimeString()
        {
            float totalMinutes = _timeOfDay * 24f * 60f;
            int hours   = Mathf.FloorToInt(totalMinutes / 60f) % 24;
            int minutes = Mathf.FloorToInt(totalMinutes % 60f);
            return $"{hours:D2}:{minutes:D2}";
        }
    }
}
