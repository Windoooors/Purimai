using System;
using System.IO;
using UI.Settings;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game
{
    public class UnityAudioCueSoundPlayer : CueSoundPlayerBase
    {
        private const double LookAheadSeconds = 0.8;
        private const int MinPoolSize = 16;
        private const int MaxPoolSize = 96;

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

        public override void Initialize(int[] timeTableInMilliSeconds)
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

            _cueClip = LoadCueClip();
            _clipDuration = _cueClip.samples / (double)_cueClip.frequency;

            var hostObject = new GameObject("[UnityAudioCueSoundPlayer]");
            _runner = hostObject.AddComponent<CueSchedulerRunner>();
            _runner.Bind(this);

            var poolSize = CalculateRequiredPoolSize(_timeTableMs, _clipDuration);
            _pool = new PooledSource[poolSize];
            for (var i = 0; i < poolSize; i++)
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
            var horizonDsp = nowDsp + LookAheadSeconds;

            while (_scheduleIndex < _timeTableMs.Length)
            {
                var cueDspTime = _songZeroDspTime + _timeTableMs[_scheduleIndex] / 1000.0;
                if (cueDspTime > horizonDsp)
                    break;

                if (cueDspTime >= nowDsp)
                    ScheduleSingleCue(cueDspTime, nowDsp);

                _scheduleIndex++;
            }
        }

        private void ScheduleSingleCue(double cueDspTime, double nowDsp)
        {
            var slotIndex = AcquireSlotIndex(nowDsp);
            ref var slot = ref _pool[slotIndex];

            slot.Source.Stop();
            slot.Source.timeSamples = 0;
            slot.Source.volume = _volume;
            slot.Source.PlayScheduled(cueDspTime);
            slot.BusyUntilDspTime = cueDspTime + _clipDuration;
            slot.Active = true;
        }

        private int AcquireSlotIndex(double nowDsp)
        {
            var poolLength = _pool.Length;

            for (var i = 0; i < poolLength; i++)
            {
                var index = (_nextPoolCursor + i) % poolLength;
                ref var slot = ref _pool[index];

                if (!slot.Active || (nowDsp >= slot.BusyUntilDspTime && !slot.Source.isPlaying))
                {
                    _nextPoolCursor = (index + 1) % poolLength;
                    return index;
                }
            }

            var oldestPlayingIndex = -1;
            var earliestBusyUntil = double.MaxValue;

            for (var i = 0; i < poolLength; i++)
            {
                ref var slot = ref _pool[i];
                var startDsp = slot.BusyUntilDspTime - _clipDuration;
                if (startDsp <= nowDsp && slot.BusyUntilDspTime < earliestBusyUntil)
                {
                    earliestBusyUntil = slot.BusyUntilDspTime;
                    oldestPlayingIndex = i;
                }
            }

            var fallbackIndex = oldestPlayingIndex >= 0 ? oldestPlayingIndex : _nextPoolCursor;
            _nextPoolCursor = (fallbackIndex + 1) % poolLength;
            return fallbackIndex;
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

        private static AudioClip LoadCueClip()
        {
            var soundData = SfxManager.Instance.GameSoundNameData.audioSoundNameDataDict["cue"];
            if (soundData.inStreamingAssets)
            {
                var path = Path.Combine(soundData.directoryRelativeToStreamingAssets,
                    soundData.fileNameRelativeToDirectory);
                return UnityAudioHandler.LoadClip(BetterStreamingAssets.ReadAllBytes(path));
            }

            return UnityAudioHandler.LoadClip(soundData.fileNameRelativeToDirectory);
        }

        private static int CalculateRequiredPoolSize(int[] sortedTimesMs, double clipDurationSeconds)
        {
            var windowMs = (int)Math.Ceiling((LookAheadSeconds + clipDurationSeconds + 0.1) * 1000.0);
            var maxConcurrent = 0;
            var left = 0;

            for (var right = 0; right < sortedTimesMs.Length; right++)
            {
                while (sortedTimesMs[right] - sortedTimesMs[left] > windowMs)
                    left++;

                var count = right - left + 1;
                if (count > maxConcurrent)
                    maxConcurrent = count;
            }

            return Math.Clamp(maxConcurrent + 4, MinPoolSize, MaxPoolSize);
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

            public void Bind(UnityAudioCueSoundPlayer owner)
            {
                _owner = owner;
            }

            private void Update()
            {
                _owner?.Tick();
            }
        }
    }
}
