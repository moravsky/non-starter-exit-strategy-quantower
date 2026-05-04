using System;
using System.Linq;
using TradingPlatform.BusinessLayer;

namespace NonStarterExitStrategy
{
    public partial class NonStarterExitStrategy : Strategy, IStrategyLogger
    {
        private ExitEngine _engine;

        public NonStarterExitStrategy()
        {
            this.Name = "NonStarterExitStrategy";
            this.Description = "Adds layered exits to losing trades that are not recovering.";
        }

        protected override void OnCreated()
        {
            base.OnCreated();
            InitializeSettings();
        }

        protected override void OnRun()
        {
            if (CurrentAccount == null)
            {
                LogError("No target account configured - strategy cannot run");
                return;
            }

            if (LimitExitCheckDelaySeconds > 0
                && MarketExitCheckDelaySeconds > 0
                && MarketExitCheckDelaySeconds <= LimitExitCheckDelaySeconds)
            {
                LogError(
                    "Misconfiguration: market delay ("
                    + MarketExitCheckDelaySeconds
                    + "s) <= limit delay ("
                    + LimitExitCheckDelaySeconds
                    + "s). Strategy will run but order conflict is likely."
                );
                return;
            }

            var tradingService = new QuantowerTradingService(CurrentAccount);
            var timers = new ThreadTimerScheduler(ex => LogError("Timer callback failed: " + ex.Message));
            _engine = new ExitEngine(this, this, tradingService, timers);

            Core.OrdersHistoryAdded += OnCoreOrdersHistoryAdded;
            Core.PositionRemoved += OnCorePositionRemoved;

            LogInfo("Strategy started on account " + CurrentAccount.Id);
        }

        protected override void OnStop()
        {
            Core.OrdersHistoryAdded -= OnCoreOrdersHistoryAdded;
            Core.PositionRemoved -= OnCorePositionRemoved;

            _engine?.Dispose();
            _engine = null;
        }

        protected override void OnRemove()
        {
        }

        private void OnCoreOrdersHistoryAdded(OrderHistory orderHistory)
        {
            try
            {
                if (_engine == null) return;
                if (orderHistory.Account?.Id != _accountId) return;
                if (orderHistory.FilledQuantity <= 0) return;

                var symbolId = orderHistory.Symbol?.Id;
                if (symbolId == null) return;

                var position = Core.Instance.Positions
                    .FirstOrDefault(p => p.Symbol?.Id == symbolId && p.Account?.Id == _accountId);

                if (position != null && position.Quantity > 0 && orderHistory.Side == position.Side)
                    _engine.OnEntryFullyFilled(symbolId);
            }
            catch (Exception ex)
            {
                LogError("OrdersHistoryAdded handler failed: " + ex.Message);
            }
        }

        private void OnCorePositionRemoved(Position position)
        {
            try
            {
                if (_engine == null) return;
                if (position.Account?.Id != _accountId) return;

                var symbolId = position.Symbol?.Id;
                if (symbolId == null) return;

                _engine.OnPositionClosed(symbolId);
            }
            catch (Exception ex)
            {
                LogError("PositionRemoved handler failed: " + ex.Message);
            }
        }

        public void LogError(string message) => Log(message, StrategyLoggingLevel.Error);

        public void LogInfo(string message)
        {
            if (LoggingLevel >= LoggingLevel.Info)
                Log(message);
        }

        public void LogVerbose(string message)
        {
            if (LoggingLevel >= LoggingLevel.Verbose)
                Log(message);
        }
    }
}
