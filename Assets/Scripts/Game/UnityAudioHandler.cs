using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using UI;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace Game
{
    public class UnityAudioHandler : AudioHandlerBase
    {
        private AudioClip _audioClip;
        private AudioSource _audioSource;
        private bool _hasStarted;
        private bool _isPaused;
        private bool _isScheduled;
        private double _scheduledStartDspTime;

        public UnityAudioHandler(string filePath, float speed = 1) : base(speed)
        {
            InitSource(LoadClip(filePath));
        }

        public UnityAudioHandler(byte[] data, float speed = 1) : base(speed)
        {
            InitSource(LoadClip(data));
        }

        public override bool IsPlaying
        {
            get
            {
                if (IsDisposed || !_audioSource) return false;
                UpdateScheduleState();
                if (_isPaused || _isScheduled) return false;
                if (_audioSource.isPlaying) return true;
                if (AudioListener.pause && _hasStarted) return true;

                _hasStarted = false;
                return false;
            }
        }

        public override float Volume
        {
            get
            {
                CheckDisposed();
                return _audioSource.volume;
            }
            set
            {
                CheckDisposed();
                _audioSource.volume = Mathf.Clamp01(value);
            }
        }

        public override double Duration
        {
            get
            {
                CheckDisposed();
                return SourceToScaled(_audioClip.samples / (double)_audioClip.frequency);
            }
        }

        internal static AudioClip LoadClip(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                throw new FileNotFoundException("Audio file not found.", filePath);

            return LoadClipWithWebRequest(filePath, DetectAudioTypeFromFile(filePath));
        }

        internal static AudioClip LoadClip(byte[] data)
        {
            if (data == null || data.Length == 0)
                throw new ArgumentException("Audio data is empty.", nameof(data));

            var (audioType, extension) = DetectAudioTypeFromHeader(data, data.Length);
            var tempPath = WriteTempAudioFile(data, extension);
            return LoadClipWithWebRequest(tempPath, audioType);
        }

        public new static void FreeGlobal()
        {
            UnityAudioHost.Free();
        }

        public override void Play()
        {
            CheckDisposed();
            UpdateScheduleState();

            if (_isScheduled)
                CancelScheduledPlayback();
            else if (_audioSource.isPlaying)
                return;

            if (_isPaused)
            {
                _isPaused = false;
                _audioSource.UnPause();
                if (!_audioSource.isPlaying && !AudioListener.pause && _audioSource.timeSamples < _audioClip.samples)
                    _audioSource.Play();
                return;
            }

            if (_audioSource.timeSamples >= _audioClip.samples)
                _audioSource.timeSamples = 0;

            _hasStarted = true;
            _audioSource.Play();
        }

        public override void PlayDelayed(double delaySeconds)
        {
            CheckDisposed();

            if (delaySeconds <= 0)
            {
                Play();
                return;
            }

            var savedSample = _audioSource.timeSamples;
            _audioSource.Stop();
            _audioSource.timeSamples = savedSample >= _audioClip.samples ? 0 : savedSample;

            _isPaused = false;
            _hasStarted = true;
            _isScheduled = true;
            _scheduledStartDspTime = AudioSettings.dspTime + delaySeconds;
            _audioSource.PlayScheduled(_scheduledStartDspTime);
        }

        public override void PlayOneShot()
        {
            CheckDisposed();

            _isScheduled = false;
            _isPaused = false;
            _hasStarted = true;
            _audioSource.Stop();
            _audioSource.timeSamples = 0;
            _audioSource.Play();
        }

        public override void Pause()
        {
            CheckDisposed();
            UpdateScheduleState();

            if (_isScheduled)
            {
                CancelScheduledPlayback();
                return;
            }

            if (!_audioSource.isPlaying && !(AudioListener.pause && _hasStarted)) return;

            _audioSource.Pause();
            _isPaused = true;
        }

        public override void Stop()
        {
            CheckDisposed();

            _isScheduled = false;
            _hasStarted = false;
            _isPaused = false;
            _audioSource.Stop();
            _audioSource.timeSamples = 0;
        }

        public override double GetPosition()
        {
            CheckDisposed();
            return SourceToScaled(_audioSource.timeSamples / (double)_audioClip.frequency);
        }

        public override void SetPosition(double seconds)
        {
            CheckDisposed();
            var maxSample = Math.Max(0, _audioClip.samples - 1);
            var targetSample = (int)Math.Clamp(ScaledToSource(seconds) * _audioClip.frequency, 0, maxSample);
            _audioSource.timeSamples = targetSample;
        }

        protected override void DisposeCore(bool disposing)
        {
            if (disposing)
            {
                if (_audioSource)
                {
                    _audioSource.Stop();
                    _audioSource.clip = null;
                    Object.Destroy(_audioSource);
                }

                if (_audioClip)
                    Object.Destroy(_audioClip);
            }
            else
            {
                UnityAudioHost.EnqueueDestroy(_audioSource);
                UnityAudioHost.EnqueueDestroy(_audioClip);
            }

            _audioSource = null;
            _audioClip = null;
        }

        private void InitSource(AudioClip clip)
        {
            _audioClip = clip;
            _audioSource = UnityAudioHost.CreateAudioSource(clip);
            // AudioSource.pitch resamples playback, changing speed (and pitch) by the given factor.
            // Unity clamps pitch to [-3, 3], so speeds above 3x are not supported on this backend.
            if (Speed > 3f)
                Debug.LogWarning(
                    $"UnityAudioHandler: speed {Speed} exceeds the supported maximum of 3x and will be clamped.");
            _audioSource.pitch = Speed;
        }

        private void UpdateScheduleState()
        {
            if (_isScheduled && !AudioListener.pause && AudioSettings.dspTime >= _scheduledStartDspTime)
                _isScheduled = false;
        }

        private void CancelScheduledPlayback()
        {
            var savedSample = _audioSource.timeSamples;
            _audioSource.Stop();
            _audioSource.timeSamples = savedSample >= _audioClip.samples ? 0 : savedSample;
            _isScheduled = false;
            _hasStarted = false;
            _isPaused = false;
        }

        private static AudioClip LoadClipWithWebRequest(string filePath, AudioType audioType)
        {
            var uri = new Uri(Path.GetFullPath(filePath)).AbsoluteUri;
            using var request = UnityWebRequestMultimedia.GetAudioClip(uri, audioType);
            var downloadHandler = (DownloadHandlerAudioClip)request.downloadHandler;
            downloadHandler.streamAudio = false;

            var operation = request.SendWebRequest();
            while (!operation.isDone)
                Thread.Sleep(1);

            if (request.result != UnityWebRequest.Result.Success)
                throw new Exception($"Audio loading failed ({filePath}): {request.error}");

            var clip = DownloadHandlerAudioClip.GetContent(request);
            if (!clip)
                throw new Exception($"Audio decoding failed ({filePath}).");

            if (clip.loadState == AudioDataLoadState.Unloaded)
                clip.LoadAudioData();

            while (clip.loadState == AudioDataLoadState.Loading)
                Thread.Sleep(1);

            if (clip.loadState == AudioDataLoadState.Failed)
            {
                Object.Destroy(clip);
                throw new Exception($"Audio data loading failed ({filePath}).");
            }

            return clip;
        }

        private static AudioType DetectAudioTypeFromFile(string filePath)
        {
            var header = new byte[12];
            int bytesRead;
            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                bytesRead = stream.Read(header, 0, header.Length);
            }

            var (detectedType, _) = DetectAudioTypeFromHeader(header, bytesRead);
            if (detectedType != AudioType.UNKNOWN)
                return detectedType;

            return Path.GetExtension(filePath).ToLowerInvariant() switch
            {
                ".mp3" => AudioType.MPEG,
                ".ogg" => AudioType.OGGVORBIS,
                ".wav" => AudioType.WAV,
                _ => AudioType.UNKNOWN
            };
        }

        private static (AudioType audioType, string extension) DetectAudioTypeFromHeader(byte[] header, int length)
        {
            if (length >= 12 &&
                header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F' &&
                header[8] == 'W' && header[9] == 'A' && header[10] == 'V' && header[11] == 'E')
                return (AudioType.WAV, ".wav");

            if (length >= 4 &&
                header[0] == 'O' && header[1] == 'g' && header[2] == 'g' && header[3] == 'S')
                return (AudioType.OGGVORBIS, ".ogg");

            if ((length >= 3 && header[0] == 'I' && header[1] == 'D' && header[2] == '3') ||
                (length >= 2 && header[0] == 0xFF && (header[1] & 0xE0) == 0xE0))
                return (AudioType.MPEG, ".mp3");

            return (AudioType.UNKNOWN, "");
        }

        private sealed class UnityAudioHost : MonoBehaviour
        {
            private static readonly ConcurrentQueue<Object> PendingDestroyQueue = new();
            private static UnityAudioHost _instance;
            private static bool _focusSubscribed;

            private void Update()
            {
                if (!PendingDestroyQueue.IsEmpty)
                    DrainDestroyQueue();
            }

            public static AudioSource CreateAudioSource(AudioClip clip)
            {
                EnsureInitialized();

                var source = _instance.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                source.dopplerLevel = 0f;
                source.bypassEffects = true;
                source.bypassListenerEffects = true;
                source.bypassReverbZones = true;
                source.priority = 0;
                source.volume = 1f;
                source.clip = clip;
                return source;
            }

            public static void EnqueueDestroy(Object obj)
            {
                if (!ReferenceEquals(obj, null))
                    PendingDestroyQueue.Enqueue(obj);
            }

            public static void Free()
            {
                if (_focusSubscribed)
                {
                    UIManager.OnApplicationLoseFocus -= OnApplicationLoseFocus;
                    UIManager.OnApplicationHasFocus -= OnApplicationHasFocus;
                    _focusSubscribed = false;
                }

                AudioListener.pause = false;
                DrainDestroyQueue();

                if (_instance)
                {
                    Destroy(_instance.gameObject);
                    _instance = null;
                }
            }

            private static void EnsureInitialized()
            {
                if (!_focusSubscribed)
                {
                    UIManager.OnApplicationLoseFocus += OnApplicationLoseFocus;
                    UIManager.OnApplicationHasFocus += OnApplicationHasFocus;
                    _focusSubscribed = true;
                }

                if (_instance) return;

                var hostObject = new GameObject("[UnityAudioHost]");
                DontDestroyOnLoad(hostObject);
                _instance = hostObject.AddComponent<UnityAudioHost>();
            }

            private static void DrainDestroyQueue()
            {
                while (PendingDestroyQueue.TryDequeue(out var obj))
                    if (obj)
                        Destroy(obj);
            }

            private static void OnApplicationLoseFocus()
            {
                AudioListener.pause = true;
            }

            private static void OnApplicationHasFocus()
            {
                AudioListener.pause = false;
            }
        }
    }
}