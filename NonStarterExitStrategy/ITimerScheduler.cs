using System;

namespace NonStarterExitStrategy
{
    public interface ITimerScheduler
    {
        IDisposable Schedule(int delayMs, Action callback);
    }
}
