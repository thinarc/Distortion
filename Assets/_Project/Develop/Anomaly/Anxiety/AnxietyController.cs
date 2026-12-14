using System;
using System.Collections.Generic;
using System.Linq;
using _Project.Develop.UI;
using _Project.Develop.UI.HUD;
using PrimeTween;
using UnityEngine;

namespace _Project.Develop.Anomaly.Anxiety
{
    public class AnxietyController : IService, IDisposable
    {
        private readonly List<AnxietyModifier> _anxietyModifiers = new();
        private readonly List<AnxietySource> _anxietySources = new();

        private readonly UIStats _stats;
        private UIBar _bar;

        public AnxietyController(UIStats stats) => _stats = stats;

        private bool _barWarned;
        private bool _resetting;
        private float _tutorialReturnRate;
        
        private int _currentLevel = 1;

        public void Init()
        {
            G.Get<EventBus>().SceneReset += OnSceneReset;
            G.Get<EventBus>().PreSceneReset += Stop;
            G.Get<EventBus>().SceneReady += Resume;
        }
        
        public void BeginTutorialReturn(float rate)
        {
            if (_resetting) return;
            _tutorialReturnRate = rate;
            _bar ??= G.Get<UIBar>();
            _bar.SetValue(0.19f);
            UpdateLevel();
        }

        public void EndTutorialReturn() => _tutorialReturnRate = 0f;

        public void Tick()
        {
            if (_resetting) return;
            if (_tutorialReturnRate == 0f && (_anxietySources.Count == 0 || DialogueController.TutorialInProgress)) return;
            
            // Scale pressure before adding relief from rest, pills and the window.
            var value = _tutorialReturnRate * _stats.AnxietyMultiplier;
            foreach (var source in _anxietySources)
            {
                var rate = source.EvaluateAnxiety;
                value += rate > 0f ? rate * _stats.AnxietyMultiplier : rate;
            }
            value = _anxietyModifiers.Aggregate(value, (current, modifier) => modifier.Modify(current));

            _bar ??= G.Get<UIBar>();
            _bar.AddValue(value * Time.deltaTime);
            UpdateLevel();
        }

        private void UpdateLevel()
        {
            var newLevel = ResolveLevel(_bar.Value);
            
            if (newLevel == _currentLevel)
                return;
            
            G.Get<EventBus>().AnxietyLevelChanged?.Invoke(_currentLevel, newLevel);
            _currentLevel = newLevel;
            
            var warn = _bar.Value > 0.75f;

            if (warn && !_barWarned && !_bar.Showing)
                _bar.Show(time: 0.45f, ease: Ease.InOutQuad, showPill: true);

            _barWarned = warn;
        }
        
        private void Stop() => _resetting = true;
        private void Resume() => _resetting = false;

        private void OnSceneReset()
        {
            EndTutorialReturn();
            _bar ??= G.Get<UIBar>();
            _bar.AddValue(-1000f);
            _currentLevel = 1;
            _barWarned = false;
        }

        public void Apply(AnxietyModifier anxietyModifier)
        {
            _anxietyModifiers.Add(anxietyModifier);
        }

        public void Apply(AnxietySource anxietySource)
        {
            _anxietySources.Add(anxietySource);
        }

        public void Remove(AnxietyModifier anxietyModifier)
        {
            _anxietyModifiers.Remove(anxietyModifier);
        }

        public void Remove(AnxietySource anxietySource)
        {
            _anxietySources.Remove(anxietySource);
        }
        
        private static int ResolveLevel(float anxiety)
        {
            return anxiety switch
            {
                < 0.15f => 1,
                < 0.25f => 2,
                < 0.5f => 3,
                < 0.75f => 4,
                < 0.95f => 5,
                < 1f => 6,
                _ => 7
            };
        }
        
        public void Dispose()
        {
            G.Get<EventBus>().SceneReset -= OnSceneReset;
            G.Get<EventBus>().PreSceneReset -= Stop;
            G.Get<EventBus>().SceneReady -= Resume;
        }
    }
}
