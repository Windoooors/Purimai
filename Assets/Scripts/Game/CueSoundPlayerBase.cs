using System;
using Game.Theming;

namespace Game
{
    public abstract class CueSoundPlayerBase : IDisposable
    {
        protected bool IsDisposed { get; private set; }

        public void Dispose()
        {
            if (IsDisposed) return;

            DisposeCore();
            IsDisposed = true;
            GC.SuppressFinalize(this);
        }

        public static CueSoundPlayerBase Create()
        {
#if UNITY_OPENHARMONY
            return new UnityAudioCueSoundPlayer();
#else
            return new BassCueSoundPlayer();
#endif
        }

        public abstract void Initialize(int[] timeTableInMilliSeconds, string soundKey = SkinKeys.SfxCue);
        public abstract void Play(int delayInMilliSeconds);
        public abstract void Pause();

        protected abstract void DisposeCore();

        protected void CheckDisposed()
        {
            if (IsDisposed) throw new ObjectDisposedException(GetType().Name);
        }
    }
}