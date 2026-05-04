using System;
using System.Linq;
using TradingPlatform.BusinessLayer;

namespace NonStarterExitStrategy
{
    public class QuantowerTradingService : ITradingService
    {
        private readonly Account _account;

        public QuantowerTradingService(Account account)
        {
            _account = account;
        }

        public PositionInfo? GetPosition(string symbolId)
        {
            var position = Core.Instance.Positions
                .FirstOrDefault(p => p.Symbol?.Id == symbolId && p.Account?.Id == _account.Id);
            if (position == null || position.Quantity <= 0)
                return null;
            return new PositionInfo(position.Side, position.Quantity, position.OpenPrice);
        }

        public double GetLast(string symbolId)
        {
            return FindSymbol(symbolId)?.Last ?? 0;
        }

        public double GetTickSize(string symbolId)
        {
            return FindSymbol(symbolId)?.TickSize ?? 0;
        }

        public string PlaceLimitOrder(string symbolId, Side closingSide, double qty, double price)
        {
            var symbol = FindSymbol(symbolId);
            if (symbol == null) return null;

            var result = Core.Instance.PlaceOrder(new PlaceOrderRequestParameters
            {
                Symbol = symbol,
                Account = _account,
                Side = closingSide,
                OrderTypeId = OrderType.Limit,
                Quantity = qty,
                Price = price,
                TimeInForce = TimeInForce.GTC,
            });

            if (result.Status != TradingOperationResultStatus.Success)
                return null;

            return Core.Instance.Orders
                .FirstOrDefault(o => o.Symbol?.Id == symbolId
                    && o.Account?.Id == _account.Id
                    && o.Side == closingSide
                    && o.OrderTypeId == OrderType.Limit
                    && Math.Abs(o.Price - price) < 0.0001)
                ?.Id;
        }

        public void PlaceMarketOrder(string symbolId, Side closingSide, double qty)
        {
            var symbol = FindSymbol(symbolId);
            if (symbol == null) return;

            Core.Instance.PlaceOrder(new PlaceOrderRequestParameters
            {
                Symbol = symbol,
                Account = _account,
                Side = closingSide,
                OrderTypeId = OrderType.Market,
                Quantity = qty,
            });
        }

        public void CancelOrder(string orderId)
        {
            Core.Instance.Orders.FirstOrDefault(o => o.Id == orderId)?.Cancel();
        }

        private Symbol FindSymbol(string symbolId)
        {
            return Core.Instance.Positions
                       .FirstOrDefault(p => p.Symbol?.Id == symbolId)?.Symbol
                   ?? Core.Instance.Orders
                       .FirstOrDefault(o => o.Symbol?.Id == symbolId)?.Symbol;
        }
    }
}
