<div align="center">
  <img src="assets/logo.svg" width="88" height="88" alt="ChatDesk">
  <h1>ChatDesk</h1>
  <p><strong>批次刪除 Codex 聊天紀錄與 ChatGPT 對話（實驗功能）</strong><br>Bulk delete local Codex chats and ChatGPT conversations (experimental).</p>
  <p>
    <a href="CHANGELOG.md"><img alt="Version 2.5.0-rc.1" src="https://img.shields.io/badge/version-2.5.0--rc.1-196852?style=flat-square"></a>
    <img alt="Windows x64" src="https://img.shields.io/badge/Windows-x64-2063a3?style=flat-square">
    <a href="LICENSE"><img alt="MIT license" src="https://img.shields.io/badge/license-MIT-485467?style=flat-square"></a>
  </p>
  <p><a href="#zh">繁體中文</a>　·　<a href="#en">English</a>　·　<a href="SECURITY.md">Security</a>　·　<a href="CHANGELOG.md">Changelog</a></p>
</div>

![ChatDesk 實際介面，左側勾選三筆草稿，右側閱讀未勾選的筆記。ChatDesk with three drafts selected and a separate note open.](assets/preview.png)

<p align="center"><sub>實機截圖，使用合成對話　·　Actual app, synthetic conversations</sub></p>

<a id="zh"></a>

## 繁體中文

ChatDesk 是免費開源的 Windows 聊天紀錄管理工具，介面為繁體中文。你可以先預覽對話，再勾選想刪除的項目，最後核對清單。ChatDesk 與 OpenAI 無隸屬或背書關係。

[快速開始](#start) · [功能比較](#compare) · [使用指南](#guide) · [常見問題](#faq) · [隱私](#privacy) · [授權](#license)

> [!IMPORTANT]
> **永久刪除無法復原。** 第一次請選一筆測試聊天，打開核對清單後按「取消」。這樣便能熟悉整個流程，無須刪除任何資料。

<a id="start"></a>

### 快速開始

準備 Windows 10/11 x64、.NET Framework 4.8、PowerShell 和 [WebView2 Evergreen Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。跑測試另需 [Node.js](https://nodejs.org/) 22 或相容版本。不需管理員權限或 OpenAI API 金鑰。

**下載原始碼**　[下載 main 分支 ZIP](https://github.com/eric31415926535/ChatDesk/archive/refs/heads/main.zip)，完整解壓，在含有 `build.ps1` 的資料夾開啟 PowerShell。也可以用 Git 取得專案。

```powershell
git clone https://github.com/eric31415926535/ChatDesk.git
Set-Location ChatDesk
```

**建置並開啟**　先檢查腳本，再執行下列指令。沒有 Node.js 時可省略 `-Test`。第一次會下載固定版本的 WebView2 SDK 並核對 SHA-256。

```powershell
.\build.ps1 -Test
.\bin\ChatDesk.exe
```

日後直接雙擊 `bin\ChatDesk.exe`，保留同一資料夾的 DLL。若要更新，請先關閉程式，再從乾淨目錄重建。

<a id="compare"></a>

### 功能比較

| 操作 | Codex | ChatGPT（實驗功能） |
| --- | --- | --- |
| 閱讀 | 本機未封存聊天的文字預覽 | 內嵌私人瀏覽視窗 |
| 找聊天 | 搜尋標題、篩選 7／30／90 天以前 | 展開網頁側欄，嘗試載入更早紀錄 |
| 選取 | 逐筆勾選或全選篩選結果 | 勾選已載入的一般聊天 |
| 保護 | 預設保護置頂、專案與區段，隱藏系統工作 | 檢查置頂與選單歸屬，無法保證辨識所有專案 |
| 核對 | 每筆標題與 ID | 每筆標題與 ID，並核對網頁確認視窗 |
| 中斷 | 出錯即停止 | 可恢復時跳過該筆，連續三筆失敗或頁面狀態不明時暫停 |

<a id="guide"></a>

### 使用指南

**1．選擇平台與範圍**

- **Codex**　點標題閱讀，勾方框選取。篩選後再按「全選篩選結果」。切換平台會清空勾選，調整關鍵字及日期則保留勾選，日期只篩選 Codex。重新整理、變更保護或系統紀錄開關會清空勾選。「顯示系統紀錄」開啟後，子代理工作也可能被全選。刪除需要 PATH 中的 Microsoft Store 版 Codex x64。請先停止其他視窗中進行的工作。
- **ChatGPT**　先確認帳戶與組織允許網頁自動化，並閱讀[服務條款](https://openai.com/policies/terms-of-use/)。不確定時請勿啟用。在 ChatGPT 分頁按標題旁的「連線登入」並同意提示後，在私人視窗登入，核對帳號和工作區。展開側欄後可按「全部展開」繼續載入。右側開啟網頁後，標題會同步至左側共用清單。必要時按「同步清單」。正在看的聊天也能勾選，會排在 ChatGPT 群組最後。重新載入可能清空勾選。

**2．核對並決定是否執行**

按「刪除所選」，核對目前平台的所有勾選（包含目前篩選隱藏的項目）。切換平台會清除勾選。逐筆比對平台、筆數、標題與 ID。同名聊天尤其要核對 ID。先保存重要附件與文字，刪除主聊天可能連帶移除子聊天。確認無誤才勾「我已核對清單」並按「永久刪除」。

**3．檢查結果**

「停止載入」只停止展開側欄。「處理完本筆後停止」會在當前項目結束後停止批次。已送出的操作無法撤回。

| 結果 | 下一步 |
| --- | --- |
| 側欄已移除 | 只代表網頁暫時看不到該連結。重新整理並核對，不能據此認定伺服器已刪除。 |
| 未確認 | 結果未知。先到原平台確認，避免重跑整批。 |
| 未處理 | 尚未執行。確認原因後只重選仍需處理的項目。 |

<a id="faq"></a>

### 常見問題

**如何一次刪除多個 ChatGPT 對話？**

確認帳戶與組織允許網頁自動化後，啟用實驗性網頁整合，勾選已載入的一般聊天，按「刪除所選」並核對清單。完成後請回到 ChatGPT 重新整理，確認結果。

**如何批量刪除 Codex 舊聊天紀錄？**

依標題搜尋，或篩選 7、30、90 天以前的本機聊天，再按「全選篩選結果」。變更篩選條件會保留先前的勾選，請在永久刪除前核對所有項目。

<details>
<summary>為什麼有些聊天不能勾，或沒有出現在清單？</summary>

Codex 最近一筆及 10 分鐘內更新的聊天僅供閱讀。請檢查「刪除保護」、日期及系統紀錄開關。封存對話、圖片、工具輸出或部分舊格式可能不會顯示。ChatGPT 只處理網頁能載入的聊天。

</details>

<details>
<summary>找不到 Codex、無法登入或找不到「⋯」怎麼辦？</summary>

在原本的 Windows 帳戶執行 `Get-Command codex`，檢查安裝位置與資料目錄。不要手動修改資料庫。私人視窗限制彈窗、下載、外部連結及裝置權限，部分登入方式可能失敗。若網站已改版、標題不符或選單無法辨識，請回官方介面核對，勿盲目重試。

</details>

<details>
<summary>如何離線建置？雜湊不符或腳本被封鎖怎麼辦？</summary>

從 [NuGet 官方套件頁](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4402.50) 取得指定版本後，在專案根目錄執行下列指令。若雜湊不符，請停止並核對來源與版本。請勿關閉安全政策或跳過檔案驗證。

```powershell
.\build.ps1 -Package (Resolve-Path .\microsoft.web.webview2.1.0.4402.50.nupkg) -Test
```

</details>

<a id="privacy"></a>

### 隱私與資料流

- 本機程式以 SQLite 唯讀模式查詢 Codex 清單與訊息，必要時讀取本機 sessions 的文字紀錄。標題、ID、選取狀態、時間和訊息用於顯示與核對。僅在確認後透過 Codex app-server 請求刪除。Codex 本身可能依其設定進行網路連線和記錄。
- 程式透過 WebView2 將已載入的 ChatGPT 聊天 ID 和標題同步到本機清單，辨識選單、置頂及對話框，並操作網站。網站、登入服務與瀏覽器有各自的資料政策。應用程式沒有自建資料收集端點或分析服務。瀏覽器的來源限制針對頂層導覽，並非網路防火牆。
- 網頁使用 InPrivate。清除工作階段會清除該瀏覽器設定檔資料，無法撤銷其他裝置上的登入。關閉所有視窗後結束私人工作階段。InPrivate 不保證磁碟、交換檔、系統診斷或服務端完全沒有紀錄。
- 新版資料目錄為 %LOCALAPPDATA%\ChatDesk\OpenSourceProfile。舊版的 %LOCALAPPDATA%\ChatDesk\WebView 不會匯入或自動清除。升級前可在舊版登出。不要分享任何設定檔、資料庫、紀錄、畫面或真實聊天識別碼。
- 建置需向 NuGet 要求 SDK，可使用已核對的離線套件。本機 UI 與網站分開，網站端關閉原生訊息橋接。沒有自動上傳備份或復原機制。

移除前可按「清除工作階段」，在網站登出並關閉所有視窗，再移除自行下載與建置的資料夾。請勿刪除 Codex 資料目錄。回報問題請只用合成範例，詳見[安全政策](SECURITY.md)。

<a id="en"></a>

## English

[繁體中文](#zh) · [Security](SECURITY.md) · [License](#license)

ChatDesk is a free, open-source Windows x64 app for managing local Codex chat history. Filter by title or age, preview conversations, then review the selected chats before deleting them in bulk. Experimental ChatGPT integration lets you select multiple conversations loaded in the web sidebar. The interface is in Traditional Chinese. This project is unaffiliated with OpenAI.

### Build and run

Use Windows 10/11 x64, .NET Framework 4.8, PowerShell and the [Evergreen WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). Install Node.js 22 or a compatible version for tests. No API key or administrator privileges are required.

```powershell
git clone https://github.com/eric31415926535/ChatDesk.git
Set-Location ChatDesk
.\build.ps1 -Test
.\bin\ChatDesk.exe
```

Alternatively, [download the source ZIP](https://github.com/eric31415926535/ChatDesk/archive/refs/heads/main.zip), extract it and run the last two commands from the folder containing the script. Omit `-Test` to build without Node.js. Use `-Package` with the absolute path of the pinned NuGet archive for offline builds. Stop if the checksum fails. Keep the DLLs beside the executable.

### Review a batch

1. **Codex** reads local text from unarchived conversations. Search titles or filter by age. Pinned chats and projects are protected by default. The most recent chat and chats updated within ten minutes are locked. Deletion requires the Microsoft Store x64 Codex client on PATH. Stop active work in other windows first.
2. **ChatGPT** is experimental. Check the [applicable terms](https://openai.com/policies/terms-of-use/) and your organization’s rules before enabling automation. Choose **連線登入** on the ChatGPT tab. Sign in through the private window and verify your workspace. Use **全部展開** to load more rows. Some login methods or page layouts may not work. Only loaded chats are available.
3. Click a title to read it. Check a box to select it. Selections persist across filters. Review every platform, ID and title, including hidden selections. Switching platforms clears the selection. On your first run, choose **取消** (Cancel). Save anything important before proceeding. **Deletion is permanent and can include child conversations.**
4. **處理完本筆後停止** stops after the current item. **停止載入** only stops loading sidebar rows. A missing sidebar link does not prove server-side deletion. Verify uncertain results on the official site before trying again. Codex stops on error. The web flow pauses after three consecutive failures or when it cannot safely continue.

### Privacy and troubleshooting

Codex data is queried locally in read-only mode. Confirmed deletions go through the Codex client. The local list receives loaded ChatGPT titles and IDs. ChatDesk runs no telemetry or backup service. Website providers, the browser, Windows and Codex may process data independently. InPrivate is not secure erasure. Choose **清除工作階段** to clear the current browser profile. This does not revoke sessions on other devices.

If a menu is missing or a title changes, stop and check the official interface. Never post real chat IDs, cookies, profiles or screenshots containing personal data. See [SECURITY.md](SECURITY.md) for reporting guidance.

<a id="license"></a>

## 授權與相依套件 · License and dependencies

ChatDesk 採用 [MIT 授權](LICENSE)。散布執行版時請保留 WebView2 的授權與聲明檔。

ChatDesk source is [MIT licensed](LICENSE). Third-party components retain their own terms.

- [Microsoft.Web.WebView2 1.0.4402.50](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4402.50) is fetched separately. The build pins the NuGet archive SHA-256 and extracts only the x64 loader, .NET Framework Core and WinForms libraries, LICENSE.txt and NOTICE.txt. Keep WebView2-LICENSE.txt and WebView2-NOTICE.txt with binary distributions.
- Windows, .NET Framework, Windows SQLite, WebView2 Evergreen Runtime, Codex and Node.js are external prerequisites. They are not included in the source release.
- OpenAI, ChatGPT, Codex and Microsoft names identify products only. No endorsement is implied.

[WebView2 security guidance](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/security)
