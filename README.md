# ChatDesk

[完整使用指南](GUIDE.md) · [安全政策](SECURITY.md) · [隱私說明](PRIVACY.md) · [MIT](LICENSE)

**第一次使用**　從原始碼建置後，先勾選一筆測試聊天，在核對清單按「取消」，確認操作方式。

**Windows x64 · 繁體中文介面 · 非官方工具 · 公開審查候選版**

ChatDesk 在左側提供勾選框，右側顯示對話。點標題閱讀，勾選才會加入批次。預覽會列出每筆標題和 ID。關閉預覽即可取消，勾選已核對後才能永久刪除。刪除無法復原。請先用不重要的測試聊天驗證。

## 從原始碼建置

使用 Windows 10/11 x64、.NET Framework 4.8、PowerShell、Edge WebView2 Evergreen Runtime。測試需 Node.js 22 或相容版本。從解壓後的專案根目錄執行以下指令，無須管理員權限。

```powershell
.\build.ps1 -Test
.\bin\ChatDesk.exe
```

建置會向 NuGet 下載固定版本的 WebView2 SDK，核對 SHA-256 後只解出指定檔案。離線環境可傳入 `-Package` 指定已下載的官方套件絕對路徑。雜湊不符時應停止並確認來源。勿停用系統安全政策。請在乾淨、可信任的資料夾建置。

## 使用範圍

- Codex 讀取本機未封存聊天。支援標題搜尋、日期、隱藏系統工作及置頂與專案保護。刪除需要 PATH 中的 Windows Microsoft Store 版 Codex x64。使用內部資料格式，版本變更或資料庫鎖定可能讓讀取失敗。未必能偵測其他視窗中進行的工作。刪除主聊天可能連帶刪除子聊天。
- ChatGPT 需要明確同意才開啟第三方網站整合。它在私人瀏覽工作階段操作網頁側欄，會展開清單並加入勾選框。請核對登入帳號。部分登入方式、彈出視窗、下載、外部連結和裝置功能受限。網站改版可能使操作失效。只處理能核對的側欄聊天，無法保證載入所有歷史或辨認所有專案。
- 網頁回報「側欄已移除」只代表當下看不到該連結，無法證明伺服器已刪除。重新載入後核對結果再決定是否重試。連續三筆失敗、導覽變動或無法恢復會暫停。按停止會等當前項目結束。勾選僅在記憶體內保留。
- 網頁整合並非官方批次刪除 API。請先核對你的帳戶與組織適用的[服務條款](https://openai.com/policies/terms-of-use/)，包括自動化使用限制。未取得適用許可時不要啟用。未經 OpenAI 背書或認證。

[隱私](PRIVACY.md) · [安全回報](SECURITY.md) · [相依套件](THIRD_PARTY.md) · [MIT 授權](LICENSE)

## English

ChatDesk is an independent Windows x64 conversation manager with a Traditional Chinese UI. Build with PowerShell using the commands above. Install .NET Framework 4.8, Evergreen WebView2 and Node.js for tests. Codex deletion requires the x64 Microsoft Store client. ChatGPT integration is opt-in, experimental and subject to applicable platform terms. Check the account, every title and ID before confirming. Deletion is permanent and can include child chats. A missing sidebar link is not proof of server-side deletion. Stop takes effect after the current item. This project is unaffiliated with OpenAI. No live deletion is performed by the included tests.
