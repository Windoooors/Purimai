#if !UNITY_OPENHARMONY
using System;
using ManagedBass;
using ManagedBass.Mix;
using UI;

namespace Game
{
    public static class GlobalAudioMixer
    {
        public const int SampleRate = 44100;
        public const int Channels = 2;

        public static int MixerHandle { get; private set; }

        public static void Init()
        {
            if (MixerHandle != 0) return;

            Bass.Configure(Configuration.UpdatePeriod, 5);
            Bass.Configure(Configuration.DeviceBufferLength, 8);

            if (!Bass.Init(-1, SampleRate, DeviceInitFlags.Latency))
                if (Bass.LastError != Errors.Already)
                    throw new Exception("BASS Init Failed");

            MixerHandle = BassMix.CreateMixerStream(SampleRate, Channels, BassFlags.Default);
            Bass.ChannelSetAttribute(MixerHandle, ChannelAttribute.Buffer, 0);

            Bass.ChannelPlay(MixerHandle);

            UIManager.OnApplicationLoseFocus += OnApplicationLoseFocus;
            UIManager.OnApplicationHasFocus += OnApplicationHasFocus;
        }

        public static void Free()
        {
            if (MixerHandle == 0) return;

            UIManager.OnApplicationLoseFocus -= OnApplicationLoseFocus;
            UIManager.OnApplicationHasFocus -= OnApplicationHasFocus;

            Bass.StreamFree(MixerHandle);
            MixerHandle = 0;
            Bass.Free();
        }

        private static void OnApplicationLoseFocus()
        {
            if (MixerHandle != 0)
                Bass.ChannelPause(MixerHandle);
        }

        private static void OnApplicationHasFocus()
        {
            if (MixerHandle != 0)
                Bass.ChannelPlay(MixerHandle);
        }
    }

    public class BassAudioHandler : AudioHandlerBase
    {
        private const BassFlags MixerPauseFlag = BassFlags.MixerChanPause;
        private const BassFlags MixerChannelFlags = BassFlags.Default | BassFlags.MixerChanNoRampin;

        private long _delayAnchorPosition;
        private bool _hasPendingDelay;
        private int _sourceStream;

        public BassAudioHandler(string filePath, float speed = 1) : base(speed)
        {
            InitFromFile(filePath);
        }

        public BassAudioHandler(byte[] data, float speed = 1) : base(speed)
        {
            var tempFilePath = WriteTempAudioFile(data);
            InitFromFile(tempFilePath);
        }

        public override bool IsPlaying
        {
            get
            {
                if (IsDisposed || _sourceStream == 0) return false;
                var inMixer = BassMix.ChannelGetMixer(_sourceStream) != 0;
                if (!inMixer || ChannelHasFlag(_sourceStream, MixerPauseFlag))
                    return false;

                if (_hasPendingDelay)
                {
                    if (Bass.ChannelGetPosition(_sourceStream) == _delayAnchorPosition)
                        return false;

                    _hasPendingDelay = false;
                }

                return Bass.ChannelIsActive(_sourceStream) == PlaybackState.Playing;
            }
        }

        public override float Volume
        {
            get
            {
                CheckDisposed();
                Bass.ChannelGetAttribute(_sourceStream, ChannelAttribute.Volume, out var vol);
                return vol;
            }
            set
            {
                CheckDisposed();
                Bass.ChannelSetAttribute(_sourceStream, ChannelAttribute.Volume, Math.Clamp(value, 0f, 1f));
            }
        }

        public override double Duration
        {
            get
            {
                CheckDisposed();
                return SourceToScaled(Bass.ChannelBytes2Seconds(_sourceStream, Bass.ChannelGetLength(_sourceStream)));
            }
        }

        public override void Play()
        {
            CheckDisposed();

            if (_hasPendingDelay)
            {
                ReattachToMixer(false);
                return;
            }

            if (ChannelHasFlag(_sourceStream, MixerPauseFlag))
                BassMix.ChannelRemoveFlag(_sourceStream, MixerPauseFlag);
        }

        public override void PlayDelayed(double delaySeconds)
        {
            CheckDisposed();

            if (delaySeconds <= 0)
            {
                Play();
                return;
            }

            var mixer = GlobalAudioMixer.MixerHandle;
            var mixerInfo = Bass.ChannelGetInfo(mixer);
            var sampleRate = mixerInfo.Frequency > 0 ? mixerInfo.Frequency : GlobalAudioMixer.SampleRate;
            var channels = mixerInfo.Channels > 0 ? mixerInfo.Channels : GlobalAudioMixer.Channels;
            var frameBytes = channels * ((mixerInfo.Flags & BassFlags.Float) != 0 ? sizeof(float) : sizeof(short));
            var delayFrames = (long)Math.Round(delaySeconds * sampleRate);
            var delayBytes = delayFrames * frameBytes;

            if (delayBytes <= 0)
            {
                Play();
                return;
            }

            _delayAnchorPosition = Bass.ChannelGetPosition(_sourceStream);
            _hasPendingDelay = true;

            Bass.ChannelLock(mixer);
            try
            {
                BassMix.MixerRemoveChannel(_sourceStream);
                BassMix.MixerAddChannel(mixer, _sourceStream, MixerChannelFlags, delayBytes, 0);
            }
            finally
            {
                Bass.ChannelLock(mixer, false);
            }
        }

        public override void PlayOneShot()
        {
            CheckDisposed();

            if (_hasPendingDelay)
            {
                Bass.ChannelSetPosition(_sourceStream, 0);
                ReattachToMixer(false);
                return;
            }

            BassMix.ChannelSetPosition(_sourceStream, 0);
            Play();
        }

        public override void Pause()
        {
            CheckDisposed();

            if (_hasPendingDelay)
            {
                ReattachToMixer(true);
                return;
            }

            BassMix.ChannelAddFlag(_sourceStream, MixerPauseFlag);
        }

        public override void Stop()
        {
            CheckDisposed();
            Pause();
            Bass.ChannelSetPosition(_sourceStream, 0);
        }

        public override double GetPosition()
        {
            CheckDisposed();
            return SourceToScaled(Bass.ChannelBytes2Seconds(_sourceStream, Bass.ChannelGetPosition(_sourceStream)));
        }

        public override void SetPosition(double seconds)
        {
            CheckDisposed();
            var bytePosition = Bass.ChannelSeconds2Bytes(_sourceStream, ScaledToSource(seconds));
            Bass.ChannelSetPosition(_sourceStream, bytePosition);
            if (_hasPendingDelay)
                _delayAnchorPosition = Bass.ChannelGetPosition(_sourceStream);
        }

        protected override void DisposeCore(bool disposing)
        {
            _hasPendingDelay = false;
            if (_sourceStream == 0) return;

            BassMix.MixerRemoveChannel(_sourceStream);
            Bass.StreamFree(_sourceStream);
            _sourceStream = 0;
        }

        private void InitFromFile(string filePath)
        {
            GlobalAudioMixer.Init();

            _sourceStream = Bass.CreateStream(filePath, 0, 0, BassFlags.Decode | BassFlags.Prescan);

            if (_sourceStream == 0)
                throw new Exception($"Loading Failed: {Bass.LastError}");

            if (Math.Abs(Speed - 1f) > float.Epsilon)
            {
                // Resample the source by changing its playback frequency; the mixer handles the conversion.
                var sourceFrequency = Bass.ChannelGetInfo(_sourceStream).Frequency;
                if (!Bass.ChannelSetAttribute(_sourceStream, ChannelAttribute.Frequency,
                        (float)(sourceFrequency * (double)Speed)))
                {
                    var error = Bass.LastError;
                    Bass.StreamFree(_sourceStream);
                    _sourceStream = 0;
                    throw new Exception($"Setting playback speed failed: {error}");
                }
            }

            BassMix.MixerAddChannel(GlobalAudioMixer.MixerHandle, _sourceStream,
                MixerChannelFlags | MixerPauseFlag);
        }

        private void ReattachToMixer(bool paused)
        {
            _hasPendingDelay = false;
            var mixer = GlobalAudioMixer.MixerHandle;
            if (mixer == 0 || _sourceStream == 0)
                return;

            var flags = paused ? MixerChannelFlags | MixerPauseFlag : MixerChannelFlags;
            Bass.ChannelLock(mixer);
            try
            {
                BassMix.MixerRemoveChannel(_sourceStream);
                BassMix.MixerAddChannel(mixer, _sourceStream, flags);
            }
            finally
            {
                Bass.ChannelLock(mixer, false);
            }
        }

        private static bool ChannelHasFlag(int handle, BassFlags flag)
        {
            var currentFlags = BassMix.ChannelFlags(handle, BassFlags.Default, BassFlags.Default);
            return (currentFlags & flag) == flag;
        }
    }
}
#endif