using TMPro;
using UnityEngine;

namespace _Project.Develop.UI.HUD
{
    public class UIStats : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI counterText;
        [SerializeField] private TextMeshProUGUI timerText;
        
        private float _nextUpdateTime;
        private int _lastHour;

        private int _completedPhotos;
        private int _targetPhotos;

        private static readonly (int Photos, float Anxiety)[] Nights =
        {
            (3, 0.50f),
            (4, 0.56f),
            (5, 0.615f),
            (7, 0.68f)
        };

        private int _night;
        public float AnxietyMultiplier => Nights[_night].Anxiety;
        public int ArchivedPhotos { get; private set; }
        private bool FinalNight => _night == Nights.Length - 1;

        private bool _training;
        private bool _transitioning;

        public float Timer { get; set; }
        
        private void Start()
        {
            OnSceneReset();
            
            G.Get<EventBus>().PhotoProcessed += UpdateCounter;
            G.Get<EventBus>().SceneReset += OnSceneReset;
            G.Get<EventBus>().PreSceneReset += OnPreReset;
            G.Get<EventBus>().RunReset += OnRunReset;
            G.Get<EventBus>().SceneReady += OnReady;
        }

        private void OnSceneReset()
        {
            _completedPhotos = 0;
            _night = Mathf.Clamp(PlayerPrefs.GetInt("completed-nights", -1) + 1, 0, Nights.Length - 1);
            // Older saves recorded the night but not the individual checklist rows.
            var previousPhotos = 0;
            for (var i = 0; i < _night; i++) previousPhotos += Nights[i].Photos;
            ArchivedPhotos = PlayerPrefs.GetInt("archived-photos", (1 << previousPhotos) - 1);
            _targetPhotos = Nights[_night].Photos;
            // A previous build could already have archived 13 photos before the last night.
            if (FinalNight)
            {
                var archived = 0;
                for (var mask = ArchivedPhotos; mask != 0; mask &= mask - 1) archived++;
                _targetPhotos -= archived - previousPhotos;
            }

            Timer = 0f;
            _nextUpdateTime = 0f;
            _lastHour = -1;
            
            UpdateTimer(23, 0);
            counterText.text = $"{_completedPhotos}/{_targetPhotos}";
        }

        private void Update()
        {
            if (_transitioning || DialogueController.TutorialInProgress) return;
            Timer += Time.deltaTime;
            
            if (_training)
            {
                var progress = Mathf.Clamp01(Timer / 60f);
                var minutes = Mathf.FloorToInt(progress * 59f);
                
                UpdateTimer(23, minutes);
            }
            else
            {
                var progress = Mathf.Clamp01(Timer / 360f);
                var totalMinutes = progress * 360f;
                var hours = Mathf.FloorToInt(totalMinutes / 60f);
                var minutes = Mathf.FloorToInt(totalMinutes % 60f);
                
                UpdateTimer(hours, minutes);
                if (hours == 6)
                {
                    _transitioning = true;
                    G.Get<EventBus>().AverageEnd?.Invoke();
                }
            }
        }
        
        public void CompleteTraining()
        {
            _training = false;
            Timer = 0f;
            UpdateTimer(0, 0);
        }
        
        public void SkipUpdateDelay()
        {
            _nextUpdateTime = 0f;
        }
        
        private void UpdateTimer(int hours, int minutes)
        {
            if (hours == _lastHour && Time.time < _nextUpdateTime)
                return;

            _nextUpdateTime = Time.time + Random.Range(2f, 10f);
            _lastHour = hours;
            
            timerText.text = $"{hours}:{minutes:00}";
        }

        private void UpdateCounter(int number)
        {
            if (_transitioning || number < 1 || number > 19) return;
            var bit = 1 << (number - 1);
            if ((ArchivedPhotos & bit) != 0) return;
            ArchivedPhotos |= bit;
            counterText.text = ++_completedPhotos + $"/{_targetPhotos}";

            if (_completedPhotos >= _targetPhotos)
            {
                _transitioning = true;
                if (FinalNight)
                {
                    G.Get<EventBus>().GoodEnd?.Invoke();
                    return;
                }

                PlayerPrefs.SetInt("completed-nights", _night);
                PlayerPrefs.SetInt("archived-photos", ArchivedPhotos);
                PlayerPrefs.Save();
                G.Get<EventBus>().PassNight?.Invoke(_night);
            }
        }

        private void OnPreReset() => _transitioning = true;
        private void OnReady() => _transitioning = false;

        private void OnRunReset()
        {
            PlayerPrefs.DeleteKey("completed-nights");
            PlayerPrefs.DeleteKey("started-game");
            PlayerPrefs.DeleteKey("archived-photos");
            PlayerPrefs.DeleteKey(UIBar.PillsKey);
            PlayerPrefs.Save();
            OnSceneReset();
        }

        private void OnDestroy()
        {
            G.Get<EventBus>().PhotoProcessed -= UpdateCounter;
            G.Get<EventBus>().SceneReset -= OnSceneReset;
            G.Get<EventBus>().PreSceneReset -= OnPreReset;
            G.Get<EventBus>().RunReset -= OnRunReset;
            G.Get<EventBus>().SceneReady -= OnReady;
        }
    }
}
