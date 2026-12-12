using System;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

namespace _Project.Develop.Sound.Handles
{
    public class AnomalyHandle : IDisposable
    {
        // ===== FIELDS =====
        
        private bool _playerOnStreet;

        // Reusable loop instances.
        private EventInstance _mumbling;
        private EventInstance _footsteps;
        private EventInstance _gravestone;

        // Лупы, которые приглушаются, когда игрок не на улице
        private readonly List<EventInstance> _streetMuffledLoops = new();

        
        // ===== INIT / DISPOSE =====
        
        public void Init()
        {
            _mumbling = RuntimeManager.CreateInstance("event:/Anomaly/Mumbling");
            _footsteps = RuntimeManager.CreateInstance("event:/Anomaly/Footsteps");
            _gravestone = RuntimeManager.CreateInstance("event:/Anomaly/Gravestone");
            
            _streetMuffledLoops.Add(_gravestone);
        }

        // Обязательный метод для очистки памяти FMOD (вызывается один раз при закрытии приложения)
        public void Dispose()
        {
            StopAll();
            if (_mumbling.isValid())
            {
                _mumbling.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
                _mumbling.release();
            }

            if (_footsteps.isValid())
            {
                _footsteps.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
                _footsteps.release();
            }

            if (_gravestone.isValid())
            {
                _gravestone.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
                _gravestone.release();
            }
        }
        
        public void ResetPlayerOnStreet()
        {
            SetPlayerOnStreet(false);
        }

        
        // ===== UNIVERSAL ENTRY POINTS =====
        // Используются из AnomalyObject через enum AnomalySound — единая точка входа,
        // чтобы вызывающий код не знал, какой конкретно метод дёргать
        
        private const float GapSeconds = 1f;
        private readonly List<AnomalySound> _pending = new();
        private EventInstance _current;
        private AnomalySound _playing;
        private float _nextStart;

        public void Play(AnomalySound sound)
        {
            if (sound == AnomalySound.None || sound == _playing || _pending.Contains(sound)) return;
            _pending.Add(sound);
            Tick();
        }

        public void Tick()
        {
            if (_playing != AnomalySound.None)
            {
                if (_current.isValid() && _current.getPlaybackState(out var state) == FMOD.RESULT.OK &&
                    state != PLAYBACK_STATE.STOPPED) return;

                _playing = AnomalySound.None;
                _nextStart = Time.unscaledTime + GapSeconds;
            }

            if (_pending.Count == 0 || Time.unscaledTime < _nextStart) return;

            var sound = _pending[0];
            _pending.RemoveAt(0);
            bool oneShot = false;
            switch (sound)
            {
                case AnomalySound.Mumbling:
                    _current = _mumbling;
                    break;
                case AnomalySound.Footsteps:
                    _current = _footsteps;
                    break;
                case AnomalySound.Gravestone:
                    ApplyStreetMuffle();
                    _current = _gravestone;
                    break;
                default:
                    var name = sound == AnomalySound.Laugh ? "Sinister" : sound.ToString();
                    _current = RuntimeManager.CreateInstance($"event:/Anomaly/OneShot/{name}");
                    oneShot = true;
                    break;
            }

            if (!_current.isValid()) return;
            if (_current.start() == FMOD.RESULT.OK) _playing = sound;
            if (oneShot) _current.release();
        }
        public void Stop(AnomalySound sound)
        {
            _pending.Remove(sound);
            if (_playing != sound || !_current.isValid()) return;

            if (sound == AnomalySound.Mumbling || sound == AnomalySound.Footsteps ||
                sound == AnomalySound.Gravestone)
                _current.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        }

        public void StopAll()
        {
            _pending.Clear();
            if (_playing != AnomalySound.None && _current.isValid())
                _current.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            _playing = AnomalySound.None;
            _nextStart = 0f;
        }

        public void DerBote1() => Play(AnomalySound.DerBote1);
        public void Clear() => Play(AnomalySound.Clear);
        // ===== STREET MUFFLE =====
        // Приглушение уличных лупов, когда игрок физически не на улице
        
        public void SetPlayerOnStreet(bool onStreet)
        {
            _playerOnStreet = onStreet;
            ApplyStreetMuffle();
        }

        public void ApplyStreetMuffle()
        {
            var muffled = !_playerOnStreet;

            foreach (var streetMuffledLoop in _streetMuffledLoops)
            {
                if (!streetMuffledLoop.isValid()) continue;
                streetMuffledLoop.setParameterByName("Window", muffled ? 0.8f : 0f);
                //streetMuffledLoop.setParameterByName("Volume", muffled ? 0.3f : 1f);
            }
        }

        
        // ===== PARAMETERS =====
        
        public void SetWindow(float value)
        {
            if (_footsteps.isValid())
            {
                _footsteps.setParameterByName("Window", value, false);
            }
        }
    }

    public enum AnomalySound
    {
        None = 0,
        Mumbling = 1,
        Footsteps = 2,
        DerBote1 = 3,
        Nerve = 4,
        Clear = 5,
        Door = 6,
        Laugh = 7,
        Flowers = 8,
        Gravestone = 9,
        BadToy = 10,
        Toy = 11
    }
}