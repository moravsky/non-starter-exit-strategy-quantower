using System;
using System.Collections.Concurrent;
using TradingPlatform.BusinessLayer;

namespace NonStarterExitStrategy
{
    public class ExitEngine : IDisposable
    {
        private readonly INonStarterSettings _settings;
        private readonly IStrategyLogger _log;
        private readonly ITradingService _tradingService;
        private readonly ITimerScheduler _timers;
        private readonly ConcurrentDictionary<string, PositionState> _poistionStates = new();
        private bool _disposed;

        public ExitEngine(
            INonStarterSettings settings,
            IStrategyLogger log,
            ITradingService tradingService,
            ITimerScheduler timers
        )
        {
            _settings = settings;
            _log = log;
            _tradingService = tradingService;
            _timers = timers;
        }

        public void OnEntryFullyFilled(string symbolId)
        {
            if (_disposed)
                return;

            if (_settings.LimitExitCheckDelaySeconds == 0
                && _settings.MarketExitCheckDelaySeconds == 0)
                return;

            var position = _tradingService.GetPosition(symbolId);
            if (position == null)
            {
                _log.LogVerbose(
                    "No position found for " + symbolId + " after entry fill"
                );
                return;
            }

            bool isAddToPosition = _poistionStates.ContainsKey(symbolId);
            var state = _poistionStates.GetOrAdd(symbolId, _ => new PositionState());

            lock (state)
            {
                state.CancelTimers();

                if (state.LimitOrderId != null)
                {
                    _tradingService.CancelOrder(state.LimitOrderId);
                    state.LimitOrderId = null;
                }

                string limitInfo = "disabled";
                string marketInfo = "disabled";

                if (_settings.LimitExitCheckDelaySeconds > 0)
                {
                    state.LimitCheckTimer = _timers.Schedule(
                        _settings.LimitExitCheckDelaySeconds * 1000,
                        () => CheckLimitExit(symbolId)
                    );
                    limitInfo = "+" + _settings.LimitExitCheckDelaySeconds + "s";
                }

                if (_settings.MarketExitCheckDelaySeconds > 0)
                {
                    state.MarketCheckTimer = _timers.Schedule(
                        _settings.MarketExitCheckDelaySeconds * 1000,
                        () => CheckMarketExit(symbolId)
                    );
                    marketInfo = "+" + _settings.MarketExitCheckDelaySeconds + "s";
                }

                if (isAddToPosition)
                {
                    _log.LogInfo(
                        "Timer reset for " + symbolId
                        + " due to additional entry fill"
                    );
                }

                _log.LogInfo(
                    "Entry resolved for " + symbolId
                    + ", side=" + position.Side
                    + ", qty=" + position.Quantity
                    + ", avg_entry=" + position.AvgEntryPrice
                    + ". Limit check at " + limitInfo
                    + ", market check at " + marketInfo + "."
                );
            }
        }

        private PositionInfo EvaluatePosition(
            string symbolId,
            string checkName,
            PositionState state
        )
        {
            var position = _tradingService.GetPosition(symbolId);
            if (position == null)
            {
                _log.LogVerbose(
                    checkName + " for " + symbolId + ": position closed, skipped"
                );
                CleanupSymbol(symbolId);
                return null;
            }

            double lastPrice = _tradingService.GetLast(symbolId);
            bool isLong = position.Side == Side.Buy;

            if ((isLong && lastPrice > position.AvgEntryPrice)
                || (!isLong && lastPrice < position.AvgEntryPrice))
            {
                _log.LogVerbose(
                    checkName + " for " + symbolId + ": in profit, skipped"
                );
                return null;
            }

            return position;
        }

        private void CheckLimitExit(string symbolId)
        {
            if (_disposed)
                return;
            if (!_poistionStates.TryGetValue(symbolId, out var state))
                return;

            lock (state)
            {
                var position = EvaluatePosition(symbolId, "Limit check", state);
                if (position == null)
                    return;

                double tickSize = _tradingService.GetTickSize(symbolId);
                bool isLong = position.Side == Side.Buy;
                double limitPrice = isLong
                    ? position.AvgEntryPrice + _settings.LimitExitOffset * tickSize
                    : position.AvgEntryPrice - _settings.LimitExitOffset * tickSize;
                Side closingSide = isLong ? Side.Sell : Side.Buy;

                _log.LogInfo(
                    "Limit check for " + symbolId
                    + ": underwater, placing limit at " + limitPrice
                );

                state.LimitOrderId = _tradingService.PlaceLimitOrder(
                    symbolId,
                    closingSide,
                    position.Quantity,
                    limitPrice
                );
            }
        }

        private void CheckMarketExit(string symbolId)
        {
            if (_disposed)
                return;
            if (!_poistionStates.TryGetValue(symbolId, out var state))
                return;

            lock (state)
            {
                if (state.LimitOrderId != null)
                {
                    _log.LogVerbose(
                        "Cancelling limit order " + state.LimitOrderId
                        + " for " + symbolId
                    );
                    _tradingService.CancelOrder(state.LimitOrderId);
                    state.LimitOrderId = null;
                }

                var position = EvaluatePosition(symbolId, "Market check", state);
                if (position == null)
                    return;

                Side closingSide = position.Side == Side.Buy ? Side.Sell : Side.Buy;

                _log.LogInfo(
                    "Market check for " + symbolId
                    + ": underwater, sending market order"
                );

                _tradingService.PlaceMarketOrder(
                    symbolId,
                    closingSide,
                    position.Quantity
                );
            }
        }

        public void OnPositionClosed(string symbolId)
        {
            if (!_poistionStates.ContainsKey(symbolId))
                return;

            _log.LogInfo(
                "Position flat for " + symbolId + ", resetting state"
            );
            CleanupSymbol(symbolId);
        }

        private void CleanupSymbol(string symbolId)
        {
            if (!_poistionStates.TryRemove(symbolId, out var state))
                return;

            state.CancelTimers();

            if (state.LimitOrderId != null)
            {
                _tradingService.CancelOrder(state.LimitOrderId);
                state.LimitOrderId = null;
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;

            foreach (var kvp in _poistionStates)
            {
                kvp.Value.CancelTimers();
            }
            _poistionStates.Clear();

            GC.SuppressFinalize(this);
        }
    }
}
