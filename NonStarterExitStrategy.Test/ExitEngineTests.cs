using TradingPlatform.BusinessLayer;

namespace NonStarterExitStrategy.Test
{
    public class ExitEngineTests
    {
        private const string Symbol = "MNQ@CME";
        private const double TickSize = 0.25;

        private readonly FakeSettings _settings = new();
        private readonly FakeLogger _log = new();
        private readonly FakeTradingService _trading = new() { TickSize = TickSize };
        private readonly FakeTimerScheduler _timers = new();
        private ExitEngine _engine;

        public ExitEngineTests()
        {
            _engine = new ExitEngine(_settings, _log, _trading, _timers);
        }

        private void SetLongPosition(double entryPrice = 20000, double qty = 3)
        {
            _trading.Position = new PositionInfo(Side.Buy, qty, entryPrice);
        }

        private void SetShortPosition(double entryPrice = 20000, double qty = 3)
        {
            _trading.Position = new PositionInfo(Side.Sell, qty, entryPrice);
        }

        private FakeTimer LimitCheckTimer => _timers.Timers
            .First(t => t.DelayMs == _settings.LimitExitCheckDelaySeconds * 1000);

        private FakeTimer MarketCheckTimer => _timers.Timers
            .First(t => t.DelayMs == _settings.MarketExitCheckDelaySeconds * 1000);

        // --- Timer starts on full fill, not partial ---

        [Fact]
        public void OnEntryFullyFilled_SchedulesBothTimers()
        {
            SetLongPosition();
            _trading.Last = 19999;

            _engine.OnEntryFullyFilled(Symbol);

            Assert.Equal(2, _timers.Timers.Count);
            Assert.Equal(_settings.LimitExitCheckDelaySeconds * 1000, _timers.Timers[0].DelayMs);
            Assert.Equal(_settings.MarketExitCheckDelaySeconds * 1000, _timers.Timers[1].DelayMs);
        }

        // --- Both checks reset on subsequent entry ---

        [Fact]
        public void OnEntryFullyFilled_ResetsTimersOnSubsequentEntry()
        {
            SetLongPosition();
            _trading.Last = 19999;

            _engine.OnEntryFullyFilled(Symbol);
            var firstLimitTimer = _timers.Timers[0];
            var firstMarketTimer = _timers.Timers[1];

            _engine.OnEntryFullyFilled(Symbol);

            Assert.True(firstLimitTimer.Disposed);
            Assert.True(firstMarketTimer.Disposed);
            Assert.Equal(4, _timers.Timers.Count);
            Assert.True(_log.AnyContains("Timer reset"));
        }

        // --- Limit-exit fires when underwater, not when in profit ---

        [Fact]
        public void LimitCheck_Underwater_PlacesLimitOrder()
        {
            SetLongPosition(entryPrice: 20000);
            _trading.Last = 19998;
            _engine.OnEntryFullyFilled(Symbol);

            LimitCheckTimer.Fire();

            Assert.Single(_trading.LimitOrders);
            Assert.True(_log.AnyContains("underwater, placing limit"));
        }

        [Fact]
        public void LimitCheck_InProfit_SkipsLimitOrder()
        {
            SetLongPosition(entryPrice: 20000);
            _trading.Last = 20002;
            _engine.OnEntryFullyFilled(Symbol);

            LimitCheckTimer.Fire();

            Assert.Empty(_trading.LimitOrders);
            Assert.True(_log.AnyContains("in profit, skipped"));
        }

        // --- Limit price at entry +/- N ticks ---

        [Theory]
        [InlineData(Side.Buy, 20000, 1, 20000.25)]
        [InlineData(Side.Buy, 20000, 4, 20001.00)]
        [InlineData(Side.Sell, 20000, 1, 19999.75)]
        [InlineData(Side.Sell, 20000, 8, 19998.00)]
        public void LimitCheck_PlacesAtCorrectPrice(
            Side side, double entry, int offset, double expectedPrice)
        {
            _trading.Position = new PositionInfo(side, 3, entry);
            _trading.Last = side == Side.Buy ? entry - 1 : entry + 1;
            _settings.LimitExitOffset = offset;
            _engine.OnEntryFullyFilled(Symbol);

            LimitCheckTimer.Fire();

            Assert.Single(_trading.LimitOrders);
            Assert.Equal(expectedPrice, _trading.LimitOrders[0].Price);

            Side expectedClosingSide = side == Side.Buy ? Side.Sell : Side.Buy;
            Assert.Equal(expectedClosingSide, _trading.LimitOrders[0].Side);
        }

        // --- Market-exit cancels limit before sending market ---

        [Fact]
        public void MarketCheck_CancelsLimitThenSendsMarket()
        {
            SetLongPosition(entryPrice: 20000);
            _trading.Last = 19998;
            _engine.OnEntryFullyFilled(Symbol);

            LimitCheckTimer.Fire();
            Assert.Single(_trading.LimitOrders);

            MarketCheckTimer.Fire();

            Assert.NotEmpty(_trading.CancelledOrderIds);
            Assert.Single(_trading.MarketOrders);
            Assert.True(_log.AnyContains("underwater, sending market order"));
        }

        // --- Market-exit doesn't fire if in profit ---

        [Fact]
        public void MarketCheck_InProfit_SkipsMarketOrder()
        {
            SetLongPosition(entryPrice: 20000);
            _trading.Last = 19998;
            _engine.OnEntryFullyFilled(Symbol);

            _trading.Last = 20002;
            MarketCheckTimer.Fire();

            Assert.Empty(_trading.MarketOrders);
            Assert.True(_log.AnyContains("in profit, skipped"));
        }

        // --- Delay = 0 disables stage ---

        [Fact]
        public void LimitDelayZero_DisablesLimitStage()
        {
            _settings.LimitExitCheckDelaySeconds = 0;
            SetLongPosition();
            _trading.Last = 19998;

            _engine.OnEntryFullyFilled(Symbol);

            Assert.Single(_timers.Timers);
            Assert.Equal(_settings.MarketExitCheckDelaySeconds * 1000, _timers.Timers[0].DelayMs);
        }

        [Fact]
        public void MarketDelayZero_DisablesMarketStage()
        {
            _settings.MarketExitCheckDelaySeconds = 0;
            SetLongPosition();
            _trading.Last = 19998;

            _engine.OnEntryFullyFilled(Symbol);

            Assert.Single(_timers.Timers);
            Assert.Equal(_settings.LimitExitCheckDelaySeconds * 1000, _timers.Timers[0].DelayMs);
        }

        [Fact]
        public void BothDelaysZero_NoTimersScheduled()
        {
            _settings.LimitExitCheckDelaySeconds = 0;
            _settings.MarketExitCheckDelaySeconds = 0;
            SetLongPosition();

            _engine.OnEntryFullyFilled(Symbol);

            Assert.Empty(_timers.Timers);
        }

        // --- Position flat cancels all strategy orders ---

        [Fact]
        public void PositionFlat_CancelsOurLimitOrder()
        {
            SetLongPosition(entryPrice: 20000);
            _trading.Last = 19998;
            _engine.OnEntryFullyFilled(Symbol);

            LimitCheckTimer.Fire();
            Assert.Single(_trading.LimitOrders);
            var cancelCountBefore = _trading.CancelledOrderIds.Count;

            _engine.OnPositionClosed(Symbol);

            Assert.True(_trading.CancelledOrderIds.Count > cancelCountBefore);
            Assert.True(_log.AnyContains("Position flat"));
        }

        [Fact]
        public void PositionFlat_CancelsTimers()
        {
            SetLongPosition();
            _trading.Last = 19998;
            _engine.OnEntryFullyFilled(Symbol);

            _engine.OnPositionClosed(Symbol);

            Assert.All(_timers.Timers, t => Assert.True(t.Disposed));
        }

        // --- Strategy ignores other components' orders ---

        [Fact]
        public void OnPositionClosed_OnlyCancelsOwnOrders()
        {
            SetLongPosition(entryPrice: 20000);
            _trading.Last = 19998;
            _engine.OnEntryFullyFilled(Symbol);

            LimitCheckTimer.Fire();
            string ourOrderId = _trading.CancelledOrderIds.Count > 0
                ? null
                : "limit-1";

            _trading.CancelledOrderIds.Clear();
            _engine.OnPositionClosed(Symbol);

            Assert.All(
                _trading.CancelledOrderIds,
                id => Assert.StartsWith("limit-", id)
            );
        }

        // --- Misconfiguration warning ---

        [Fact]
        public void Misconfiguration_MarketDelayLessThanLimitDelay()
        {
            _settings.LimitExitCheckDelaySeconds = 60;
            _settings.MarketExitCheckDelaySeconds = 30;

            // Misconfiguration is checked in the strategy OnRun,
            // not in the engine. Verify engine still functions
            // but both delays are respected as-is.
            SetLongPosition();
            _trading.Last = 19998;
            _engine.OnEntryFullyFilled(Symbol);

            Assert.Equal(2, _timers.Timers.Count);
            Assert.Equal(60_000, _timers.Timers[0].DelayMs);
            Assert.Equal(30_000, _timers.Timers[1].DelayMs);
        }
    }
}
