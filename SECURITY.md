# Security policy

目前僅維護最新原始碼。公開前請專案管理者在 GitHub 啟用私人漏洞回報。若尚未啟用，只在公開議題中詢問私人聯絡方式，勿公開利用步驟、帳號、截圖、Cookie、對話、ID 或設定檔。請用合成資料描述版本、預期結果和影響範圍。

## 審查重點

- 只信任自己的 Windows 帳戶、工作目錄、Codex 設定及官方簽署的執行環境。不要以管理員身分執行。勿執行來路不明的分支或二進位檔。
- 發布前從乾淨目錄建置，檢查差異、授權、雜湊與測試結果。不得公開完整開發工作目錄。更新相依套件時須重新驗證來源、版本與雜湊。
- 網頁自動化依賴受信任的 ChatGPT 頁面與使用者介面。若來源、選單、ID 或標題異常，取消操作並重新核對。共享帳號、已受入侵的頁面與本機惡意程式不在此保護範圍。
- 測試為合成資料，不代表遠端刪除交易成功。發布的 EXE 未簽章，SHA-256 只能用來比對檔案，無法證明作者身分。

Use GitHub private vulnerability reporting when available. Otherwise request a private channel without posting sensitive details. Only the latest source is maintained. Use synthetic examples and never submit personal chat content.
