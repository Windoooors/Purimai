using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Game
{
    public abstract class AudioHandlerBase : IDisposable
    {
        protected bool IsDisposed { get; private set; }

        public abstract bool IsPlaying { get; }
        public abstract float Volume { get; set; }
        public abstract double Duration { get; }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        public static AudioHandlerBase Create(string filePath)
        {
            return new UnityAudioHandler(filePath);
        }

        public static AudioHandlerBase Create(byte[] data)
        {
            return new UnityAudioHandler(data);
        }

        public static void FreeGlobal()
        {
            UnityAudioHandler.FreeGlobal();
            //GlobalAudioMixer.Free();
        }

        public abstract void Play();
        public abstract void PlayDelayed(double delaySeconds);
        public abstract void PlayOneShot();
        public abstract void Pause();
        public abstract void Stop();
        public abstract double GetPosition();
        public abstract void SetPosition(double seconds);

        protected virtual void Dispose(bool disposing)
        {
            if (IsDisposed) return;

            DisposeCore(disposing);
            IsDisposed = true;
        }

        protected abstract void DisposeCore(bool disposing);

        protected void CheckDisposed()
        {
            if (IsDisposed) throw new ObjectDisposedException(GetType().Name);
        }

        protected internal static string WriteTempAudioFile(byte[] data, string extension = "")
        {
            using var md5 = MD5.Create();
            var md5Data = md5.ComputeHash(data);

            var sb = new StringBuilder(md5Data.Length * 2);
            foreach (var b in md5Data) sb.Append(b.ToString("x2"));

            var tempDirectory = Path.Combine(Application.persistentDataPath, "Temp");
            if (!Directory.Exists(tempDirectory))
                Directory.CreateDirectory(tempDirectory);

            var tempFilePath = Path.Combine(tempDirectory, sb + extension);
            if (!File.Exists(tempFilePath))
                File.WriteAllBytes(tempFilePath, data);

            return tempFilePath;
        }

        ~AudioHandlerBase()
        {
            Dispose(false);
        }
    }
}