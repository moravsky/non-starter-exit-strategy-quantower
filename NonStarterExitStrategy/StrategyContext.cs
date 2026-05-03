namespace NonStarterExitStrategy
{
    public enum LoggingLevel
    {
        Error,
        Info,
        Verbose,
    }

    public interface IStrategyLogger
    {
        void LogError(string message);
        void LogInfo(string message);
        void LogVerbose(string message);
    }

    public interface INonStarterSettings
    {
        int LimitExitCheckDelaySeconds { get; }
        int LimitExitOffset { get; }
        int MarketExitCheckDelaySeconds { get; }
        LoggingLevel LoggingLevel { get; }
    }
}
