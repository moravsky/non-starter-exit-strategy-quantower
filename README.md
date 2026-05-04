# NonStarterExitStrategy

![Platform](https://img.shields.io/badge/Platform-Quantower-blue)
![.NET Runtime](https://img.shields.io/badge/.NET%20Runtime-8.0-512BD4)

Focus on your entries and stops. Let NonStarterExitStrategy cut losing trades that aren't recovering.

A Quantower strategy that adds layered exits to underwater positions -- giving them two chances to exit cleanly before the original protective stop fires.

---

## Features

- **Passive limit exit** -- After a configurable delay, checks if the trade is underwater. If so, places a limit at entry +/- N ticks on the closing side. Gives the market a chance to retrace to entry.
- **Forced market exit** -- After a longer delay, checks again. If still underwater, cancels the limit and sends a market order to flatten. Cuts a runaway loser before the original stop is hit.
- **Stage-level disable** -- Set any delay to 0 to disable that stage entirely. Run limit-only, market-only, or both.
- **Order isolation** -- Only manages its own orders. Never modifies, cancels, or interferes with protective stops, other strategies, or manual orders.
- **Timer reset on adds** -- If you add to the position, both timers reset to the new entry. No stale checks fire on outdated state.

---

## Requirements

**To run:**
- [Quantower](https://www.quantower.com/) v1.145.17+ with an active connection (any futures broker)
- Windows 10+ x64, or macOS via UTM (ARM Windows x64 emulation)
- .NET 8 x64 Runtime (bundled with Quantower)

**To build from source:**
- .NET 8 x64 SDK

---

## Installation

**Option 1: Installer (recommended)**

Download `NonStarterExitStrategy-Setup-x.x.x.exe` from [Releases](https://github.com/moravsky/non-starter-exit-strategy/releases).
Run the installer -- it auto-detects your Quantower installation path.
Restart Quantower.

*Note: Windows Defender SmartScreen may flag the installer as an unrecognized app since it is unsigned. Click "More info" and then "Run anyway" to proceed.*

**Option 2: Manual Install (ZIP)**

1. Download `NonStarterExitStrategy-x.x.x.zip` from Releases.
2. Right-click the downloaded `.zip` -> **Properties** -> check the **Unblock** box -> click **OK**.
3. Extract the contents into `C:\Quantower\Settings\Scripts\Strategies\NonStarterExitStrategy`.
4. Restart Quantower.

**Option 3: Build from source**

```shell
git clone https://github.com/moravsky/non-starter-exit-strategy.git
cd non-starter-exit-strategy
.\deploy.ps1 -Config Release
```

---

## Quick Start

1. Open Quantower and connect to your broker.
2. Go to **Strategies Manager** -> find **NonStarterExitStrategy** -> click **Run**.
3. In the settings panel, configure:
   - **Account** -- select your trading account
   - **LimitExitCheckDelaySeconds** -- seconds before the limit check (0 = disabled)
   - **LimitExitOffset** -- ticks above/below entry for the limit price
   - **MarketExitCheckDelaySeconds** -- seconds before the market check (0 = disabled)
4. Place your entries normally. The strategy monitors fills and acts on underwater positions automatically.

---

## Settings Reference

| Setting | Default | Description |
|---|---|---|
| Account | (auto) | Target trading account |
| LimitExitCheckDelaySeconds | 30 | Seconds after entry fill before limit check. SENSITIVE -- 30s is sharply optimal. 0 = disabled. |
| LimitExitOffset | 1 | Ticks above entry (long) or below entry (short) for limit price. Robust -- 1 to 8 ticks all perform similarly. |
| MarketExitCheckDelaySeconds | 180 | Seconds after entry fill before market check. Robust -- 90s to 240s all perform similarly. 0 = disabled. |
| Logging Level | Info | Controls verbosity of strategy log output (Error, Info, Verbose). |

---

## How It Works

### Timer start

When an entry order is fully filled (or partial-filled then cancelled with non-zero qty), the strategy schedules both checks from that moment. Mid-flight partial fills do not start timers.

### Limit-exit check

At +LimitExitCheckDelaySeconds:
- Position closed? Do nothing.
- In profit? Do nothing.
- Underwater? Place a limit on the closing side at entry +/- (offset x tick size).

### Market-exit check

At +MarketExitCheckDelaySeconds:
- Cancel any outstanding limit-exit order.
- Position closed? Do nothing.
- In profit? Do nothing.
- Underwater? Send a market order to flatten.

### Position flat

When position quantity returns to zero, cancel any outstanding strategy orders and reset all state.

---

## Valid Configurations

| Limit delay | Market delay | Behavior |
|---|---|---|
| > 0 | > 0 (and > limit) | Both stages enabled (typical) |
| > 0 | 0 | Limit-exit only |
| 0 | > 0 | Market-exit only |
| 0 | 0 | Strategy dormant |

If both delays > 0 but market <= limit, strategy logs a misconfiguration error and does not start.

---

## Development

**Build:**
```
dotnet build NonStarterExitStrategy/NonStarterExitStrategy.csproj -c Release
```

**Test:**
```
dotnet test NonStarterExitStrategy.Test/NonStarterExitStrategy.Test.csproj
```

**Deploy:**
```powershell
./deploy.ps1 -Target Dev   # QuantowerDev
./deploy.ps1 -Target Prod  # Quantower
```

---

## Author

**Petr Moravsky** ([petr@structuredtrading.co](mailto:petr@structuredtrading.co))

If NonStarterExitStrategy saved you from a blown stop or served as a reference for your own development -- [star the repo](https://github.com/moravsky/non-starter-exit-strategy) and [leave a tip](https://ko-fi.com/moravsky).
