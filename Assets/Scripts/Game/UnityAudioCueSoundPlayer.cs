using System;
using System.IO;
using Game.Theming;
using UI.Settings;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game
{
    public class UnityAudioCueSoundPlayer : CueSoundPlayerBase
    {
        private const int PoolSize = 24;

        private double _clipDuration;
        private AudioClip _cueClip;
        private bool _isPlaying;
        private int _nextPoolCursor;
        private double _pausedSongTimeSeconds;
        private PooledSource[] _pool = Array.Empty<PooledSource>();
        private CueSchedulerRunner _runner;
        private int _scheduleIndex;
        private double _songZeroDspTime;
        private int[] _timeTableMs = Array.Empty<int>();
        private float _volume;

        public override void Initialize(int[] timeTableInMilliSeconds, string soundKey = SkinKeys.SfxCue)
        {
            CheckDisposed();
            ReleaseResources();

            _pausedSongTimeSeconds = 0;
            _scheduleIndex = 0;
            _nextPoolCursor = 0;
            _isPlaying = false;

            if (timeTableInMilliSeconds == null || timeTableInMilliSeconds.Length == 0)
            {
                _timeTableMs = Array.Empty<int>();
                return;
            }

            _timeTableMs = new int[timeTableInMilliSeconds.Length];
            Array.Copy(timeTableInMilliSeconds, _timeTableMs, timeTableInMilliSeconds.Length);
            Array.Sort(_timeTableMs);

            _volume = Mathf.Clamp01(SettingsPool.GetValue("volume.cue_sound") / 10f);
            if (_volume <= 0f)
                return;

            _cueClip = LoadCueClip(soundKey);
            if (!_cueClip)
            {
                _timeTableMs = Array.Empty<int>();
                return;
            }

            _clipDuration = _cueClip.samples / (double)_cueClip.frequency;

            var hostObject = new GameObject("[UnityAudioCueSoundPlayer]");
            _runner = hostObject.AddComponent<CueSchedulerRunner>();
            _runner.Bind(this);

            _pool = new PooledSource[PoolSize];
            for (var i = 0; i < PoolSize; i++)
                _pool[i].Source = CreatePooledSource();
        }

        public override void Play(int delayInMilliSeconds)
        {
            CheckDisposed();

            if (!_cueClip || _timeTableMs.Length == 0 || _volume <= 0f)
                return;

            if (_isPlaying)
                Pause();

            var nowDsp = AudioSettings.dspTime;
            var delaySeconds = Math.Max(0, delayInMilliSeconds) / 1000.0;
            _songZeroDspTime = nowDsp + delaySeconds - _pausedSongTimeSeconds;
            _isPlaying = true;

            ScheduleUpcomingCues();
        }

        public override void Pause()
        {
            CheckDisposed();

            if (!_isPlaying)
                return;

            var pauseDsp = AudioSettings.dspTime;
            var currentSongTimeSeconds = pauseDsp - _songZeroDspTime;

            StopAllSources();

            while (_scheduleIndex > 0 && _timeTableMs[_scheduleIndex - 1] / 1000.0 > currentSongTimeSeconds)
                _scheduleIndex--;

            _pausedSongTimeSeconds = Math.Max(0.0, currentSongTimeSeconds);
            _isPlaying = false;
        }

        protected override void DisposeCore()
        {
            ReleaseResources();
        }

        private void Tick()
        {
            if (!_isPlaying || AudioListener.pause)
                return;

            ScheduleUpcomingCues();
        }

        private void ScheduleUpcomingCues()
        {
            var nowDsp = AudioSettings.dspTime;

            while (_scheduleIndex < _timeTableMs.Length)
            {
                var cueDspTime = _songZeroDspTime + _timeTableMs[_scheduleIndex] / 1000.0;
                if (cueDspTime < nowDsp)
                {
                    _scheduleIndex++;
                    continue;
                }

                if (TryScheduleSingleCue(cueDspTime, nowDsp))
                    _scheduleIndex++;
                else
                    break;
            }
        }

        private bool TryScheduleSingleCue(double cueDspTime, double nowDsp)
        {
            if (!TryAcquireSlotIndex(nowDsp, out var slotIndex))
                return false;

            ref var slot = ref _pool[slotIndex];

            slot.Source.volume = _volume;
            slot.Source.PlayScheduled(cueDspTime);
            slot.BusyUntilDspTime = cueDspTime + _clipDuration;
            slot.Active = true;
            return true;
        }

        private bool TryAcquireSlotIndex(double nowDsp, out int result)
        {
            var poolLength = _pool.Length;

            for (var i = 0; i < poolLength; i++)
            {
                var index = (_nextPoolCursor + i) % poolLength;
                ref var slot = ref _pool[index];

                if (!slot.Active || (nowDsp >= slot.BusyUntilDspTime && !slot.Source.isPlaying))
                {
                    _nextPoolCursor = (index + 1) % poolLength;
                    result = index;
                    return true;
                }
            }

            result = -1;
            return false;
        }

        private AudioSource CreatePooledSource()
        {
            var source = _runner.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.bypassEffects = true;
            source.bypassListenerEffects = true;
            source.bypassReverbZones = true;
            source.priority = 0;
            source.volume = _volume;
            source.clip = _cueClip;
            return source;
        }

        private void StopAllSources()
        {
            for (var i = 0; i < _pool.Length; i++)
            {
                ref var slot = ref _pool[i];
                if (!slot.Active) continue;

                if (slot.Source)
                    slot.Source.Stop();

                slot.Active = false;
                slot.BusyUntilDspTime = 0;
            }
        }

        private void ReleaseResources()
        {
            _isPlaying = false;
            StopAllSources();

            if (_runner)
            {
                Object.Destroy(_runner.gameObject);
                _runner = null;
            }

            if (_cueClip)
            {
                Object.Destroy(_cueClip);
                _cueClip = null;
            }

            _pool = Array.Empty<PooledSource>();
            _timeTableMs = Array.Empty<int>();
        }

        private static AudioClip LoadCueClip(string soundKey)
        {
            if (string.IsNullOrEmpty(soundKey) ||
                !SfxManager.Instance.GameSoundNameData.audioSoundNameDataDict.TryGetValue(soundKey, out var soundData))
                return null;

            if (soundData.inStreamingAssets)
            {
                var path = Path.Combine(soundData.directoryRelativeToStreamingAssets,
                    soundData.fileNameRelativeToDirectory);
                if (!BetterStreamingAssets.FileExists(path))
                    return null;

                return UnityAudioHandler.LoadClip(BetterStreamingAssets.ReadAllBytes(path));
            }

            if (!File.Exists(soundData.fileNameRelativeToDirectory))
                return null;

            return UnityAudioHandler.LoadClip(soundData.fileNameRelativeToDirectory);
        }

        private struct PooledSource
        {
            public AudioSource Source;
            public double BusyUntilDspTime;
            public bool Active;
        }

        private sealed class CueSchedulerRunner : MonoBehaviour
        {
            private UnityAudioCueSoundPlayer _owner;

            private void Update()
            {
                _owner?.Tick();
            }

            public void Bind(UnityAudioCueSoundPlayer owner)
            {
                _owner = owner;
            }
        }
    }
}