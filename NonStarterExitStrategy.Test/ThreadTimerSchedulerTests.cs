namespace NonStarterExitStrategy.Test
{
    public class ThreadTimerSchedulerTests
    {
        [Fact]
        public async Task Schedule_FiresCallbackAfterDelay()
        {
            var fired = new ManualResetEventSlim();
            var scheduler = new ThreadTimerScheduler(_ => { });

            scheduler.Schedule(50, () => fired.Set());

            Assert.True(fired.Wait(2000));
        }

        [Fact]
        public async Task Schedule_DisposeBeforeFire_PreventsCallback()
        {
            bool called = false;
            var scheduler = new ThreadTimerScheduler(_ => { });

            var handle = scheduler.Schedule(200, () => called = true);
            handle.Dispose();

            await Task.Delay(400);
            Assert.False(called);
        }

        [Fact]
        public async Task Schedule_CallbackThrows_InvokesErrorHandler()
        {
            Exception captured = null;
            var errorHandled = new ManualResetEventSlim();
            var scheduler = new ThreadTimerScheduler(ex =>
            {
                captured = ex;
                errorHandled.Set();
            });

            scheduler.Schedule(50, () => throw new InvalidOperationException("test error"));

            Assert.True(errorHandled.Wait(2000));
            Assert.IsType<InvalidOperationException>(captured);
            Assert.Equal("test error", captured.Message);
        }
    }
}
