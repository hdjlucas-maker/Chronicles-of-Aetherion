using UnityEngine;
using Aetherion.Core;

namespace Aetherion.World
{
    /// <summary>
    /// Manages the four seasons. Each season lasts a configurable number of in-game days.
    /// Affects weather probabilities, creature spawns, crop growth, and world appearance.
    /// </summary>
    public class SeasonManager : AetherionSystem<SeasonManager>
    {
        [Header("Season Settings")]
        [SerializeField] private int _daysPerSeason = 7;
        [SerializeField] private Season _currentSeason = Season.Spring;

        private DayNightCycle _dayNight;
        private int _lastDay = 0;

        public Season CurrentSeason => _currentSeason;
        public int    DaysPerSeason => _daysPerSeason;
        public int    DayInSeason   => (_dayNight != null)
            ? ((_dayNight.DayNumber - 1) % (_daysPerSeason * 4)) % _daysPerSeason + 1
            : 1;

        protected override void Awake()
        {
            base.Awake();
        }

        private void Start()
        {
            _dayNight = ServiceLocator.Get<DayNightCycle>();
            GameEvents.Subscribe<DayStartedEvent>(OnDayStarted);
            ApplySeason(_currentSeason);
        }

        private void OnDestroy()
        {
            GameEvents.Unsubscribe<DayStartedEvent>(OnDayStarted);
        }

        private void OnDayStarted(DayStartedEvent evt)
        {
            int totalDays = evt.DayNumber - 1;
            int seasonIndex = (totalDays / _daysPerSeason) % 4;
            var newSeason = (Season)seasonIndex;

            if (newSeason != _currentSeason)
            {
                _currentSeason = newSeason;
                ApplySeason(_currentSeason);
                GameEvents.Publish(new SeasonChangedEvent { NewSeason = _currentSeason });
                Debug.Log($"[SeasonManager] Season changed to {_currentSeason}");
            }
        }

        private void ApplySeason(Season season)
        {
            // Adjust rendering settings per season
            switch (season)
            {
                case Season.Spring:
                    RenderSettings.ambientLight = new Color(0.6f, 0.7f, 0.6f);
                    break;
                case Season.Summer:
                    RenderSettings.ambientLight = new Color(0.8f, 0.75f, 0.5f);
                    break;
                case Season.Autumn:
                    RenderSettings.ambientLight = new Color(0.7f, 0.55f, 0.3f);
                    break;
                case Season.Winter:
                    RenderSettings.ambientLight = new Color(0.5f, 0.55f, 0.7f);
                    break;
            }
        }

        public string GetSeasonName() => _currentSeason.ToString();

        public float GetTemperatureModifier() => _currentSeason switch
        {
            Season.Spring => 0.5f,
            Season.Summer => 1.0f,
            Season.Autumn => 0.3f,
            Season.Winter => -0.5f,
            _ => 0f
        };

        public float GetCropGrowthModifier() => _currentSeason switch
        {
            Season.Spring => 1.5f,
            Season.Summer => 1.0f,
            Season.Autumn => 0.5f,
            Season.Winter => 0f,
            _ => 1f
        };
    }
}
