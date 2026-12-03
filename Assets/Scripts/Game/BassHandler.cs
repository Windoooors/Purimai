/*
using System;
using ManagedBass;
using ManagedBass.Mix;
using UI;

namespace Game
{
    public static class GlobalAudioMixer
    {
        public static int MixerHandle { get; private set; }

        public static void Init()
        {
            if (MixerHandle != 0) return;

            Bass.Configure(Configuration.UpdatePeriod, 5);
            Bass.Configure(Configuration.DeviceBufferLength, 8);

            if (!Bass.Init(-1, 44100, DeviceInitFlags.Latency))
                if (Bass.LastError != Errors.Already)
                    throw new Exception("BASS Init Failed");

            MixerHandle = BassMix.CreateMixerStream(44100, 2, BassFlags.Default);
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

    public class BassHandler : AudioHandlerBase
    {
        private const BassFlags MixerPauseFlag = BassFlags.MixerChanPause;
        private int _sourceStream;

        public BassHandler(string filePath)
        {
            InitFromFile(filePath);
        }

        public BassHandler(byte[] data)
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
                var isPaused = ChannelHasFlag(_sourceStream, MixerPauseFlag);

                return inMixer && !isPaused && Bass.ChannelIsActive(_sourceStream) == PlaybackState.Playing;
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
                return Bass.ChannelBytes2Seconds(_sourceStream, Bass.ChannelGetLength(_sourceStream));
            }
        }

        public override void Play()
        {
            CheckDisposed();

            if (ChannelHasFlag(_sourceStream, MixerPauseFlag))
                BassMix.ChannelRemoveFlag(_sourceStream, MixerPauseFlag);
        }

        public override void PlayOneShot()
        {
            CheckDisposed();

            BassMix.ChannelSetPosition(_sourceStream, 0);
            Play();
        }

        public override void Pause()
        {
            CheckDisposed();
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
            return Bass.ChannelBytes2Seconds(_sourceStream, Bass.ChannelGetPosition(_sourceStream));
        }

        public override void SetPosition(double seconds)
        {
            CheckDisposed();
            Bass.ChannelSetPosition(_sourceStream, Bass.ChannelSeconds2Bytes(_sourceStream, seconds));
        }

        protected override void DisposeCore(bool disposing)
        {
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

            BassMix.MixerAddChannel(GlobalAudioMixer.MixerHandle, _sourceStream,
                BassFlags.Default | BassFlags.MixerChanNoRampin);
            Pause();
        }

        private static bool ChannelHasFlag(int handle, BassFlags flag)
        {
            var currentFlags = BassMix.ChannelFlags(handle, BassFlags.Default, BassFlags.Default);
            return (currentFlags & flag) == flag;
        }
    }
}
*/

