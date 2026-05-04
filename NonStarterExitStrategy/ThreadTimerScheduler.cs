using System;
using System.Threading;

namespace NonStarterExitStrategy
{
    public class ThreadTimerScheduler : ITimerScheduler
    {
        private readonly Action<Exception> _onError;

        public ThreadTimerScheduler(Action<Exception> onError)
        {
            _onError = onError;
        }

        public IDisposable Schedule(int delayMs, Action callback)
        {
            return new Timer(_ =>
            {
                try { callback(); }
                catch (Exception ex) { _onError(ex); }
            }, null, delayMs, Timeout.Infinite);
        }
    }
}
