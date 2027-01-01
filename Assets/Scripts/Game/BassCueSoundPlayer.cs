#if !UNITY_OPENHARMONY
using System;
using System.IO;
using System.Runtime.InteropServices;
using AOT;
using Game.Theming;
using ManagedBass;
using ManagedBass.Mix;
using UI.Settings;
using UnityEngine;

namespace Game
{
    public class BassCueSoundPlayer : CueSoundPlayerBase
    {
#if UNITY_IOS && !UNITY_EDITOR
        private const string BassLibraryName = "__Internal";
#else
        private const string BassLibraryName = "bass";
#endif

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate void NativeFileCloseProc(IntPtr user);

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate long NativeFileLengthProc(IntPtr user);

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate int NativeFileReadProc(IntPtr buffer, int length, IntPtr user);

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate int NativeFileSeekProc(long offset, IntPtr user);

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeFileProcedures
        {
            public IntPtr Close;
            public IntPtr Length;
            public IntPtr Read;
            public IntPtr Seek;
        }

        private static readonly NativeFileCloseProc StaticCloseProc = CloseProc;
        private static readonly NativeFileLengthProc StaticLengthProc = LengthProc;
        private static readonly NativeFileReadProc StaticReadProc = ReadProc;
        private static readonly NativeFileSeekProc StaticSeekProc = SeekProc;

        private static readonly NativeFileProcedures SharedFileProcedures = new()
        {
            Close = Marshal.GetFunctionPointerForDelegate(StaticCloseProc),
            Length = Marshal.GetFunctionPointerForDelegate(StaticLengthProc),
            Read = Marshal.GetFunctionPointerForDelegate(StaticReadProc),
            Seek = Marshal.GetFunctionPointerForDelegate(StaticSeekProc)
        };

        // Call BASS directly to bypass ManagedBass.ChannelReferences.Add, which registers an
        // unattributed SyncProcedure and throws NotSupportedException on Android IL2CPP.
        [DllImport(BassLibraryName, EntryPoint = "BASS_StreamCreateFileUser",
            CallingConvention = CallingConvention.Winapi)]
        private static extern int NativeStreamCreateFileUser(StreamSystem system, BassFlags flags,
            in NativeFileProcedures procedures, IntPtr user);

        private bool _hasPaused;
        private bool _isPlaying;
        private long _pausedSongFrame;
        private CueTrackRenderer _renderer;
        private long _resumeStartSongFrame;
        private long _silentPreRollFrames;
        private GCHandle _stateHandle;
        private int _stream;
        private VirtualStreamState _streamState;
        private float _volume;
        private VirtualCueWav _wav;

        ~BassCueSoundPlayer()
        {
            Dispose();
        }

        public override void Initialize(int[] timeTableInMilliSeconds, string soundKey = SkinKeys.SfxCue)
        {
            CheckDisposed();
            ReleaseResources();

            _isPlaying = false;
            _hasPaused = false;
            _pausedSongFrame = 0;
            _silentPreRollFrames = 0;
            _resumeStartSongFrame = 0;

            if (timeTableInMilliSeconds == null || timeTableInMilliSeconds.Length == 0)
                return;

            _volume = Mathf.Clamp01(SettingsPool.GetValue("volume.cue_sound") / 10f);
            if (_volume <= 0f)
                return;

            GlobalAudioMixer.Init();

            var mixerInfo = Bass.ChannelGetInfo(GlobalAudioMixer.MixerHandle);
            var sampleRate = mixerInfo.Frequency > 0 ? mixerInfo.Frequency : GlobalAudioMixer.SampleRate;
            var channels = mixerInfo.Channels > 0 ? mixerInfo.Channels : GlobalAudioMixer.Channels;

            var cuePcmBytes = LoadCuePcm16(sampleRate, channels, soundKey);
            if (cuePcmBytes.Length == 0)
                return;

            var renderer = new CueTrackRenderer(timeTableInMilliSeconds, cuePcmBytes, sampleRate, channels);
            if (!renderer.HasCues)
                return;

            _renderer = renderer;
            _wav = new VirtualCueWav(renderer);
            _streamState = new VirtualStreamState(_wav);
            _stateHandle = GCHandle.Alloc(_streamState, GCHandleType.Normal);
        }

        public override void Play(int delayInMilliSeconds)
        {
            CheckDisposed();

            if (_renderer == null || _wav == null || _streamState == null || !_stateHandle.IsAllocated || _volume <= 0f)
                return;

            if (_isPlaying)
                Pause();

            var delayFrames = (long)Math.Round(Math.Max(0, delayInMilliSeconds) / 1000.0 * _renderer.SampleRate);

            long silentPreRollFrames;
            long resumeStartSongFrame;
            long minOnsetSongFrame;

            if (!_hasPaused)
            {
                silentPreRollFrames = 0;
                resumeStartSongFrame = -delayFrames;
                minOnsetSongFrame = -delayFrames;
            }
            else if (_pausedSongFrame <= 0)
            {
                silentPreRollFrames = Math.Max(0L, delayFrames + _pausedSongFrame);
                resumeStartSongFrame = silentPreRollFrames - delayFrames;
                minOnsetSongFrame = _pausedSongFrame;
            }
            else
            {
                silentPreRollFrames = delayFrames;
                resumeStartSongFrame = _pausedSongFrame;
                minOnsetSongFrame = _pausedSongFrame;
            }

            if (!_renderer.HasCuesFrom(minOnsetSongFrame))
                return;

            FreeStream();

            _silentPreRollFrames = silentPreRollFrames;
            _resumeStartSongFrame = resumeStartSongFrame;
            _wav.Configure(silentPreRollFrames, resumeStartSongFrame, minOnsetSongFrame);
            _streamState.Reset();

            _stream = NativeStreamCreateFileUser(StreamSystem.NoBuffer, BassFlags.Decode, in SharedFileProcedures,
                GCHandle.ToIntPtr(_stateHandle));
            if (_stream == 0)
                throw new InvalidOperationException($"Failed to create virtual cue stream: {Bass.LastError}");

            Bass.ChannelSetAttribute(_stream, ChannelAttribute.Buffer, 0);
            Bass.ChannelSetAttribute(_stream, ChannelAttribute.Volume, _volume);

            if (!BassMix.MixerAddChannel(GlobalAudioMixer.MixerHandle, _stream,
                    BassFlags.Default | BassFlags.MixerChanNoRampin))
            {
                var error = Bass.LastError;
                Bass.StreamFree(_stream);
                _stream = 0;
                throw new InvalidOperationException($"Failed to add virtual cue stream to mixer: {error}");
            }

            _isPlaying = true;
        }

        public override void Pause()
        {
            CheckDisposed();

            if (!_isPlaying)
                return;

            if (_stream != 0 && _renderer != null)
            {
                if (Bass.ChannelIsActive(_stream) == PlaybackState.Stopped)
                {
                    _pausedSongFrame = _renderer.LastEndSongFrame;
                }
                else
                {
                    var bytePos = Math.Max(0L, Bass.ChannelGetPosition(_stream));
                    var virtualFrame = bytePos / _renderer.FrameBytes;
                    _pausedSongFrame = virtualFrame < _silentPreRollFrames
                        ? _resumeStartSongFrame
                        : _resumeStartSongFrame + (virtualFrame - _silentPreRollFrames);
                }
            }

            _hasPaused = true;
            _isPlaying = false;
            FreeStream();
        }

        protected override void DisposeCore()
        {
            ReleaseResources();
        }

        private void FreeStream()
        {
            if (_stream == 0)
                return;

            BassMix.MixerRemoveChannel(_stream);
            Bass.StreamFree(_stream);
            _stream = 0;
        }

        private void ReleaseResources()
        {
            _isPlaying = false;
            FreeStream();

            if (_stateHandle.IsAllocated)
                _stateHandle.Free();

            _streamState = null;
            _wav = null;
            _renderer = null;
        }

        private static byte[] LoadCuePcm16(int sampleRate, int channels, string soundKey)
        {
            if (string.IsNullOrEmpty(soundKey) ||
                !SfxManager.Instance.GameSoundNameData.audioSoundNameDataDict.TryGetValue(soundKey, out var soundData))
                return Array.Empty<byte>();

            byte[] encodedBytes;
            if (soundData.inStreamingAssets)
            {
                var path = Path.Combine(soundData.directoryRelativeToStreamingAssets,
                    soundData.fileNameRelativeToDirectory);
                if (!BetterStreamingAssets.FileExists(path))
                    return Array.Empty<byte>();

                encodedBytes = BetterStreamingAssets.ReadAllBytes(path);
            }
            else
            {
                if (!File.Exists(soundData.fileNameRelativeToDirectory))
                    return Array.Empty<byte>();

                encodedBytes = File.ReadAllBytes(soundData.fileNameRelativeToDirectory);
            }

            if (encodedBytes == null || encodedBytes.Length == 0)
                return Array.Empty<byte>();

            var handle = GCHandle.Alloc(encodedBytes, GCHandleType.Pinned);
            var decode = 0;
            var mixer = 0;
            try
            {
                decode = Bass.CreateStream(handle.AddrOfPinnedObject(), 0, encodedBytes.LongLength,
                    BassFlags.Decode | BassFlags.Prescan);
                if (decode == 0)
                    throw new InvalidOperationException($"Failed to decode cue sound: {Bass.LastError}");

                var durationSeconds = Math.Max(0.0, Bass.ChannelBytes2Seconds(decode, Bass.ChannelGetLength(decode)));
                mixer = BassMix.CreateMixerStream(sampleRate, channels, BassFlags.Decode | BassFlags.MixerEnd);
                if (mixer == 0 || !BassMix.MixerAddChannel(mixer, decode,
                        BassFlags.Default | BassFlags.MixerChanNoRampin))
                    throw new InvalidOperationException($"Failed to resample cue sound: {Bass.LastError}");

                var frameBytes = channels * sizeof(short);
                var estimatedBytes = ((int)Math.Ceiling(durationSeconds * sampleRate) + sampleRate) * frameBytes;
                var pcm = new byte[Math.Max(frameBytes, estimatedBytes)];
                var chunk = new byte[sampleRate * frameBytes];
                var written = 0;

                while (true)
                {
                    var read = Bass.ChannelGetData(mixer, chunk, chunk.Length);
                    if (read <= 0)
                        break;

                    if (written + read > pcm.Length)
                        Array.Resize(ref pcm, written + read + chunk.Length);

                    Buffer.BlockCopy(chunk, 0, pcm, written, read);
                    written += read;
                }

                written -= written % frameBytes;
                if (written != pcm.Length)
                    Array.Resize(ref pcm, written);

                return pcm;
            }
            finally
            {
                if (mixer != 0)
                {
                    if (decode != 0)
                        BassMix.MixerRemoveChannel(decode);
                    Bass.StreamFree(mixer);
                }

                if (decode != 0)
                    Bass.StreamFree(decode);

                handle.Free();
            }
        }

        [MonoPInvokeCallback(typeof(NativeFileCloseProc))]
        private static void CloseProc(IntPtr user)
        {
        }

        [MonoPInvokeCallback(typeof(NativeFileLengthProc))]
        private static long LengthProc(IntPtr user)
        {
            try
            {
                return TryGetState(user, out var state) ? state.Length : 0;
            }
            catch
            {
                return 0;
            }
        }

        [MonoPInvokeCallback(typeof(NativeFileReadProc))]
        private static int ReadProc(IntPtr buffer, int length, IntPtr user)
        {
            try
            {
                return TryGetState(user, out var state) ? state.Read(buffer, length) : 0;
            }
            catch
            {
                return 0;
            }
        }

        [MonoPInvokeCallback(typeof(NativeFileSeekProc))]
        private static int SeekProc(long offset, IntPtr user)
        {
            try
            {
                return TryGetState(user, out var state) && state.Seek(offset) ? 1 : 0;
            }
            catch
            {
                return 0;
            }
        }

        private static bool TryGetState(IntPtr user, out VirtualStreamState state)
        {
            if (user == IntPtr.Zero)
            {
                state = null;
                return false;
            }

            state = GCHandle.FromIntPtr(user).Target as VirtualStreamState;
            return state != null;
        }

        private sealed class CueTrackRenderer
        {
            private readonly int _cueFrameCount;
            private readonly byte[] _cuePcmBytes;
            private readonly long[] _ends;
            private readonly long[] _starts;

            public CueTrackRenderer(int[] timeTableMs, byte[] cuePcmBytes, int sampleRate, int channels)
            {
                SampleRate = sampleRate;
                Channels = channels;
                FrameBytes = channels * sizeof(short);
                _cuePcmBytes = cuePcmBytes;
                _cueFrameCount = cuePcmBytes.Length / FrameBytes;

                if (_cueFrameCount <= 0 || timeTableMs == null || timeTableMs.Length == 0)
                {
                    _starts = Array.Empty<long>();
                    _ends = Array.Empty<long>();
                    return;
                }

                var rawStarts = new long[timeTableMs.Length];
                for (var i = 0; i < timeTableMs.Length; i++)
                    rawStarts[i] = (long)Math.Round(timeTableMs[i] / 1000.0 * sampleRate);

                Array.Sort(rawStarts);

                var uniqueCount = 1;
                for (var i = 1; i < rawStarts.Length; i++)
                    if (rawStarts[i] != rawStarts[uniqueCount - 1])
                        rawStarts[uniqueCount++] = rawStarts[i];

                if (uniqueCount != rawStarts.Length)
                    Array.Resize(ref rawStarts, uniqueCount);

                var ends = new long[rawStarts.Length];
                for (var i = 0; i < rawStarts.Length; i++)
                {
                    var start = rawStarts[i];
                    var end = start + _cueFrameCount;
                    if (i + 1 < rawStarts.Length)
                        end = Math.Min(end, rawStarts[i + 1]);

                    ends[i] = Math.Max(start, end);
                }

                _starts = rawStarts;
                _ends = ends;
            }

            public int SampleRate { get; }
            public int Channels { get; }
            public int FrameBytes { get; }
            public bool HasCues => _starts.Length > 0;
            public long LastOnsetSongFrame => _starts.Length > 0 ? _starts[_starts.Length - 1] : 0;
            public long LastEndSongFrame => _ends.Length > 0 ? _ends[_ends.Length - 1] : 0;

            public bool HasCuesFrom(long minOnsetSongFrame)
            {
                return _starts.Length > 0 && LastOnsetSongFrame >= minOnsetSongFrame;
            }

            public void RenderPcm16(long startSongFrame, int frameCount, long minOnsetSongFrame, Span<byte> destination)
            {
                if (frameCount <= 0)
                    return;

                var totalBytes = frameCount * FrameBytes;
                var output = destination.Slice(0, totalBytes);
                output.Clear();

                if (_starts.Length == 0)
                    return;

                var searchFloor = minOnsetSongFrame > long.MinValue + _cueFrameCount
                    ? Math.Max(minOnsetSongFrame, startSongFrame - _cueFrameCount)
                    : startSongFrame - _cueFrameCount;

                var index = LowerBound(searchFloor);
                var endSongFrame = startSongFrame + frameCount;

                for (var i = index; i < _starts.Length; i++)
                {
                    var onset = _starts[i];
                    if (onset >= endSongFrame)
                        break;

                    if (onset < minOnsetSongFrame)
                        continue;

                    var onsetEnd = _ends[i];
                    if (onsetEnd <= startSongFrame)
                        continue;

                    var segStart = Math.Max(startSongFrame, onset);
                    var segEnd = Math.Min(endSongFrame, onsetEnd);
                    if (segEnd <= segStart)
                        continue;

                    var segFrames = (int)(segEnd - segStart);
                    var srcByteOffset = (int)(segStart - onset) * FrameBytes;
                    var dstByteOffset = (int)(segStart - startSongFrame) * FrameBytes;
                    var segBytes = segFrames * FrameBytes;

                    _cuePcmBytes.AsSpan(srcByteOffset, segBytes).CopyTo(output.Slice(dstByteOffset, segBytes));
                }
            }

            private int LowerBound(long targetFrame)
            {
                var low = 0;
                var high = _starts.Length;
                while (low < high)
                {
                    var mid = low + ((high - low) >> 1);
                    if (_starts[mid] < targetFrame)
                        low = mid + 1;
                    else
                        high = mid;
                }

                return low;
            }
        }

        private sealed class VirtualCueWav
        {
            private const int HeaderSize = 44;
            private const int InitialScratchBytes = 16384;

            private readonly int _frameBytes;
            private readonly byte[] _header = new byte[HeaderSize];
            private readonly CueTrackRenderer _renderer;
            private readonly object _sync = new();

            private long _bodyFrameCount;
            private long _minOnsetSongFrame;
            private long _resumeStartSongFrame;
            private byte[] _scratch = new byte[InitialScratchBytes];
            private long _silentPreRollFrames;

            public VirtualCueWav(CueTrackRenderer renderer)
            {
                _renderer = renderer;
                _frameBytes = renderer.FrameBytes;

                WriteTag(_header, 0, "RIFF");
                WriteTag(_header, 8, "WAVE");
                WriteTag(_header, 12, "fmt ");
                WriteInt32(_header, 16, 16);
                WriteInt16(_header, 20, 1);
                WriteInt16(_header, 22, (short)renderer.Channels);
                WriteInt32(_header, 24, renderer.SampleRate);
                WriteInt32(_header, 28, renderer.SampleRate * _frameBytes);
                WriteInt16(_header, 32, (short)_frameBytes);
                WriteInt16(_header, 34, 16);
                WriteTag(_header, 36, "data");

                Configure(0, 0, long.MinValue);
            }

            public long Length { get; private set; }

            public void Configure(long silentPreRollFrames, long resumeStartSongFrame, long minOnsetSongFrame)
            {
                lock (_sync)
                {
                    _silentPreRollFrames = Math.Max(0L, silentPreRollFrames);
                    _resumeStartSongFrame = resumeStartSongFrame;
                    _minOnsetSongFrame = minOnsetSongFrame;

                    var bodyFrames = Math.Max(1L, _renderer.LastEndSongFrame - resumeStartSongFrame);
                    var maxTotalFrames = (int.MaxValue - 36L) / _frameBytes;
                    var clampedPreRoll = Math.Min(_silentPreRollFrames, maxTotalFrames - 1);
                    _silentPreRollFrames = clampedPreRoll;
                    _bodyFrameCount = Math.Min(bodyFrames, maxTotalFrames - clampedPreRoll);

                    var dataSize = (_silentPreRollFrames + _bodyFrameCount) * _frameBytes;
                    WriteInt32(_header, 4, (int)dataSize + 36);
                    WriteInt32(_header, 40, (int)dataSize);
                    Length = HeaderSize + dataSize;
                }
            }

            public int Read(long position, Span<byte> destination)
            {
                lock (_sync)
                {
                    if (position < 0 || position >= Length || destination.Length == 0)
                        return 0;

                    var count = (int)Math.Min(destination.Length, Length - position);
                    var headerCount = 0;

                    if (position < HeaderSize)
                    {
                        headerCount = (int)Math.Min(count, HeaderSize - position);
                        _header.AsSpan((int)position, headerCount).CopyTo(destination);
                    }

                    if (headerCount < count)
                    {
                        var dataOffset = Math.Max(0L, position + headerCount - HeaderSize);
                        ReadData(dataOffset, destination.Slice(headerCount, count - headerCount));
                    }

                    return count;
                }
            }

            private void ReadData(long byteOffset, Span<byte> destination)
            {
                if (destination.Length == 0)
                    return;

                var firstFrame = byteOffset / _frameBytes;
                var offsetInFrame = (int)(byteOffset % _frameBytes);
                var frames = (offsetInFrame + destination.Length + _frameBytes - 1) / _frameBytes;
                var byteCount = frames * _frameBytes;

                if (_scratch.Length < byteCount)
                    _scratch = new byte[byteCount];

                var window = _scratch.AsSpan(0, byteCount);
                window.Clear();

                var bodyStart = Math.Max(firstFrame, _silentPreRollFrames);
                var bodyEnd = Math.Min(firstFrame + frames, _silentPreRollFrames + _bodyFrameCount);
                if (bodyEnd > bodyStart)
                {
                    var bodyFrames = (int)(bodyEnd - bodyStart);
                    var destinationOffset = (int)((bodyStart - firstFrame) * _frameBytes);
                    var startSongFrame = _resumeStartSongFrame + (bodyStart - _silentPreRollFrames);

                    _renderer.RenderPcm16(startSongFrame, bodyFrames, _minOnsetSongFrame,
                        window.Slice(destinationOffset, bodyFrames * _frameBytes));
                }

                window.Slice(offsetInFrame, destination.Length).CopyTo(destination);
            }

            private static void WriteTag(byte[] destination, int offset, string tag)
            {
                for (var i = 0; i < tag.Length; i++)
                    destination[offset + i] = (byte)tag[i];
            }

            private static void WriteInt16(byte[] destination, int offset, short value)
            {
                destination[offset] = (byte)value;
                destination[offset + 1] = (byte)(value >> 8);
            }

            private static void WriteInt32(byte[] destination, int offset, int value)
            {
                destination[offset] = (byte)value;
                destination[offset + 1] = (byte)(value >> 8);
                destination[offset + 2] = (byte)(value >> 16);
                destination[offset + 3] = (byte)(value >> 24);
            }
        }

        private sealed class VirtualStreamState
        {
            private const int InitialBufferBytes = 16384;

            private readonly object _sync = new();
            private readonly VirtualCueWav _wav;
            private byte[] _buffer = new byte[InitialBufferBytes];
            private long _position;

            public VirtualStreamState(VirtualCueWav wav)
            {
                _wav = wav;
            }

            public long Length => _wav.Length;

            public void Reset()
            {
                lock (_sync)
                {
                    _position = 0;
                }
            }

            public int Read(IntPtr buffer, int length)
            {
                if (buffer == IntPtr.Zero || length <= 0)
                    return 0;

                lock (_sync)
                {
                    var remaining = _wav.Length - _position;
                    if (remaining <= 0)
                        return 0;

                    var count = (int)Math.Min(length, remaining);
                    if (_buffer.Length < count)
                        _buffer = new byte[count];

                    var read = _wav.Read(_position, _buffer.AsSpan(0, count));
                    if (read <= 0)
                        return 0;

                    Marshal.Copy(_buffer, 0, buffer, read);
                    _position += read;
                    return read;
                }
            }

            public bool Seek(long offset)
            {
                lock (_sync)
                {
                    if (offset < 0 || offset > _wav.Length)
                        return false;

                    _position = offset;
                    return true;
                }
            }
        }
    }
}
#endif