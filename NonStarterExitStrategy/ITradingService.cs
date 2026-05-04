using TradingPlatform.BusinessLayer;

namespace NonStarterExitStrategy
{
    public record PositionInfo(Side Side, double Quantity, double AvgEntryPrice);

    public interface ITradingService
    {
        PositionInfo GetPosition(string symbolId);
        double GetLast(string symbolId);
        double GetTickSize(string symbolId);
        string PlaceLimitOrder(string symbolId, Side closingSide, double qty, double price);
        void PlaceMarketOrder(string symbolId, Side closingSide, double qty);
        void CancelOrder(string orderId);
    }
}
