<div align="center">

<img src="src/FluxTick.App/Assets/fluxtick.png" alt="FluxTick icon" width="128">

# FluxTick

[![CI](https://github.com/coldhighsun/FluxTick/actions/workflows/ci.yml/badge.svg)](https://github.com/coldhighsun/FluxTick/actions/workflows/ci.yml)
[![Coverage](https://codecov.io/gh/coldhighsun/FluxTick/graph/badge.svg)](https://codecov.io/gh/coldhighsun/FluxTick)
[![Tests](https://img.shields.io/badge/tests-2331-brightgreen?logo=xunit)](tests)
[![Latest Release](https://img.shields.io/github/v/release/coldhighsun/FluxTick?sort=semver)](https://github.com/coldhighsun/FluxTick/releases/latest)
[![Latest Pre-release](https://img.shields.io/github/v/release/coldhighsun/FluxTick?include_prereleases&sort=semver&label=pre-release)](https://github.com/coldhighsun/FluxTick/releases)
[![Downloads](https://img.shields.io/github/downloads/coldhighsun/FluxTick/total)](https://github.com/coldhighsun/FluxTick/releases)
[![Open Issues](https://img.shields.io/github/issues/coldhighsun/FluxTick)](https://github.com/coldhighsun/FluxTick/issues)
[![Open PRs](https://img.shields.io/github/issues-pr/coldhighsun/FluxTick)](https://github.com/coldhighsun/FluxTick/pulls)
[![Last Commit](https://img.shields.io/github/last-commit/coldhighsun/FluxTick)](https://github.com/coldhighsun/FluxTick/commits/main)
[![GitHub Stars](https://img.shields.io/github/stars/coldhighsun/FluxTick?style=flat)](https://github.com/coldhighsun/FluxTick/stargazers)
[![License: MIT](https://img.shields.io/github/license/coldhighsun/FluxTick)](LICENSE)
[![.NET 11](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download)
[![Avalonia](https://img.shields.io/badge/UI-Avalonia-8B44AC)](https://avaloniaui.net/)
[![Platforms](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS-lightgrey)](#下載)

[English](README.md) | [简体中文](README.zh-CN.md) | 繁體中文

</div>

---

**每個市場，每一次跳動。**

一款輕量、開源的桌面小工具，讓你一眼掌握多個金融市場的行情。
即時數字、迷你走勢圖和置頂浮動視窗；股票、加密貨幣、外匯、指數與大宗商品並列顯示，資料來源由*你*自己選擇。

**[下載](#下載)**：[Windows](#windows) · [macOS](#macos) · [Linux](#linux)

<p align="center">
  <img src="docs/images/zh-TW/main-list.png" alt="FluxTick 自選清單（清單版面）" width="250" />
  <img src="docs/images/zh-TW/main-cards.png" alt="FluxTick 自選清單（卡片版面，深色主題）" width="300" />
</p>
<p align="center">
  <img src="docs/images/zh-TW/group-custom.png" alt="自訂群組" width="300" />
  <img src="docs/images/zh-TW/alerts.png" alt="FluxTick 價格警示" width="250" />
</p>

<p align="center">
  <img src="docs/images/zh-TW/list-sorted.png" alt="依日漲跌排序的清單" width="250" />
  <img src="docs/images/zh-TW/holdings.png" alt="持倉與損益" width="250" />
</p>
<p align="center">
  <img src="docs/images/zh-TW/chart-range.png" alt="大卡片上的一日走勢圖" width="420" />
  <img src="docs/images/zh-TW/settings-sources.png" alt="設定中的資料來源" width="250" />
</p>
<p align="center">
  <img src="docs/images/zh-TW/asset-focus.png" alt="單一商品全螢幕展示" width="640" />
</p>

> 截圖使用內建的模擬資料來源（`--demo`）。

## 下載

所有版本都在 [Releases](https://github.com/coldhighsun/FluxTick/releases) 頁面。

### Windows

使用 winget 安裝：

```powershell
winget install coldhighsun.FluxTick
```

或下載以下檔案之一：

| 檔案 | 說明 |
| --- | --- |
| `FluxTick-<版本>-win-x64-setup.exe` | 安裝程式（與 winget 使用的是同一個）。為目前使用者安裝，無需管理員權限；解除安裝時保留 `%APPDATA%\FluxTick` 中的設定。支援英文、簡體中文和繁體中文。 |
| `FluxTick-<版本>-win-x64-portable.zip` | 可攜版：只有一個 `FluxTick.exe`，解壓縮到任意位置即可執行。 |

> **請勿在同一台電腦上同時使用可攜版和安裝版。** 兩者共用 `%APPDATA%\FluxTick` 中的設定，並且各自註冊指向自己
> `FluxTick.exe` 的*開機自動啟動*項，會互相衝突（登入時可能啟動了錯誤的那一份，或啟動項被覆蓋）。內建更新功能
> 下載的是安裝程式，可攜版自動更新後也會變成安裝版。請二選一；切換前先解除安裝安裝版（或刪除可攜版資料夾）。

安裝程式和可攜版均未做程式碼簽署，首次執行時 Windows SmartScreen 可能會提示。

Windows 上，FluxTick 在啟動時以及執行期間約每天一次檢查新版本（僅檢查正式版，忽略預先發佈版），並提示下載、驗證並安裝新的安裝程式，完成後自動重新啟動。可在 設定 → 關於 中關閉。

### macOS

需要 Apple Silicon（M1 及更新）和 macOS 12 或更高版本，沒有 Intel 版本。

使用 Homebrew 安裝：

```bash
brew install --cask coldhighsun/tap/fluxtick
```

安裝後可直接打開，`brew upgrade` 即可升級到新的穩定版。

或下載 `FluxTick-<版本>-osx-arm64.dmg`。該版本僅做了 ad-hoc 簽署（沒有 Apple Developer ID 簽署，也未經公證），因此 macOS
的 Gatekeeper 會在首次啟動時攔截（提示「無法打開，因為無法驗證開發者」或「已損毀」），需要手動放行一次：

1. 打開 `.dmg`，把 `FluxTick.app` 拖到「應用程式」。
2. 從「應用程式」中打開 FluxTick，macOS 會拒絕並彈出提示。
3. 打開*系統設定 → 隱私權與安全性*，捲動到關於 FluxTick 的提示，點擊*仍要打開*並確認。（macOS 14 及更早版本也可以
   按右鍵點擊應用程式選擇*打開*；macOS 15 起已移除該方式。）

也可以在首次啟動前，在終端機中移除隔離屬性：

```bash
xattr -dr com.apple.quarantine /Applications/FluxTick.app
```

另見 [macOS 注意事項](#macos-注意事項)。

### Linux

下載 `FluxTick-<版本>-linux-x64.zip`（內含一個 `FluxTick` 可執行檔），解壓縮後執行：

```bash
unzip FluxTick-*-linux-x64.zip
./FluxTick
```

## 功能特色

- **多資產自選清單**：加密貨幣、股票與 ETF、指數、外匯和大宗商品集中在同一個清單中。
- **清單或卡片**：可把自選清單切換為卡片，視窗越寬，一列排得越多。卡片可依資產類型、資料來源分組，
  也可放進自己建立的群組；每個群組都能單獨摺疊 / 展開，卡片可拖曳排序，或拖到其他群組。
- **即時價格**：迷你走勢圖（依時間繪製，沒有報價的時段畫成虛線），顯示相對前收盤價 / 24 小時開盤價的漲跌幅，
  另有可選的價格數字滾動動畫（預設關閉）。
- **走勢圖時間跨度**：走勢圖預設顯示最近一小時，點擊標題列的*檢視*按鈕（兩個滑桿圖示）可切換為 1 天、5 天、1 個月、6 個月或 1 年，
  並顯示百分比座標軸、懸停提示和該跨度內的漲跌。不支援更長跨度的資料來源仍顯示最近一小時。
- **商品全螢幕展示**：在商品上按右鍵並選擇**全螢幕展示**，讓它獨佔整個螢幕：大字價格、漲跌幅、大圖走勢（附懸停提示，
  時間跨度跟隨你的選擇）、參考價、區間最低/最高價以及你的持倉。畫面隨每一次跳動即時更新；多螢幕時，
  每個商品可各佔一個螢幕。
- **清單排序**：清單版面可依日漲跌幅或持倉損益百分比排序，休市的列排在開市的列之後。
- **市場狀態**：行情列依交易所交易時間顯示盤前、盤後、午休和休市。
- **價格警示**：在資產上按右鍵並選擇**價格警示…**，價格漲到或跌到某個價位時收到提醒。
  警示觸發一次（勾選**重複**則每次重新成立都會觸發），彈出小通知並讓該卡片或列閃爍；視窗隱藏後警示照常運作。
- **持倉與損益**：在資產上按右鍵並選擇**持倉成本…**，填寫成本價、數量和幣別，列、卡片、懸停提示和系統匣彈窗就會顯示損益；
  總損益依你選擇的基準幣別（設定 → 一般）彙總。匯率來自免費的 [Frankfurter](https://frankfurter.dev) 服務
  （歐洲央行參考匯率），每小時更新一次。價格已過期或資料來源出錯的持倉不計入總額，總額後面會註明有幾項。
- **浮動小工具**：無邊框、半透明、始終置頂，可拖曳、可縮放、可鎖定位置，可貼邊自動隱藏，並可隱藏到系統匣。
- **資料來源由你決定**：在**設定**中啟用或停用資料來源、調整其選項，並為每類資產指定預設資料來源。
  還可以透過**更換資料來源…**把任意資產切換到其他資料來源。
- **如實呈現資料品質**：行情列會顯示 `Stale`（過期）、`Delayed`（報價延遲）、`Reconnecting`（重新連線中）或 `Source off`（資料來源已關閉），
  而不是悄悄顯示舊價格。持續收到資料但價格是更早之前成交的（超過過期閾值，預設一分鐘，且不超過 30 分鐘，例如延遲行情），即為延遲；
  超過閾值沒有收到資料，或收到的價格已是 30 分鐘前成交的（例如來源卡住、休市），即為過期。
  過期的價格不計入持倉總額（休市除外），延遲的價格仍會計入；資料來源過期、延遲或重新連線期間警示會等待。
- **介面語言**：簡體中文、繁體中文或英文，可在執行時切換；「自動」跟隨系統語言。
- **漲跌顏色**：綠漲紅跌或紅漲綠跌，依介面語言自動選擇（中文為紅漲綠跌）。
- **跨平台**：支援 Windows、Linux 和 macOS（基於 [Avalonia](https://avaloniaui.net/) 與 .NET 11 建置）。
- **易於擴充**：新增一個資料來源只需一個小型類別庫和一行註冊程式碼。
  參見 [docs/ADDING_A_PROVIDER.md](docs/ADDING_A_PROVIDER.md)（英文）。

## 內建資料來源

| 資料來源 | 涵蓋範圍 | 模式 | 說明 |
| --- | --- | --- | --- |
| **Binance** | 加密貨幣現貨交易對 | WebSocket 推送（約 1 秒） | 無需 API Key。如果無法連線 `binance.com`，請在設定中把端點改為 `wss://data-stream.binance.vision/ws` 和 `https://data-api.binance.vision`。 |
| **Yahoo Finance** | 股票、ETF、指數、外匯、期貨、加密貨幣 | WebSocket 推送 | 非官方 API，可能被限流或無通知變更。無需 API Key。**A 股和港股行情有 15 分鐘延遲**，因此會顯示為報價延遲；需要 A 股即時行情請使用新浪或騰訊。推送中斷期間改為輪詢圖表 API（預設 5 秒）。 |
| **Tencent Finance（騰訊財經）** | A 股、港股、美股、ETF、指數 | 輪詢（預設 5 秒） | 非官方 API，可能延遲或無通知變更。無需 API Key。支援依名稱、代碼或拼音搜尋。走勢圖歷史僅涵蓋 A 股和港股。預設關閉。 |
| **Sina Finance（新浪財經）** | A 股、ETF、指數、外匯、國際商品期貨 | WebSocket 推送 | 非官方 API，可能被限流、延遲或無通知變更。無需 API Key。代碼格式與騰訊相同（如 `sh600000`），但自選標的會固定在新增時的資料來源。可搜尋股票、主要指數和常用外匯、期貨；ETF 需直接輸入代碼，其他外匯（`fx_seurusd`）和期貨（`hf_GC`）輸入新浪的代碼。走勢圖歷史涵蓋 A 股、基金和外匯。預設關閉。 |
| **Eastmoney（東方財富）** | A 股、港股、美股、ETF、指數 | 事件流推送（每個品種一條連線） | 非官方介面，可能延遲或隨時變動。推送中斷期間由批量行情介面提供首個價格和備用行情（預設 5 秒）。無需 API Key。代碼寫作 `市場.代碼`（`1.600519`、`116.00700`、`105.AAPL`），可透過名稱、代碼或拼音搜尋自動填入。預設關閉。 |
| **Eulerpool** | 全球股票和 ETF（代碼帶交易所後綴，如 `AAPL`、`SAP.DE`） | WebSocket 推送 | 需要 API Key（在 eulerpool.com/developers 免費申請，詳見 [API Key](#api-key)）。免費 Key 只能收到延遲的 1 秒行情，即時成交需要付費方案。支援依名稱、代碼或 ISIN 搜尋。預設關閉。 |
| **Finnhub** | 美股和 ETF | WebSocket 推送 | 需要 API Key（在 finnhub.io 免費申請，詳見 [API Key](#api-key)）。免費 Key 每分鐘 60 次 REST 請求、可推送 50 個代碼；推送提供美股即時成交，REST 提供首個價格和備用行情。免費方案沒有走勢圖歷史，走勢圖由即時價格累積。支援依名稱或代碼搜尋。預設關閉。 |
| **Massive** | 美股和 ETF | 輪詢（預設 5 分鐘） | 需要 API Key（在 massive.com 免費申請，詳見 [API Key](#api-key)）。前身為 Polygon.io。免費方案沒有 WebSocket 和快照，因此應用程式輪詢延遲的 1 分鐘 K 線，每分鐘 5 次請求（每個代碼一到兩次，間隔 13 秒）：不是即時行情，適合少量代碼；付費方案才有推送。走勢圖歷史涵蓋最近一小時，以及一個月及更長區間。支援依名稱或代碼搜尋。預設關閉。 |
| **Twelve Data** | 全球股票、ETF 和指數 | WebSocket 推送 | 需要 API Key（在 twelvedata.com 免費申請，詳見 [API Key](#api-key)）。行情透過 WebSocket 推送；REST（免費 Key 每分鐘 8 點、每天 800 點，每個代碼耗 1 點）提供首個價格，並在推送中斷時作為備用。行情可能有延遲。支援依名稱或代碼搜尋。預設關閉。 |
| **OKX** | 加密貨幣現貨交易對 | WebSocket 推送 | 無需 API Key。預設關閉。 |
| **Coinbase** | 加密貨幣現貨交易對 | WebSocket 推送 | Coinbase Exchange。無需 API Key。預設關閉。 |
| **Kraken** | 加密貨幣現貨交易對 | WebSocket 推送 | 無需 API Key。預設關閉。 |
| **Bybit** | 加密貨幣現貨交易對 | WebSocket 推送 | 無需 API Key。部分地區無法連線。預設關閉。 |
| **Gate.io** | 加密貨幣現貨交易對 | WebSocket 推送 | 無需 API Key。預設關閉。 |
| **Bitget** | 加密貨幣現貨交易對 | WebSocket 推送 | 無需 API Key。部分地區無法連線。預設關閉。 |
| **Crypto.com** | 加密貨幣現貨交易對 | WebSocket 推送 | 無需 API Key。預設關閉。 |
| **KuCoin** | 加密貨幣現貨交易對 | WebSocket 推送 | 無需 API Key（每次連線自動取得臨時公開權杖）。預設關閉。 |
| **Simulated（模擬）** | 任意資產 | 本機隨機漫步 | 用於示範、截圖和離線開發。預設關閉。 |

預設關閉的資料來源請在**設定 → 資料來源**中啟用。要顯示其中的資產，可以在*新增資產*視窗中選擇它，
或在*資料來源*分頁中拖曳資料來源排序：支援某類資產的、已啟用的第一個資料來源就是該類資產的預設資料來源。

> 行情資料可能存在延遲或誤差，**不構成投資建議**。FluxTick 與任何資料提供方均無關聯，
> 請遵守各資料提供方的使用條款。

## 快速開始

### 使用方法

| 操作 | 方式 |
| --- | --- |
| 移動視窗 | 拖曳標題列（開啟*鎖定位置*時除外）。標題列上「箭頭指向橫條」的按鈕用於視窗置頂，掛鎖按鈕用於鎖定位置 |
| 調整大小 | 拖曳右下角的拖曳控點。清單版面下寬度固定（340 px，精簡模式 260 px），只能調高度；卡片版面下寬度可自由調整，並會被記住 |
| 新增資產 | 點擊標題列的 **+**，或在空白處按右鍵選 *Add instrument…*，選擇資產類別和資料來源後搜尋 |
| 調整順序 | 上下拖曳某一列 |
| 刪除、更換資料來源 | 在某一列上按右鍵 |
| 移動設定 / 新增視窗 | 拖曳其標題列；按 **Esc** 關閉 |
| 設定 | 點擊標題列的齒輪圖示、系統匣選單的*設定*，或空白處右鍵選單最下面的*設定*。分頁：*一般*、*外觀*、*群組*、*系統匣*（僅 Windows）、*警示*、*資料來源*和*關於*（更新設定也在這裡）。展開某個資料來源可編輯其選項，拖曳資料來源可調整優先順序 |
| 開機自動啟動 | Windows 和 macOS，預設關閉；設定 → 一般。macOS 上需要應用程式從固定位置（如「應用程式」）執行 |
| 啟動時最小化到系統匣 | 預設關閉；設定 → 一般（或命令列參數 `--minimized`），啟動時不顯示視窗，雙擊系統匣圖示顯示（不能在系統匣圖示上列出資產的系統，即 Windows 以外，單擊即可） |
| 單一執行個體 | 每個使用者只執行一個執行個體；再次啟動會把正在執行的視窗調到前面，即使它隱藏在系統匣中 |
| 關閉按鈕 | 預設隱藏到系統匣；在設定 → 一般中關閉*關閉按鈕隱藏到系統匣*後直接結束 |
| 系統匣選單 | 在系統匣圖示上按右鍵，可選*顯示 / 隱藏*、*設定*和*結束* |
| 系統匣清單 | 僅 Windows；單擊系統匣圖示，無需打開視窗即可看到最多五個資產的價格和漲跌幅。在資產上按右鍵選擇*加入系統匣清單*（或*從系統匣清單移除*），在設定 → 系統匣中調整順序。價格停止更新的資產會變暗並顯示原因。按 Esc 或點擊其他位置關閉；雙擊圖示打開主視窗 |
| 恢復資料來源預設值 | 在資料來源展開的卡片中點擊*恢復預設*，其選項會回到內建值（金鑰等機密值會保留） |
| 資料來源狀態 | 底列為每個在用的資料來源顯示一個圓點（綠色已連線，橘色未啟用或出錯，灰色閒置或重新連線中），有問題的排在最前，放不下時出現 **+N** 標籤。點擊底列可查看每個資料來源的狀態和錯誤訊息 |
| 全螢幕 | 雙擊標題列（或在標題列*檢視*選單中選*全螢幕*，僅卡片版面）鋪滿螢幕；再次雙擊或按 Esc 返回原來的大小和位置。全螢幕時拖曳標題列會結束全螢幕並繼續拖曳。在全螢幕狀態下結束，下次啟動仍是全螢幕 |
| 商品全螢幕展示 | 在商品上按右鍵並選擇*全螢幕展示*。畫面鋪滿主視窗所在的螢幕並隨每次跳動更新，文字隨螢幕高度放大。按 Esc 或雙擊關閉。同一商品只會開啟一個（再次選擇只是把它帶到前景）；新開啟的商品會前往還沒有全螢幕畫面的螢幕，只有每個螢幕都有畫面時，才會取代主視窗所在螢幕上的那個。在空白處按住拖曳，可把畫面拖到另一個螢幕：拖曳時半透明，放開後鋪滿落點所在的螢幕；若該螢幕已有別的畫面，則回到原來的螢幕。老闆鍵會和其他視窗一起隱藏並恢復這些畫面 |
| 精簡模式 | 隱藏清單版面中的走勢圖（空白處右鍵選單，或設定） |
| 卡片版面 | 點擊標題列的格狀按鈕在清單和卡片之間切換（空白處右鍵選單、設定 → 外觀裡也可以） |
| 卡片大小 | 卡片版面下，可在標題列的*檢視*選單、右鍵選單或設定 → 外觀中選擇*小*、*中*、*大*。小卡片只顯示代碼和價格（其餘在懸停提示裡），大卡片增加更高的走勢圖、漲跌額與漲跌幅、參考價以及 60 分鐘最低 / 最高價 |
| 卡片分組 | 卡片版面下，點擊標題列的分組按鈕（或右鍵選單、設定 → 外觀）可選*不分組*、*依類型*、*依資料來源*或*自訂群組*。點擊群組標題摺疊 / 展開，拖曳類型或自訂群組的標題可調整順序 |
| 自訂群組 | 一開始就有一個 *Default* 群組，新資產進入第一個群組。新增群組：分組按鈕 → *New group…*、空白處右鍵選單，或卡片右鍵選單的 *Move to new group…*。雙擊群組標題改名；在群組標題上按右鍵可選 *Rename…* 和 *Delete group*（僅限沒有資產且不是最後一個的群組）。移動卡片：右鍵 → *Move to group*，或直接拖到群組裡。設定 → Groups 中可排序和刪除群組（在那裡刪除，其資產會移入剩餘的第一個群組） |
| 價格滾動 | 預設關閉；在空白處右鍵選單或設定 → 外觀中開啟。只有價格數字會滾動；卡片或列閃爍表示有警示觸發，與這個設定無關 |
| 貼邊自動隱藏 | 預設開啟（需要視窗置頂；在系統不讓視窗留在螢幕外的環境下無法使用），可在設定 → 一般中關閉。把視窗拖到螢幕左、右或上邊緣後會滑出螢幕，只留一條細邊；滑鼠靠近細邊或雙擊系統匣圖示時滑出，移開後再次隱藏（用系統匣圖示滑出的除外） |
| 隱藏 / 顯示 | 有系統匣圖示時，視窗沒有工作列按鈕（也不在 Alt+Tab 中）。點擊 **×** 隱藏到系統匣（或直接結束，見*關閉按鈕*）；雙擊系統匣圖示重新顯示（不能在系統匣圖示上列出資產的系統上單擊即可）；系統匣選單的*結束*用於關閉程式。隱藏期間價格仍會更新，觀察清單中有資產的資料來源保持連線 |
| 老闆鍵 | 全域快速鍵（預設 **Ctrl+Alt+H**）一鍵隱藏所有視窗和系統匣圖示，再按一次恢復。在設定 → 一般中點擊輸入框後按下新的組合鍵即可修改（至少一個 Ctrl、Alt、Shift 或 Win，加上字母、數字、F 鍵、方向鍵、導覽鍵或標點鍵；按退格鍵關閉；macOS 上 Win 指 Command 鍵）。隱藏期間行情照常更新，警示通知和更新提示會等視窗恢復後再彈出。僅限 Windows 和 macOS |

設定和記錄檔儲存在 Windows 的 `%APPDATA%\FluxTick`，以及 Linux 和 macOS 的 `~/.config/FluxTick`；設定 → 一般中有按鈕可直接打開這些資料夾。記錄檔每天一個檔案（達到 10 MB 時提前拆分），只保留最新的 5 個檔案。每次價格更新都會重複出現的問題每分鐘最多記錄一次。
處於內建預設值的選項不會寫入 `settings.json`。每次儲存前，原檔案會保留為 `settings.json.bak`；設定檔遺失或損毀時會從它恢復。如需重設全部設定，請先結束程式，再同時刪除 `settings.json` 和 `settings.json.bak`。

### API Key

部分資料來源需要 API Key（目前有 Eulerpool、Twelve Data、Finnhub 和 Massive；這類資料來源預設關閉，需要在設定 → 資料來源中填入 Key 後再啟用）。Key 在遮罩輸入框中填寫，處理方式如下：

- **儲存位置：** 儲存在 `settings.json` 中，與其他設定在同一資料夾；同一資料夾中的設定檔副本裡也有（`settings.json.bak` 是上次儲存前的檔案，`settings.json.bad` 是被移開的損毀檔案）。不會儲存到其他任何地方，不會寫入記錄檔，也不會拼進 URL；只會傳送給它所屬的資料來源。
- **Windows：** Key 使用 Windows 資料保護 API（DPAPI）依目前使用者帳戶加密，以 `protected:v1:…` 的形式寫入檔案。只有同一台電腦上的同一使用者才能解開，並且每個 Key 都綁定到各自的資料來源和選項，不能挪給別的選項使用。舊版本以明文儲存的 Key 會在首次啟動時自動加密；設定檔副本裡仍可能是明文：`settings.json.bak` 會保留到下次修改設定時被取代，`settings.json.bad` 會一直保留到你手動刪除。
- **macOS：** 登入鑰匙圈中儲存一個隨機的 256 位元金鑰（項目 `FluxTick` / `SecretMasterKey`），每個 API Key 都用它加密（AES-256-GCM），以 `protected:v1:…` 的形式寫入檔案，並綁定到各自的資料來源和選項，不能挪給別的選項使用。舊版本以明文儲存的 Key 會在首次啟動時自動加密；設定檔副本（`settings.json.bak`、`settings.json.bad`）裡仍可能留有明文。macOS 可能會詢問是否允許存取該鑰匙圈項目；若鑰匙圈無法使用，Key 以明文（權限 `600`）儲存，並在記錄檔中說明。未簽章的開發版本每次重新編譯後可能再次詢問。
- **Linux：** 目前沒有內建的保護，Key 以明文儲存。檔案建立時僅目前使用者可讀寫（權限 `600`），因此隱私程度取決於你的使用者帳戶。
- **侷限：** DPAPI 和鑰匙圈無法阻止以同一使用者身分執行的其他程式讀取 Key，程式執行期間 Key 也會以明文存在於記憶體中。請不要分享 `settings.json`，也不要把它貼到 Issue 裡；貼之前請先刪掉 Key。
- **Key 無法解開時**（檔案被複製到其他帳戶或電腦，或檔案損毀），資料來源會要求重新填寫。資料來源保持啟用期間，檔案中的舊內容會保留，所以不相關的設定變更不會讓它遺失；填入新 Key 會取代它，關閉該資料來源則會放棄它。
- 資料來源的*恢復預設*會保留其中的 Key。

### macOS 注意事項

- 老闆鍵的用法與 Windows 相同，其中 *Win* 指 Command 鍵，*Alt* 指 Option 鍵（在設定檔中仍存為 `Win` 和 `Alt`），不需要額外授權。點擊選單列圖示會彈出資產清單，圖示本身沒有選單，
  *顯示/隱藏*、*設定*和*結束*放在清單底部。
- *開機自動啟動*會在 `~/Library/LaunchAgents/io.github.coldhighsun.FluxTick.plist` 建立一個啟動代理，登入時啟動應用程式。
  僅當 FluxTick 從固定位置（如「應用程式」）執行時可用，從掛載的 `.dmg` 或被隔離的下載檔案中執行時無法使用；移動應用程式後，該項會自動改指向目前執行的應用程式。
- API Key 使用儲存在 macOS 鑰匙圈中的金鑰加密（見下文「API Key」一節）；設定和記錄檔在 `~/.config/FluxTick`。
- 程式是單檔自解壓縮，首次啟動可能多花幾秒。
- 更新不會自動安裝：FluxTick 只下載並驗證新的 `.dmg` 並提示你，需自行取代「應用程式」中的 app。

### 從原始碼執行

需要 [.NET 11 SDK](https://dotnet.microsoft.com/download)。

```bash
dotnet run --project src/FluxTick.App
```

無需連網也可以體驗：

```bash
dotnet run --project src/FluxTick.App -- --demo
```

### 檢視已儲存的歷史報價

歷史報價以二進位檔案儲存在 `%APPDATA%\FluxTick\history`（其他系統為 `~/.config/FluxTick/history`）。`--dump-history` 會把其中一個檔案以 CSV（`time_utc,price`）輸出並結束，不會啟動應用程式；不帶檔案參數時，列出歷史檔案及其記錄數。檔案參數可以是路徑，也可以是相對歷史資料夾的路徑。

```bash
dotnet run --project src/FluxTick.App -- --dump-history
dotnet run --project src/FluxTick.App -- --dump-history binance/q-BTCUSDT.bin > btc.csv
```

已安裝的版本同樣支援：`FluxTick.exe --dump-history <檔案>`。

### 建置單檔可執行程式

```bash
dotnet publish src/FluxTick.App -c Release -r win-x64 -o publish
```

其他平台請使用 `linux-x64`、`osx-arm64` 等執行階段識別碼。產物是自包含的 `FluxTick` / `FluxTick.exe`。

## 專案結構

```
src/FluxTick.Abstractions        穩定的資料來源契約（資料來源只需參考它）
src/FluxTick.Core                資料來源註冊、路由、行情彙整、走勢序列、設定
src/FluxTick.Providers.Common    資料來源共用的輔助程式碼（WebSocket 與輪詢基底類別、代碼搜尋）
src/FluxTick.Providers.Binance   Binance WebSocket 資料來源
src/FluxTick.Providers.Okx       OKX WebSocket 資料來源
src/FluxTick.Providers.Coinbase  Coinbase WebSocket 資料來源
src/FluxTick.Providers.Kraken    Kraken WebSocket 資料來源
src/FluxTick.Providers.Bybit     Bybit WebSocket 資料來源
src/FluxTick.Providers.GateIo    Gate.io WebSocket 資料來源
src/FluxTick.Providers.Bitget    Bitget WebSocket 資料來源
src/FluxTick.Providers.CryptoCom Crypto.com WebSocket 資料來源
src/FluxTick.Providers.KuCoin    KuCoin WebSocket 資料來源
src/FluxTick.Providers.Yahoo     Yahoo Finance WebSocket 資料來源
src/FluxTick.Providers.Tencent   騰訊財經輪詢資料來源
src/FluxTick.Providers.Sina      新浪財經 WebSocket 資料來源
src/FluxTick.Providers.Eastmoney 東方財富事件流資料來源
src/FluxTick.Providers.Eulerpool  Eulerpool WebSocket 資料來源（需 API Key）
src/FluxTick.Providers.Finnhub   Finnhub WebSocket 資料來源（需 API Key）
src/FluxTick.Providers.Massive   Massive 輪詢資料來源（需 API Key）
src/FluxTick.Providers.TwelveData Twelve Data WebSocket 資料來源（需 API Key）
src/FluxTick.Providers.Simulated 確定性的示範資料來源
src/FluxTick.App                 Avalonia 桌面應用程式（FluxTick.exe），組合根
tests/                           xUnit v3 + AwesomeAssertions
```

```bash
dotnet build FluxTick.slnx
dotnet test --solution FluxTick.slnx
```

## 參與貢獻

歡迎提交 Issue 和 Pull Request。請隨變更一併新增或更新測試。新增資料來源是最有價值的貢獻，
請從 [docs/ADDING_A_PROVIDER.md](docs/ADDING_A_PROVIDER.md)（英文）開始。

## 支持本專案

FluxTick 免費且開源。如果它對你有幫助，歡迎透過
[GitHub Sponsors](https://github.com/sponsors/coldhighsun) 支持專案的開發。為儲存庫點個 Star、提交 Issue 同樣是很大的幫助。

## 授權條款

[MIT](LICENSE)
