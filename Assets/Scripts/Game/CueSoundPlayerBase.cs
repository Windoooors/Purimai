using System;

namespace Game
{
    public abstract class CueSoundPlayerBase : IDisposable
    {
        protected bool IsDisposed { get; private set; }

        public static CueSoundPlayerBase Create()
        {
            return new UnityAudioCueSoundPlayer();
        }

        public abstract void Initialize(int[] timeTableInMilliSeconds);
        public abstract void Play(int delayInMilliSeconds);
        public abstract void Pause();

        public void Dispose()
        {
            if (IsDisposed) return;

            DisposeCore();
            IsDisposed = true;
            GC.SuppressFinalize(this);
        }

        protected abstract void DisposeCore();

        protected void CheckDisposed()
        {
            if (IsDisposed) throw new ObjectDisposedException(GetType().Name);
        }
    }
}
