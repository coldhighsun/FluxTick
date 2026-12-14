# FluxTick Privacy Policy

Last updated: 14 December 2026

FluxTick is a free, open-source desktop application for tracking financial
market prices. It runs entirely on your own computer. The developer does not
operate a server for FluxTick, does not collect your data, and has no access
to anything the app stores or sends.

## Data stored on your device

FluxTick stores the following data locally, in `%APPDATA%\FluxTick` on
Windows and `~/.config/FluxTick` on Linux and macOS:

- **Settings** (`settings.json`): your watchlist (instruments and the data
  source chosen for each), groups, price alerts, display and behaviour
  options, and data-source options.
- **Holdings**: if you enter a holding cost, quantity and currency for an
  instrument, those values are stored in `settings.json` and used only to
  calculate profit and loss on your device. Holding quantities and costs are
  not sent to any data provider.
- **Price history**: binary files under the `history` subfolder, used to draw
  sparklines and charts.
- **Logs**: one file per day (split at 10 MB); only the newest 5 files are
  kept. Logs record operational events such as connection problems. API keys
  are never written to the logs.
- **Settings backups**: before each save, the previous settings file is kept
  as `settings.json.bak`. If a settings file is found damaged, it is set
  aside as `settings.json.bad` and restored from the backup.

Uninstalling FluxTick on Windows keeps this folder. Deleting the folder
deletes all of the above.

## API keys

Four optional data sources (Eulerpool, Twelve Data, Finnhub and Massive)
need an API key that you obtain from the provider yourself. These sources
are off by default. If you enter a key:

- The key is stored in `settings.json` (and therefore also in
  `settings.json.bak` / `settings.json.bad` while those copies exist), and
  nowhere else. It is never written to the logs and never placed in a URL.
- On **Windows**, the key is encrypted with the Windows Data Protection API
  (DPAPI) for your user account and stored as `protected:v1:…`. Only the
  same user on the same machine can decrypt it, and each key is bound to its
  own data source and option.
- On **macOS**, the key is encrypted with AES-256-GCM using a random 256-bit
  key kept in your login Keychain. If the Keychain cannot be used, the key
  is stored as plain text in a file readable only by your user (mode `600`),
  and the log says so.
- On **Linux**, there is no built-in protection yet, so the key is stored as
  plain text in a file readable and writable only by your user (mode `600`).
- A key stored as plain text by an older version is encrypted the first time
  the current version starts, but older copies of the settings file
  (`settings.json.bak` until the next settings change replaces it, and
  `settings.json.bad` until you delete it) may still contain it as plain
  text. Delete those files if this concerns you, and consider rotating the
  key with the provider.
- The key is sent only to the data provider it belongs to, as part of that
  provider's normal authentication, over an encrypted connection. It is not
  sent to the developer or to any other provider.
- DPAPI and the Keychain do not protect a key from other programs running as
  your user, and a key is present in memory while the app runs. Do not share
  `settings.json` or paste it into a bug report without removing keys first.

## Data sent to third-party providers

FluxTick has no backend of its own. To show prices, it connects directly
from your computer to the market-data providers you enable. Each provider
receives the symbols you ask it for (your watchlist instruments assigned to
that source, and any symbol you search for), your IP address, and — for the
four key-based sources above — your API key for that provider. Providers
may log these requests under their own privacy policies.

Built-in providers are: Binance, Yahoo Finance, Tencent Finance, Sina
Finance, Eastmoney, Eulerpool, Finnhub, Massive, Twelve Data, OKX,
Coinbase, Kraken, Bybit, Gate.io, Bitget, Crypto.com and KuCoin. Most are
off by default; you choose which ones are enabled in Settings → Sources.
The simulated source works entirely offline.

Exchange rates for the holdings total come from the Frankfurter service
(frankfurter.dev, ECB reference rates), refreshed hourly. That request
contains no personal data beyond your IP address.

## Update checks

On Windows, FluxTick checks for a newer stable release when it starts and
about once a day while it runs, by querying the project's GitHub releases.
GitHub receives your IP address and standard request metadata for that
request. No watchlist, holdings, settings or API keys are included. Update
checks can be turned off under Settings → About. On macOS, a downloaded
update is verified and you install it yourself; updates are never installed
silently.

## Telemetry and analytics

FluxTick contains no telemetry, analytics, advertising or crash-reporting
components. Nothing about your usage is collected or transmitted to the
developer.

## Deleting your data

Quit FluxTick and delete the data folder (`%APPDATA%\FluxTick` on Windows,
`~/.config/FluxTick` on Linux and macOS). That removes settings, holdings,
API keys, backups, price history and logs. To remove only API keys, clear
them in Settings → Sources, then also delete `settings.json.bak` and
`settings.json.bad` if present, since those copies may still hold older
values. Revoking a key with its provider invalidates it everywhere.

## Changes and contact

Changes to this policy will be published in this file in the FluxTick
repository, with the date above updated. Questions can be raised as an issue
at <https://github.com/coldhighsun/FluxTick/issues>.
