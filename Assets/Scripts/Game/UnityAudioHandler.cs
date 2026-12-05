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

        public UnityAudioHandler(string filePath)
        {
            InitSource(LoadClip(filePath));
        }

        public UnityAudioHandler(byte[] data)
        {
            InitSource(LoadClip(data));
        }

        internal static AudioClip LoadClip(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                throw new FileNotFoundException("Audio file not found.", filePath);

            var audioType = DetectAudioTypeFromFile(filePath);
            return audioType == AudioType.WAV && TryDecodeWav(File.ReadAllBytes(filePath), out var wavClip)
                ? wavClip
                : LoadClipWithWebRequest(filePath, audioType);
        }

        internal static AudioClip LoadClip(byte[] data)
        {
            if (data == null || data.Length == 0)
                throw new ArgumentException("Audio data is empty.", nameof(data));

            if (TryDecodeWav(data, out var wavClip))
                return wavClip;

            var (audioType, extension) = DetectAudioTypeFromHeader(data, data.Length);
            var tempPath = WriteTempAudioFile(data, extension);
            return LoadClipWithWebRequest(tempPath, audioType);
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
                return _audioClip.samples / (double)_audioClip.frequency;
            }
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
            return _audioSource.timeSamples / (double)_audioClip.frequency;
        }

        public override void SetPosition(double seconds)
        {
            CheckDisposed();
            var maxSample = Math.Max(0, _audioClip.samples - 1);
            var targetSample = (int)Math.Clamp(seconds * _audioClip.frequency, 0, maxSample);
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

        private static bool TryDecodeWav(byte[] data, out AudioClip clip)
        {
            clip = null;
            if (data == null || data.Length < 44) return false;

            if (data[0] != 'R' || data[1] != 'I' || data[2] != 'F' || data[3] != 'F' ||
                data[8] != 'W' || data[9] != 'A' || data[10] != 'V' || data[11] != 'E')
                return false;

            ushort formatTag = 0;
            var channels = 0;
            var sampleRate = 0;
            var bitsPerSample = 0;
            var dataOffset = -1;
            var dataSize = 0;

            var offset = 12;
            while (offset + 8 <= data.Length)
            {
                var c0 = data[offset];
                var c1 = data[offset + 1];
                var c2 = data[offset + 2];
                var c3 = data[offset + 3];
                var chunkSize = BitConverter.ToInt32(data, offset + 4);
                if (chunkSize < 0) return false;

                var chunkDataOffset = offset + 8;

                if (c0 == 'f' && c1 == 'm' && c2 == 't' && c3 == ' ')
                {
                    if (chunkSize < 16 || chunkDataOffset + chunkSize > data.Length)
                        return false;

                    formatTag = BitConverter.ToUInt16(data, chunkDataOffset);
                    channels = BitConverter.ToUInt16(data, chunkDataOffset + 2);
                    sampleRate = BitConverter.ToInt32(data, chunkDataOffset + 4);
                    bitsPerSample = BitConverter.ToUInt16(data, chunkDataOffset + 14);

                    if (formatTag == 0xFFFE)
                    {
                        if (chunkSize < 40) return false;
                        formatTag = BitConverter.ToUInt16(data, chunkDataOffset + 24);
                    }
                }
                else if (c0 == 'd' && c1 == 'a' && c2 == 't' && c3 == 'a')
                {
                    if (chunkDataOffset > data.Length) return false;
                    dataOffset = chunkDataOffset;
                    dataSize = Math.Min(chunkSize, data.Length - chunkDataOffset);
                }

                var nextOffset = (long)chunkDataOffset + chunkSize + (chunkSize & 1);
                if (nextOffset > data.Length) break;
                offset = (int)nextOffset;
            }

            if (dataOffset < 0 || dataSize <= 0 || channels <= 0 || sampleRate <= 0)
                return false;

            var isPcm = formatTag == 1 &&
                        (bitsPerSample == 8 || bitsPerSample == 16 || bitsPerSample == 24 || bitsPerSample == 32);
            var isFloat = formatTag == 3 && (bitsPerSample == 32 || bitsPerSample == 64);
            if (!isPcm && !isFloat)
                return false;

            var bytesPerSample = bitsPerSample / 8;
            var frameSize = bytesPerSample * channels;
            var sampleFrames = dataSize / frameSize;
            if (sampleFrames <= 0) return false;

            var totalSamples = sampleFrames * channels;
            var samples = new float[totalSamples];
            var pos = dataOffset;

            if (formatTag == 1)
            {
                switch (bitsPerSample)
                {
                    case 8:
                        for (var i = 0; i < totalSamples; i++, pos++)
                            samples[i] = (data[pos] - 128) / 128f;
                        break;
                    case 16:
                        for (var i = 0; i < totalSamples; i++, pos += 2)
                            samples[i] = (short)(data[pos] | (data[pos + 1] << 8)) / 32768f;
                        break;
                    case 24:
                        for (var i = 0; i < totalSamples; i++, pos += 3)
                        {
                            var sample24 = data[pos] | (data[pos + 1] << 8) | ((sbyte)data[pos + 2] << 16);
                            samples[i] = sample24 / 8388608f;
                        }

                        break;
                    case 32:
                        for (var i = 0; i < totalSamples; i++, pos += 4)
                            samples[i] = BitConverter.ToInt32(data, pos) / 2147483648f;
                        break;
                }
            }
            else
            {
                if (bitsPerSample == 32)
                    for (var i = 0; i < totalSamples; i++, pos += 4)
                    {
                        var val = BitConverter.ToSingle(data, pos);
                        samples[i] = float.IsNaN(val) ? 0f : Mathf.Clamp(val, -1f, 1f);
                    }
                else
                    for (var i = 0; i < totalSamples; i++, pos += 8)
                    {
                        var val = (float)BitConverter.ToDouble(data, pos);
                        samples[i] = float.IsNaN(val) ? 0f : Mathf.Clamp(val, -1f, 1f);
                    }
            }

            clip = AudioClip.Create("WavClip", sampleFrames, channels, sampleRate, false);
            clip.SetData(samples, 0);
            return true;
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