# 隱私與資料流

- 本機程式以 SQLite 唯讀模式查詢 Codex 清單與訊息，必要時讀取本機 sessions 的文字紀錄。標題、ID、選取狀態、時間和訊息用於顯示與核對。僅在確認後透過 Codex app-server 請求刪除。Codex 本身可能依其設定進行網路連線和記錄。
- ChatGPT 網頁可見自己的內容與頁內勾選狀態。程式透過 WebView2 取得選取的 ID 和標題，辨識選單、置頂及對話框，並操作網站。網站、登入服務與瀏覽器有各自的資料政策。應用程式沒有自建資料收集端點或分析服務。瀏覽器的來源限制針對頂層導覽，並非網路防火牆。
- 網頁使用 InPrivate。清除工作階段會清除該瀏覽器設定檔資料，無法撤銷其他裝置上的登入。關閉所有視窗後結束私人工作階段。InPrivate 不保證磁碟、交換檔、系統診斷或服務端完全沒有紀錄。
- 新版資料目錄為 %LOCALAPPDATA%\ChatDesk\OpenSourceProfile。舊版的 %LOCALAPPDATA%\ChatDesk\WebView 不會匯入或自動清除。升級前可在舊版登出。不要分享任何設定檔、資料庫、紀錄、畫面或真實聊天識別碼。
- 建置需向 NuGet 要求 SDK，可使用已核對的離線套件。本機 UI 與網站分開，網站端關閉原生訊息橋接。沒有自動上傳備份或復原機制。

ChatDesk has no project-operated telemetry or backup service. Website providers, the browser, Windows and Codex may process data independently. InPrivate is not secure erasure. Never attach profiles, tokens or chat data to reports.
