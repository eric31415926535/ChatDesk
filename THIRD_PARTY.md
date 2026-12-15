# Dependencies

ChatDesk source is MIT licensed. Third-party components retain their own terms.

- [Microsoft.Web.WebView2 1.0.4402.50](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4402.50) is fetched separately. The build pins the NuGet archive SHA-256 and extracts only the x64 loader, .NET Framework Core and WinForms libraries, LICENSE.txt and NOTICE.txt. Keep WebView2-LICENSE.txt and WebView2-NOTICE.txt with binary distributions.
- Windows, .NET Framework, Windows SQLite, WebView2 Evergreen Runtime, Codex and Node.js are external prerequisites. They are not included in the source release.
- OpenAI, ChatGPT, Codex and Microsoft names identify products only. No endorsement is implied.

[WebView2 security guidance](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/security)
