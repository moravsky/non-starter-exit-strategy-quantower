using TradingPlatform.BusinessLayer;

namespace NonStarterExitStrategy
{
    public partial class NonStarterExitStrategy : Strategy, IStrategyLogger
    {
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
        }

        protected override void OnStop()
        {
        }

        protected override void OnRemove()
        {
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
