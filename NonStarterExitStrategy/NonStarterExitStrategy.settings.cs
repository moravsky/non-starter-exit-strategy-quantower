using System.Collections.Generic;
using System.Linq;
using TradingPlatform.BusinessLayer;

namespace NonStarterExitStrategy
{
    public partial class NonStarterExitStrategy : INonStarterSettings
    {
        public int LimitExitCheckDelaySeconds { get; set; } = 30;
        public int LimitExitOffset { get; set; } = 1;
        public int MarketExitCheckDelaySeconds { get; set; } = 180;
        public LoggingLevel LoggingLevel { get; set; } = LoggingLevel.Info;

        private string _accountId = Core.Accounts.FirstOrDefault()?.Id;
        private readonly List<SettingItem> _additionalSettings = [];
        private object _loggingLevelSetting;
        private object _accountSetting;

        public Account CurrentAccount
        {
            get => Core.Accounts.FirstOrDefault(a => a.Id == _accountId, field);
            set
            {
                if (value == null)
                {
                    field = null;
                    return;
                }
                _accountId = value.Id;
                field = value;
            }
        }

        public override IList<SettingItem> Settings
        {
            get
            {
                var result = base.Settings;
                result.AddRange(_additionalSettings);
                return result;
            }
        }

        private void InitializeSettings()
        {
            InitializeViewSettings();
            InitializeExitTimingGroup();
        }

        private void InitializeViewSettings()
        {
            var loggingLevelVariants = new List<SelectItem>
            {
                new("Error", LoggingLevel.Error),
                new("Info", LoggingLevel.Info),
                new("Verbose", LoggingLevel.Verbose),
            };

            var loggingLevelSetting = new SettingItemSelectorLocalized(
                "Logging Level",
                loggingLevelVariants.First(v => (LoggingLevel)v.Value == LoggingLevel),
                loggingLevelVariants
            )
            {
                Description = "Controls the verbosity of strategy log output.",
            };
            loggingLevelSetting.PropertyChanged += (_, _) =>
            {
                if (loggingLevelSetting.Value is SelectItem si)
                    this.LoggingLevel = (LoggingLevel)si.Value;
            };
            _loggingLevelSetting = loggingLevelSetting;

            var accountSetting = new SettingItemAccount("Account", this.CurrentAccount);
            accountSetting.PropertyChanged += (_, _) =>
            {
                CurrentAccount = accountSetting.Value as Account;
            };
            _accountSetting = accountSetting;

            _additionalSettings.Add(
                new SettingItemGroup("View", [accountSetting, loggingLevelSetting])
            );
        }

        private void InitializeExitTimingGroup()
        {
            var limitDelaySetting = new SettingItemInteger(
                "LimitExitCheckDelaySeconds",
                this.LimitExitCheckDelaySeconds
            )
            {
                Minimum = 0,
                Increment = 1,
                Description =
                    "Seconds after the entry order fully resolves before checking "
                    + "the position for the limit-exit stage. "
                    + "Set to 0 to disable the limit-exit stage entirely. "
                    + "SENSITIVE -- 30s is sharply optimal; do not adjust without re-validation.",
            };
            limitDelaySetting.PropertyChanged += (_, _) =>
                this.LimitExitCheckDelaySeconds = (int)limitDelaySetting.Value;

            var limitOffsetSetting = new SettingItemInteger(
                "LimitExitOffset",
                this.LimitExitOffset
            )
            {
                Minimum = 0,
                Increment = 1,
                Description =
                    "Number of ticks above entry (long) or below entry (short) "
                    + "for the limit-exit price. "
                    + "Robust -- 1, 2, 4, and 8 ticks all perform similarly.",
            };
            limitOffsetSetting.PropertyChanged += (_, _) =>
                this.LimitExitOffset = (int)limitOffsetSetting.Value;

            var marketDelaySetting = new SettingItemInteger(
                "MarketExitCheckDelaySeconds",
                this.MarketExitCheckDelaySeconds
            )
            {
                Minimum = 0,
                Increment = 1,
                Description =
                    "Seconds after the entry order fully resolves before checking "
                    + "the position for the market-exit stage. "
                    + "Set to 0 to disable the market-exit stage entirely. "
                    + "Robust -- 90s to 240s all perform similarly.",
            };
            marketDelaySetting.PropertyChanged += (_, _) =>
                this.MarketExitCheckDelaySeconds = (int)marketDelaySetting.Value;

            _additionalSettings.Add(
                new SettingItemGroup(
                    "Exit Timing",
                    [limitDelaySetting, limitOffsetSetting, marketDelaySetting]
                )
            );
        }
    }
}
