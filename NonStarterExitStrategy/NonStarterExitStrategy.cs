using TradingPlatform.BusinessLayer;

namespace NonStarterExitStrategy
{
    public partial class NonStarterExitStrategy : Strategy
    {
        public NonStarterExitStrategy()
        {
            this.Name = "NonStarterExitStrategy";
            this.Description = "Adds layered exits to losing trades that are not recovering.";
        }

        protected override void OnRun()
        {
        }

        protected override void OnStop()
        {
        }

        protected override void OnRemove()
        {
        }
    }
}
