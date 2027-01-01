using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using Unity.Collections;
using UnityEngine;
using CompressionLevel = System.IO.Compression.CompressionLevel;

namespace Game.Theming
{
    public enum PseqPixelFormat : byte
    {
        Rgba32 = 1,
        Astc4x4 = 2,
        Astc6x6 = 3,
        Astc8x8 = 4
    }

    public enum PseqCompression : byte
    {
        None = 0,
        Deflate = 1
    }

    [Flags]
    public enum PseqFlags : ushort
    {
        None = 0,
        Srgb = 1 << 0,
        PremultipliedAlpha = 1 << 1
    }

    public readonly struct PseqHeader
    {
        public const int SizeInBytes = 32;
        public const ushort CurrentVersion = 1;

        public readonly ushort Version;
        public readonly PseqPixelFormat PixelFormat;
        public readonly PseqCompression Compression;
        public readonly ushort Width;
        public readonly ushort Height;
        public readonly ushort FrameCount;
        public readonly PseqFlags Flags;
        public readonly uint BytesPerFrame;
        public readonly uint PayloadSize;

        public PseqHeader(
            PseqPixelFormat pixelFormat,
            PseqCompression compression,
            ushort width,
            ushort height,
            ushort frameCount,
            PseqFlags flags,
            uint bytesPerFrame,
            uint payloadSize)
        {
            Version = CurrentVersion;
            PixelFormat = pixelFormat;
            Compression = compression;
            Width = width;
            Height = height;
            FrameCount = frameCount;
            Flags = flags;
            BytesPerFrame = bytesPerFrame;
            PayloadSize = payloadSize;
        }

        public bool IsSrgb => (Flags & PseqFlags.Srgb) != 0;
        public bool IsPremultipliedAlpha => (Flags & PseqFlags.PremultipliedAlpha) != 0;
    }

    public static class PseqFile
    {
        private static readonly byte[] MagicBytes = { (byte)'P', (byte)'S', (byte)'E', (byte)'Q' };

        public static uint CalculateFrameByteSize(PseqPixelFormat format, int width, int height)
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentOutOfRangeException(nameof(width), "PSEQ dimensions must be positive.");

            return format switch
            {
                PseqPixelFormat.Rgba32 => (uint)(width * height * 4),
                PseqPixelFormat.Astc4x4 => (uint)((width + 3) / 4 * ((height + 3) / 4) * 16),
                PseqPixelFormat.Astc6x6 => (uint)((width + 5) / 6 * ((height + 5) / 6) * 16),
                PseqPixelFormat.Astc8x8 => (uint)((width + 7) / 8 * ((height + 7) / 8) * 16),
                _ => throw new NotSupportedException($"Unsupported PSEQ pixel format: {format}")
            };
        }

        public static TextureFormat ToUnityTextureFormat(PseqPixelFormat format)
        {
            return format switch
            {
                PseqPixelFormat.Rgba32 => TextureFormat.RGBA32,
                PseqPixelFormat.Astc4x4 => TextureFormat.ASTC_4x4,
                PseqPixelFormat.Astc6x6 => TextureFormat.ASTC_6x6,
                PseqPixelFormat.Astc8x8 => TextureFormat.ASTC_8x8,
                _ => throw new NotSupportedException($"Unsupported PSEQ pixel format: {format}")
            };
        }

        public static PseqPixelFormat FromUnityTextureFormat(TextureFormat format)
        {
            return format switch
            {
                TextureFormat.RGBA32 => PseqPixelFormat.Rgba32,
                TextureFormat.ASTC_4x4 => PseqPixelFormat.Astc4x4,
                TextureFormat.ASTC_6x6 => PseqPixelFormat.Astc6x6,
                TextureFormat.ASTC_8x8 => PseqPixelFormat.Astc8x8,
                _ => throw new NotSupportedException($"TextureFormat {format} cannot be stored in PSEQ.")
            };
        }

        public static void Write(
            string outputPath,
            PseqPixelFormat pixelFormat,
            PseqCompression compression,
            ushort width,
            ushort height,
            PseqFlags flags,
            byte[][] frameSlices)
        {
            if (frameSlices == null || frameSlices.Length == 0)
                throw new ArgumentException("At least one frame slice is required.", nameof(frameSlices));

            var bytesPerFrame = CalculateFrameByteSize(pixelFormat, width, height);
            var rawTotalSize = checked((int)(bytesPerFrame * (uint)frameSlices.Length));
            var rawConcatenated = new byte[rawTotalSize];

            for (var i = 0; i < frameSlices.Length; i++)
            {
                var slice = frameSlices[i];
                if (slice == null || (uint)slice.Length != bytesPerFrame)
                    throw new InvalidDataException(
                        $"Frame {i} byte count ({slice?.Length ?? 0}) does not match expected {bytesPerFrame}.");

                Buffer.BlockCopy(slice, 0, rawConcatenated, i * (int)bytesPerFrame, (int)bytesPerFrame);
            }

            byte[] payload;
            if (compression == PseqCompression.Deflate)
            {
                using var compressedStream = new MemoryStream();
                using (var deflate = new DeflateStream(compressedStream, CompressionLevel.Optimal, true))
                {
                    deflate.Write(rawConcatenated, 0, rawConcatenated.Length);
                }

                payload = compressedStream.ToArray();
            }
            else
            {
                payload = rawConcatenated;
            }

            var header = new PseqHeader(
                pixelFormat,
                compression,
                width,
                height,
                checked((ushort)frameSlices.Length),
                flags,
                bytesPerFrame,
                checked((uint)payload.Length));

            var directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            Span<byte> headerBytes = stackalloc byte[PseqHeader.SizeInBytes];
            WriteHeader(header, headerBytes);

            using var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None);
            fs.Write(headerBytes);
            fs.Write(payload, 0, payload.Length);
        }

        public static PseqHeader ParseHeader(ReadOnlySpan<byte> data)
        {
            if (data.Length < PseqHeader.SizeInBytes)
                throw new InvalidDataException("PSEQ file is smaller than the 32-byte header.");

            if (data[0] != MagicBytes[0] ||
                data[1] != MagicBytes[1] ||
                data[2] != MagicBytes[2] ||
                data[3] != MagicBytes[3])
                throw new InvalidDataException("Invalid PSEQ magic header.");

            var version = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(4, 2));
            if (version != PseqHeader.CurrentVersion)
                throw new NotSupportedException($"Unsupported PSEQ version: {version}");

            var pixelFormat = (PseqPixelFormat)data[6];
            var compression = (PseqCompression)data[7];
            var width = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(8, 2));
            var height = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(10, 2));
            var frameCount = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(12, 2));
            var flags = (PseqFlags)BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(14, 2));
            var bytesPerFrame = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(16, 4));
            var payloadSize = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(20, 4));

            if (width == 0 || height == 0 || frameCount == 0)
                throw new InvalidDataException("PSEQ width, height, and frameCount must all be non-zero.");

            var expectedBytesPerFrame = CalculateFrameByteSize(pixelFormat, width, height);
            if (bytesPerFrame != expectedBytesPerFrame)
                throw new InvalidDataException(
                    $"PSEQ bytesPerFrame mismatch: header={bytesPerFrame}, expected={expectedBytesPerFrame}.");

            return new PseqHeader(
                pixelFormat,
                compression,
                width,
                height,
                frameCount,
                flags,
                bytesPerFrame,
                payloadSize);
        }

        public static Texture2DArray LoadTextureArray(byte[] fileBytes, string debugName, out PseqHeader header)
        {
            if (fileBytes == null)
                throw new ArgumentNullException(nameof(fileBytes));

            header = ParseHeader(fileBytes);
            if (fileBytes.Length < PseqHeader.SizeInBytes + (int)header.PayloadSize)
                throw new InvalidDataException("Truncated PSEQ payload.");

            var unityFormat = ToUnityTextureFormat(header.PixelFormat);
            if (!SystemInfo.SupportsTextureFormat(unityFormat))
                throw new NotSupportedException(
                    $"Current GPU does not support PSEQ TextureFormat '{unityFormat}' for '{debugName}'.");

            var uncompressedTotal = checked((int)(header.BytesPerFrame * header.FrameCount));
            byte[] rawBuffer;
            int rawOffset;

            if (header.Compression == PseqCompression.None)
            {
                if ((int)header.PayloadSize != uncompressedTotal)
                    throw new InvalidDataException("Uncompressed PSEQ payload size mismatch.");

                rawBuffer = fileBytes;
                rawOffset = PseqHeader.SizeInBytes;
            }
            else if (header.Compression == PseqCompression.Deflate)
            {
                rawBuffer = new byte[uncompressedTotal];
                rawOffset = 0;

                using var compressedStream = new MemoryStream(
                    fileBytes,
                    PseqHeader.SizeInBytes,
                    (int)header.PayloadSize,
                    false);
                using var deflate = new DeflateStream(compressedStream, CompressionMode.Decompress);
                ReadExact(deflate, rawBuffer, uncompressedTotal);
            }
            else
            {
                throw new NotSupportedException($"Unsupported PSEQ compression mode: {header.Compression}");
            }

            var linear = !header.IsSrgb;
            var textureArray = new Texture2DArray(
                header.Width,
                header.Height,
                header.FrameCount,
                unityFormat,
                false,
                linear)
            {
                name = debugName,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var bytesPerFrame = (int)header.BytesPerFrame;
            using var nativeData =
                new NativeArray<byte>(bytesPerFrame, Allocator.Temp, NativeArrayOptions.UninitializedMemory);

            for (var slice = 0; slice < header.FrameCount; slice++)
            {
                NativeArray<byte>.Copy(rawBuffer, rawOffset + slice * bytesPerFrame, nativeData, 0, bytesPerFrame);
                textureArray.SetPixelData(nativeData, 0, slice);
            }

            textureArray.Apply(false, true);
            return textureArray;
        }

        private static void WriteHeader(in PseqHeader header, Span<byte> destination)
        {
            destination.Clear();
            MagicBytes.CopyTo(destination);
            BinaryPrimitives.WriteUInt16LittleEndian(destination.Slice(4, 2), header.Version);
            destination[6] = (byte)header.PixelFormat;
            destination[7] = (byte)header.Compression;
            BinaryPrimitives.WriteUInt16LittleEndian(destination.Slice(8, 2), header.Width);
            BinaryPrimitives.WriteUInt16LittleEndian(destination.Slice(10, 2), header.Height);
            BinaryPrimitives.WriteUInt16LittleEndian(destination.Slice(12, 2), header.FrameCount);
            BinaryPrimitives.WriteUInt16LittleEndian(destination.Slice(14, 2), (ushort)header.Flags);
            BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(16, 4), header.BytesPerFrame);
            BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(20, 4), header.PayloadSize);
        }

        private static void ReadExact(Stream stream, byte[] destination, int count)
        {
            var totalRead = 0;
            while (totalRead < count)
            {
                var read = stream.Read(destination, totalRead, count - totalRead);
                if (read <= 0)
                    throw new EndOfStreamException(
                        $"Unexpected EOF while decompressing PSEQ payload ({totalRead}/{count} bytes).");

                totalRead += read;
            }
        }
    }
}