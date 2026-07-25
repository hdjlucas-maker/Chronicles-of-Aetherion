using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Aetherion.NPC
{
    public enum ScheduleActivity { Sleeping, Eating, Working, Wandering, Shopping, Socializing, Guarding, Praying, Training }

    [Serializable]
    public class ScheduleEntry
    {
        public int startHour;
        public int endHour;
        public ScheduleActivity activity;
        public string locationName;
        public Transform locationTransform;
        public string dialogueOverride;
    }

    public class NPCSchedule : MonoBehaviour
    {
        [SerializeField] private List<ScheduleEntry> _schedule = new();
        [SerializeField] private ScheduleEntry _currentEntry;
        [SerializeField] private NavMeshAgent _agent;
        [SerializeField] private float _arrivalThreshold = 1.5f;
        [SerializeField] private List<string> _locationNames = new();
        [SerializeField] private List<Transform> _locationTransforms = new();

        private int _lastHour = -1;

        public ScheduleActivity CurrentActivity => _currentEntry?.activity ?? ScheduleActivity.Wandering;
        public string CurrentLocationName => _currentEntry?.locationName ?? "unknown";

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            BuildDefaultSchedule();
        }

        private void Update()
        {
            int currentHour = GetCurrentHour();
            if (currentHour != _lastHour)
            {
                _lastHour = currentHour;
                UpdateSchedule(currentHour);
            }
        }

        private void UpdateSchedule(int hour)
        {
            var entry = GetEntryForHour(hour);
            if (entry == _currentEntry) return;
            _currentEntry = entry;
            if (entry == null) return;
            var dest = GetLocationTransform(entry.locationName);
            if (dest != null && _agent != null && _agent.isOnNavMesh)
                _agent.SetDestination(dest.position);
        }

        private ScheduleEntry GetEntryForHour(int hour)
        {
            foreach (var entry in _schedule)
            {
                if (entry.startHour <= entry.endHour)
                { if (hour >= entry.startHour && hour < entry.endHour) return entry; }
                else
                { if (hour >= entry.startHour || hour < entry.endHour) return entry; }
            }
            return null;
        }

        private int GetCurrentHour()
        {
            var dnc = FindObjectOfType<Aetherion.World.DayNightCycle>();
            return dnc != null ? (int)dnc.CurrentHour : DateTime.Now.Hour;
        }

        private Transform GetLocationTransform(string name)
        {
            int idx = _locationNames.IndexOf(name);
            if (idx >= 0 && idx < _locationTransforms.Count) return _locationTransforms[idx];
            return GameObject.Find(name)?.transform;
        }

        public void RegisterLocation(string name, Transform t)
        {
            if (!_locationNames.Contains(name)) { _locationNames.Add(name); _locationTransforms.Add(t); }
        }

        private void BuildDefaultSchedule()
        {
            if (_schedule.Count > 0) return;
            _schedule = new List<ScheduleEntry>
            {
                new ScheduleEntry { startHour=0,  endHour=6,  activity=ScheduleActivity.Sleeping,    locationName="Home_Bed" },
                new ScheduleEntry { startHour=6,  endHour=7,  activity=ScheduleActivity.Eating,      locationName="Home_Table" },
                new ScheduleEntry { startHour=7,  endHour=12, activity=ScheduleActivity.Working,     locationName="Workplace" },
                new ScheduleEntry { startHour=12, endHour=13, activity=ScheduleActivity.Eating,      locationName="Tavern" },
                new ScheduleEntry { startHour=13, endHour=17, activity=ScheduleActivity.Working,     locationName="Workplace" },
                new ScheduleEntry { startHour=17, endHour=19, activity=ScheduleActivity.Shopping,    locationName="Market" },
                new ScheduleEntry { startHour=19, endHour=21, activity=ScheduleActivity.Socializing, locationName="Tavern" },
                new ScheduleEntry { startHour=21, endHour=24, activity=ScheduleActivity.Sleeping,    locationName="Home_Bed" },
            };
        }

        public void SetScheduleType(string type)
        {
            _schedule.Clear();
            switch (type)
            {
                case "guard":
                    _schedule.Add(new ScheduleEntry { startHour=0,  endHour=8,  activity=ScheduleActivity.Sleeping,    locationName="Barracks" });
                    _schedule.Add(new ScheduleEntry { startHour=8,  endHour=20, activity=ScheduleActivity.Guarding,    locationName="Guard_Post" });
                    _schedule.Add(new ScheduleEntry { startHour=20, endHour=24, activity=ScheduleActivity.Eating,      locationName="Barracks" });
                    break;
                case "merchant":
                    _schedule.Add(new ScheduleEntry { startHour=0,  endHour=7,  activity=ScheduleActivity.Sleeping,    locationName="Home_Bed" });
                    _schedule.Add(new ScheduleEntry { startHour=7,  endHour=18, activity=ScheduleActivity.Working,     locationName="Shop" });
                    _schedule.Add(new ScheduleEntry { startHour=18, endHour=21, activity=ScheduleActivity.Socializing, locationName="Tavern" });
                    _schedule.Add(new ScheduleEntry { startHour=21, endHour=24, activity=ScheduleActivity.Sleeping,    locationName="Home_Bed" });
                    break;
                default: BuildDefaultSchedule(); break;
            }
        }

        public bool IsAtLocation(string locationName)
        {
            var dest = GetLocationTransform(locationName);
            return dest != null && Vector3.Distance(transform.position, dest.position) <= _arrivalThreshold;
        }

        public string GetActivityDialogue() => CurrentActivity switch
        {
            ScheduleActivity.Sleeping    => "Zzz... não me acorde...",
            ScheduleActivity.Eating      => "Estou almoçando, volte depois.",
            ScheduleActivity.Working     => "Estou ocupado agora.",
            ScheduleActivity.Shopping    => "Só um momento, estou comprando.",
            ScheduleActivity.Socializing => "Que bom te ver! Posso ajudar?",
            ScheduleActivity.Guarding    => "Halt! Identifique-se.",
            ScheduleActivity.Praying     => "Silêncio, por favor. Estou em oração.",
            ScheduleActivity.Training    => "Não me distraia durante o treino.",
            _ => "Olá, aventureiro."
        };
    }
}
