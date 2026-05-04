using System;

namespace NonStarterExitStrategy
{
    internal class PositionState
    {
        public IDisposable LimitCheckTimer { get; set; }
        public IDisposable MarketCheckTimer { get; set; }
        public string LimitOrderId { get; set; }

        public void CancelTimers()
        {
            LimitCheckTimer?.Dispose();
            LimitCheckTimer = null;
            MarketCheckTimer?.Dispose();
            MarketCheckTimer = null;
        }
    }
}
