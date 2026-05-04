using TradingPlatform.BusinessLayer;

namespace NonStarterExitStrategy.Test
{
    public class FakeSettings : INonStarterSettings
    {
        public int LimitExitCheckDelaySeconds { get; set; } = 30;
        public int LimitExitOffset { get; set; } = 1;
        public int MarketExitCheckDelaySeconds { get; set; } = 180;
        public LoggingLevel LoggingLevel { get; set; } = LoggingLevel.Verbose;
    }

    public class FakeLogger : IStrategyLogger
    {
        public List<string> Messages { get; } = [];

        public void LogError(string message) => Messages.Add("[ERROR] " + message);
        public void LogInfo(string message) => Messages.Add("[INFO] " + message);
        public void LogVerbose(string message) => Messages.Add("[VERBOSE] " + message);

        public bool AnyContains(string substring) =>
            Messages.Any(m => m.Contains(substring));
    }

    public class FakeTimer : IDisposable
    {
        public int DelayMs { get; }
        public Action Callback { get; }
        public bool Disposed { get; private set; }

        public FakeTimer(int delayMs, Action callback)
        {
            DelayMs = delayMs;
            Callback = callback;
        }

        public void Fire()
        {
            if (!Disposed)
                Callback();
        }

        public void Dispose() => Disposed = true;
    }

    public class FakeTimerScheduler : ITimerScheduler
    {
        public List<FakeTimer> Timers { get; } = [];

        public IDisposable Schedule(int delayMs, Action callback)
        {
            var timer = new FakeTimer(delayMs, callback);
            Timers.Add(timer);
            return timer;
        }
    }

    public record LimitOrderRecord(string SymbolId, Side Side, double Qty, double Price);
    public record MarketOrderRecord(string SymbolId, Side Side, double Qty);

    public class FakeTradingService : ITradingService
    {
        public PositionInfo? Position { get; set; }
        public double Last { get; set; }
        public double TickSize { get; set; } = 0.25;

        public List<LimitOrderRecord> LimitOrders { get; } = [];
        public List<MarketOrderRecord> MarketOrders { get; } = [];
        public List<string> CancelledOrderIds { get; } = [];

        private int _nextOrderId;

        public PositionInfo? GetPosition(string symbolId) => Position;
        public double GetLast(string symbolId) => Last;
        public double GetTickSize(string symbolId) => TickSize;

        public string PlaceLimitOrder(string symbolId, Side closingSide, double qty, double price)
        {
            LimitOrders.Add(new LimitOrderRecord(symbolId, closingSide, qty, price));
            return "limit-" + (++_nextOrderId);
        }

        public void PlaceMarketOrder(string symbolId, Side closingSide, double qty)
        {
            MarketOrders.Add(new MarketOrderRecord(symbolId, closingSide, qty));
        }

        public void CancelOrder(string orderId)
        {
            CancelledOrderIds.Add(orderId);
        }
    }
}
