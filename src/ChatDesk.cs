using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
using Map = System.Collections.Generic.Dictionary<string, object>;

class Chat
{
    public string id, title;
    internal string path, preview;
    public bool sub, online;
    public long stamp;
    public bool pin, project, current;
}
// Launch only the installed Store client. No shell and no CLI downloaded at runtime.
class Rpc : IDisposable
{
    Process p;
    int seq;
    JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 32000000 };
    public Rpc()
    {
        // Only use the protected Microsoft Store package directory.
        string prefix = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WindowsApps",
                                     "OpenAI.Codex_");
        var exe = Environment.GetEnvironmentVariable("PATH")
                      .Split(';')
                      .Select(d => Path.Combine(d.Trim('"'), "codex.exe"))
                      .Where(f => Path.IsPathRooted(f) && !f.StartsWith(@"\\"))
                      .Select(Path.GetFullPath)
                      .FirstOrDefault(f => f.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                                           System.Text.RegularExpressions.Regex.IsMatch(
                                               f.Substring(prefix.Length),
                                               @"^[0-9.]+_x64__2p2nqsd0c76g0\\app\\resources\\codex\.exe$") &&
                                           File.Exists(f));
        if (exe == null)
            throw new Exception("刪除需要 Microsoft Store 版 Codex x64，請檢查安裝與 PATH。");
        p = Process.Start(new ProcessStartInfo(
            exe, "app-server") { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = false,
                                 CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true,
                                 RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8 });
        p.BeginErrorReadLine();
        try
        {
            Call("initialize", new { clientInfo = new { name = "chatdesk", version = "1.0" },
                                     capabilities = new { experimentalApi = true } });
        }
        catch
        {
            Dispose();
            throw;
        }
    }
    public Map Call(string method, object args)
    {
        int n = ++seq;
        p.StandardInput.WriteLine(json.Serialize(new { id = n, method = method, @params = args }));
        p.StandardInput.Flush();
        for (;;)
        {
            var line = p.StandardOutput.ReadLineAsync();
            if (!line.Wait(25000) || line.Result == null)
                throw new Exception("Codex 連線中斷或逾時，請重新整理。");
            var r = json.Deserialize<Map>(line.Result);
            if (!r.ContainsKey("id") || r.ContainsKey("method") || Convert.ToString(r["id"]) != n.ToString())
                continue;
            if (r.ContainsKey("error"))
                throw new Exception(Convert.ToString(((Map)r["error"])["message"]));
            return (Map)r["result"];
        }
    }
    public void Dispose()
    {
        if (p != null)
        {
            try
            {
                p.StandardInput.Close();
                if (!p.WaitForExit(3000))
                    p.Kill();
            }
            catch
            {
            }
            p.Dispose();
        }
    }
}
// SQLite flags = SQLITE_OPEN_READONLY. Mutations go through the Codex client only.
class Local
{
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern IntPtr sqlite3_errmsg(IntPtr db);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_open_v2(byte[] path, out IntPtr db, int flags, IntPtr v);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_prepare_v2(IntPtr db, string sql, int n, out IntPtr s, IntPtr v);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_step(IntPtr s);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern IntPtr sqlite3_column_text(IntPtr s, int i);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_finalize(IntPtr s);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_close(IntPtr db);
    static string Col(IntPtr s, int i)
    {
        var p = sqlite3_column_text(s, i);
        if (p == IntPtr.Zero)
            return "";
        int n = 0;
        while (Marshal.ReadByte(p, n) != 0)
            n++;
        var b = new byte[n];
        Marshal.Copy(p, b, 0, n);
        return Encoding.UTF8.GetString(b);
    }
    public static List<Chat> Read()
    {
        for (int i = 0;; i++)
        {
            try
            {
                return Query();
            }
            catch (Exception)
            {
                if (i >= 5)
                    throw;
                System.Threading.Thread.Sleep(180);
            }
        }
    }
    static List<Chat> Query()
    {
        string home = Desk.Home();
        IntPtr db = IntPtr.Zero, s = IntPtr.Zero;
        var rows = new List<Chat>();
        try
        {
            if (sqlite3_open_v2(Encoding.UTF8.GetBytes(Path.Combine(home, "state_5.sqlite") + "\0"), out db, 1,
                                IntPtr.Zero) != 0)
                throw new Exception("無法讀取 Codex 狀態庫。");
            string sql = "SELECT " +
                         "id,coalesce(nullif(name,''),nullif(title,''),substr(preview,1,120)),coalesce(updated_at_ms," +
                         "updated_at*1000),is_pinned,project_id,thread_section_id,rollout_path,preview,source FROM " +
                         "threads WHERE archived=0 AND attached_thread_parent_id IS NULL AND agent_nickname IS NULL " +
                         "AND preview<>'' ORDER BY 3 DESC";
            if (sqlite3_prepare_v2(db, sql, -1, out s, IntPtr.Zero) != 0)
                throw new Exception(Marshal.PtrToStringAnsi(sqlite3_errmsg(db)));
            int rc;
            while ((rc = sqlite3_step(s)) == 100)
            {
                string id = Col(s, 0);
                rows.Add(new Chat { path = Col(s, 6), preview = Col(s, 7), sub = Col(s, 8).Contains("subagent"),
                                    id = id, title = Col(s, 1).Replace("\n", " ").Replace("\r", " "),
                                    stamp = long.Parse(Col(s, 2)), pin = Col(s, 3) != "0",
                                    project = Col(s, 4) != "" || Col(s, 5) != "",
                                    current = rows.Count == 0 ||
                                              DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - long.Parse(Col(s, 2)) <
                                                  600000 ||
                                              id == Environment.GetEnvironmentVariable("CODEX_THREAD_ID") });
            }
            if (rc != 101)
                throw new Exception("讀取中斷，請重試。");
            return rows;
        }
        finally
        {
            if (s != IntPtr.Zero)
                sqlite3_finalize(s);
            if (db != IntPtr.Zero)
                sqlite3_close(db);
        }
    }
    public static List<object> History(string home, string id)
    {
        var items = new List<object>();
        Guid key;
        if (!Guid.TryParseExact(id, "D", out key))
            return items;
        IntPtr db = IntPtr.Zero, s = IntPtr.Zero;
        var parser = new JavaScriptSerializer { MaxJsonLength = 64000000 };
        try
        {
            if (sqlite3_open_v2(Encoding.UTF8.GetBytes(Path.Combine(home, "thread_history_1.sqlite") + "\0"), out db,
                                1, IntPtr.Zero) != 0)
                return items;
            string sql = "SELECT item_json FROM thread_items WHERE thread_id='" + key.ToString("D") +
                         "' AND item_type IN ('userMessage','agentMessage') ORDER BY rollout_ordinal,created_at_ms";
            if (sqlite3_prepare_v2(db, sql, -1, out s, IntPtr.Zero) != 0)
                return items;
            int rc;
            while ((rc = sqlite3_step(s)) == 100)
            {
                var item = parser.Deserialize<Map>(Col(s, 0));
                bool me = (string)item["type"] == "userMessage";
                string text = me ? string.Join("\n", ((System.Collections.IEnumerable)item["content"])
                                                         .OfType<Map>()
                                                         .Where(x => x.ContainsKey("text") && x["text"] is string)
                                                         .Select(x => (string)x["text"]))
                                 : Convert.ToString(item["text"]);
                if (!string.IsNullOrWhiteSpace(text))
                    items.Add(new { me = me, text = text });
            }
            if (rc != 101)
                items.Clear();
            return items;
        }
        finally
        {
            if (s != IntPtr.Zero)
                sqlite3_finalize(s);
            if (db != IntPtr.Zero)
                sqlite3_close(db);
        }
    }
    public static void Remove(Rpc rpc, Chat c, bool pins, bool projects)
    {
        var t = (Map)rpc.Call("thread/read", new { threadId = c.id, includeTurns = false })["thread"];
        var a = Read().SingleOrDefault(x => x.id == c.id);
        if (a == null || a.sub != c.sub || a.title != c.title || a.stamp != c.stamp || a.pin != c.pin ||
            a.project != c.project || !Desk.Allowed(a.pin, a.project, a.current, pins, projects) ||
            Convert.ToString(t["id"]) != c.id || Convert.ToString(((Map)t["status"])["type"]) == "active" ||
            t["parentThreadId"] != null)
            throw new Exception("對話狀態已改變或受保護，請重新整理。");
        rpc.Call("thread/delete", new { threadId = c.id });
        if (Read().Any(x => x.id == c.id))
            throw new Exception("尚未確認刪除結果。");
    }
}
// The local HTML and remote site have separate controllers. Only local HTML has a native message bridge.
class Desk : Form
{
    public static bool Trusted(string url)
    {
        Uri u;
        if (!Uri.TryCreate(url, UriKind.Absolute, out u) || u.Scheme != "https" || !u.IsDefaultPort ||
            u.UserInfo.Length != 0)
            return false;
        return new[] { "chatgpt.com",    "auth.openai.com",           "auth0.openai.com", "accounts.google.com",
                       "login.live.com", "login.microsoftonline.com", "appleid.apple.com" }
            .Contains(u.IdnHost);
    }
    public static bool LoginRedirect(string from, string target)
    {
        Uri u;
        return Uri.TryCreate(from, UriKind.Absolute, out u) && u.Scheme == "https" &&
            u.IsDefaultPort && u.UserInfo.Length == 0 &&
            (u.IdnHost == "accounts.google.com" || (u.IdnHost == "accounts.youtube.com" || u.IdnHost == "accounts.google.com.tw")) &&
            Uri.TryCreate(target, UriKind.Absolute, out u) && u.Scheme == "https" &&
            u.IsDefaultPort && u.UserInfo.Length == 0 && (u.IdnHost == "accounts.youtube.com" || u.IdnHost == "accounts.google.com.tw");
    }
    public static string BlockedHost(string target)
    {
        Uri u;
        return Uri.TryCreate(target, UriKind.Absolute, out u) &&
            (u.Scheme == "https" || u.Scheme == "http") && u.HostNameType == UriHostNameType.Dns
            ? u.IdnHost : "非標準網址";
    }
    public static bool Valid(Chat[] batch)
    {
        Guid key;
        return batch != null && batch.Length > 0 &&
               batch.All(c => c != null && Guid.TryParseExact(c.id, "D", out key) &&
                              !String.IsNullOrWhiteSpace(c.title) && c.title.Length <= 4096) &&
               batch.Select(c => (c.online ? "g:" : "c:") + c.id).Distinct(StringComparer.OrdinalIgnoreCase).Count() ==
                   batch.Length;
    }
    static void Harden(CoreWebView2 view)
    {
        view.Settings.AreDevToolsEnabled = false;
        view.Settings.AreHostObjectsAllowed = false;
        view.Settings.IsPasswordAutosaveEnabled = false;
        view.Settings.IsGeneralAutofillEnabled = false;
        view.Settings.AreDefaultContextMenusEnabled = false;
        view.NewWindowRequested += (s, e) => e.Handled = true;
        view.DownloadStarting += (s, e) => e.Cancel = true;
        view.PermissionRequested += (s, e) => e.State = CoreWebView2PermissionState.Deny;
        view.LaunchingExternalUriScheme += (s, e) => e.Cancel = true;
    }
    bool Review(Chat[] batch, bool online)
    {
        using (var f = new Form { Icon = this.Icon, Text = "ChatDesk · 核對刪除清單", Width = 780, Height = 540,
                                  MinimumSize = new Size(540, 360), StartPosition = FormStartPosition.CenterParent,
                                  Font = new Font("Microsoft JhengHei UI", 10) })
        {
            var list =
                new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true };
            list.Columns.Add("序號", 65);
            list.Columns.Add("平台", 95);
            list.Columns.Add("聊天標題", 280);
            list.Columns.Add("聊天 ID", 330);
            int i = 0;
            foreach (var c in batch)
            {
                string title =
                    System.Text.RegularExpressions.Regex.Replace(c.title, @"[\p{Cc}\p{Cf}\p{Zl}\p{Zp}]", " ");
                list.Items.Add(
                    new ListViewItem(new[] { (++i).ToString(), c.online ? "ChatGPT" : "Codex", title, c.id }));
            }
            var banner = new Label { Dock = DockStyle.Top, Height = 75, Padding = new Padding(8),
                                     Text = ("ChatGPT " + batch.Count(x => x.online) + " 筆 ／ Codex " +
                                             batch.Count(x => !x.online) + " 筆（可能連帶刪除子聊天）") +
                                            " · " + batch.Length +
                                            " 筆\r\n請逐筆核對清單。永久刪除無法復原，關閉視窗即可取消。" };
            var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 60, Padding = new Padding(6) };
            var cancel = new Button { Text = "取消", AutoSize = true, DialogResult = DialogResult.Cancel };
            var arm = new CheckBox { Text = "我已核對清單", AutoSize = true };
            var apply = new Button { Text = "永久刪除 " + batch.Length + " 筆", AutoSize = true, Enabled = false,
                                     DialogResult = DialogResult.OK, ForeColor = Color.DarkRed };
            arm.CheckedChanged += (s, e) => apply.Enabled = arm.Checked;
            bar.Controls.AddRange(new Control[] { cancel, arm, apply });
            f.CancelButton = cancel;
            f.AcceptButton = cancel;
            f.Controls.AddRange(new Control[] { list, banner, bar });
            return f.ShowDialog(this) == DialogResult.OK && arm.Checked;
        }
    }
    bool stop;
    int navigation;
    Button halt = new Button { Text = "處理完本筆後停止", Dock = DockStyle.Bottom,  Height = 44,
                               Visible = false,           BackColor = Color.Maroon, ForeColor = Color.White };

    public static bool Allowed(bool pin, bool project, bool current, bool pins, bool projects)
    {
        return !current && !(pin && pins) && !(project && projects);
    }
    async Task<T> Page<T>(string action, Chat c = null)
    {
        if (web.Source == null || web.Source.GetLeftPart(UriPartial.Authority) != "https://chatgpt.com")
            throw new Exception("請在 ChatGPT 登入後重試。");
        string expr = "(()=>{try{return {value:(" + script + ")(" + js.Serialize(action) + "," +
                      js.Serialize(c == null ? "" : c.id) + "," + js.Serialize(c == null ? "" : c.title) + "," +
                      js.Serialize(true) + ")}}catch(e){return {error:e.message}}})()";
        var result = js.Deserialize<Map>(await web.ExecuteScriptAsync(expr));
        if (result == null || !result.ContainsKey("value"))
            throw new Exception(result == null ? "網頁無回應" : Convert.ToString(result["error"]));
        return js.ConvertToType<T>(result["value"]);
    }
    async Task Step(string action, Chat c)
    {
        for (int i = 0; i < 30; i++)
        {
            if (await Page<bool>(action, c))
                return;
            await Task.Delay(180);
        }
        throw new Exception(action == "open"      ? "找不到該聊天的「⋯」選單。請展開側欄並確認該列仍可見。"
                            : action == "menu"    ? "未找到聊天選單內的刪除項目。"
                            : action == "confirm" ? "找不到確認視窗中的刪除按鈕。"
                                                  : "已送出刪除，但清單尚未更新，請先重新整理確認。");
    }
    JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = 64000000 };
    WebView2 ui = new WebView2 { Dock = DockStyle.Fill }, web = new WebView2 { Dock = DockStyle.Fill };
    Panel remote = new Panel { Visible = false };
    List<Chat> rows = new List<Chat>();
    string script = Resource("actions.js");
    bool busy;
    CoreWebView2Environment env;
    static string Resource(string n)
    {
        using (var r = new StreamReader(typeof(Desk).Assembly.GetManifestResourceStream(n))) return r.ReadToEnd();
    }
    internal static string Home()
    {
        string h = Environment.GetEnvironmentVariable("CODEX_HOME") ??
                   Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex");
        if (!System.Text.RegularExpressions.Regex.IsMatch(h, @"^[A-Za-z]:[\\/]") ||
            new DriveInfo(Path.GetPathRoot(h)).DriveType != DriveType.Fixed)
            throw new Exception("請使用本機固定磁碟的 Codex 資料夾。");
        return Path.GetFullPath(h);
    }
    static object Messages(Chat c)
    {
        var all = Local.History(Home(), c.id);
        if (all.Count > 0)
            return new { type = "log", id = c.id,
                         info = DateTimeOffset.FromUnixTimeMilliseconds(c.stamp).LocalDateTime.ToString(
                                    "yyyy/MM/dd HH:mm") +
                                "   ·   " + all.Count + " 則文字訊息",
                         items = all };
        var parser = new JavaScriptSerializer { MaxJsonLength = 64000000 };
        if (c.sub)
            return new { type = "log", id = c.id, info = "子代理工作 · 只有摘要，沒有一般對話訊息",
                         items = new[] { new { me = false, text = c.preview } } };
        string root = Path.GetFullPath(Path.Combine(Home(), "sessions")) + Path.DirectorySeparatorChar;
        Guid parsed;
        if (!Guid.TryParseExact(c.id, "D", out parsed))
            throw new Exception("聊天 ID 無效");
        string file = Path.GetFullPath(c.path.Replace(@"\\?\", ""));
        if (file.IndexOf(':', 2) >= 0 || !file.StartsWith(root, StringComparison.OrdinalIgnoreCase) ||
            !file.EndsWith(c.id + ".jsonl", StringComparison.OrdinalIgnoreCase))
            throw new Exception("無法驗證本機對話路徑");
        for (string part = file; part != null; part = Path.GetDirectoryName(part))
        {
            if ((File.GetAttributes(part) & FileAttributes.ReparsePoint) != 0)
                throw new Exception("略過連結路徑");
        }
        using (var reader = new StreamReader(
                   new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)))
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (!line.Contains("\"event_msg\"") ||
                    (!line.Contains("\"user_message\"") && !line.Contains("\"agent_message\"")))
                    continue;
                try
                {
                    var r = parser.Deserialize<Map>(line);
                    if ((string)r["type"] != "event_msg")
                        continue;
                    var p = (Map)r["payload"];
                    var k = (string)p["type"];
                    if (k != "user_message" && k != "agent_message")
                        continue;
                    string text = Convert.ToString(p["message"]);
                    if (text.Trim() != "")
                        all.Add(new { me = k == "user_message", text = text });
                }
                catch (ArgumentException)
                {
                }
            }
        }
        return new { type = "log", id = c.id,
                     info =
                         DateTimeOffset.FromUnixTimeMilliseconds(c.stamp).LocalDateTime.ToString("yyyy/MM/dd HH:mm") +
                         "   ·   " + (all.Count == 0 ? "沒有可顯示的文字訊息" : all.Count + " 則文字訊息"),
                     items = all };
    }
    void Post(object o)
    {
        ui.CoreWebView2.PostWebMessageAsJson(js.Serialize(o));
    }
    async Task LoadList()
    {
        rows = await Task.Run(() => Local.Read());
        Post(new { type = "rows", rows = rows });
    }
    List<Chat> cloud = new List<Chat>();
    double split = .27;
    bool syncing, opening, reviewing;
    readonly System.Windows.Forms.Timer poll = new System.Windows.Forms.Timer { Interval = 1800 };
    bool loginLayout = true;
    public static double PageZoom(bool login, double width)
    {
        return login ? 1.0 : Math.Min(1.0, Math.Max(.75, width / 830.0));
    }
    void PositionWeb()
    {
        int x = loginLayout ? 0 : (int)Math.Round(ui.Width * split);
        remote.SetBounds(x, 0, Math.Max(1, ui.Width - x), ui.Height);
        if(web.CoreWebView2!=null){
            double ratio=remote.Width*96.0/DeviceDpi;
            double zoom=PageZoom(loginLayout, ratio);
            if(Math.Abs(web.ZoomFactor-zoom)>.01) web.ZoomFactor=zoom;
        }
    }
    void ShowWeb()
    {
        PositionWeb();
        remote.Visible = true;
        remote.BringToFront();
        if (halt.Visible)
            halt.BringToFront();
    }
    void ResetCloud()
    {
        cloud.Clear();
        Post(new { type = "cloud", rows = cloud, connected = false });
    }
    async Task SyncCloud()
    {
        if (busy || reviewing || syncing || web.CoreWebView2 == null || web.Source == null ||
            web.Source.GetLeftPart(UriPartial.Authority) != "https://chatgpt.com")
            return;
        syncing = true;
        int epoch = navigation;
        try
        {
            var fresh = await Page<Chat[]>("list");
            if (busy || reviewing || epoch != navigation || fresh == null)
                return;
            if (fresh.Length == 0)
            {
                Text = "ChatDesk · 請登入並展開 ChatGPT 網頁側欄";
                return;
            }
            Text = "ChatDesk";
            var next = fresh.Where(c => Valid(new[] { c }))
                           .GroupBy(c => c.id)
                           .Where(g => g.Count() == 1)
                           .Select(g => g.First())
                           .ToList();
            foreach (var c in next)
                c.online = true;
            if (next.Count == 0)
                return;
            await web.ExecuteScriptAsync("if(location.origin==='https://chatgpt.com')window.__deskSingleSidebar?.()");
            if (busy || reviewing || epoch != navigation || js.Serialize(next) == js.Serialize(cloud))
                return;
            cloud = next;
            if (loginLayout)
            {
                loginLayout = false;
                PositionWeb();
            }
            Post(new { type = "cloud", rows = cloud, connected = true });
        }
        catch (Exception)
        {
            if (!IsDisposed && !busy)
                Text = "ChatDesk · 請展開 ChatGPT 網頁側欄後再同步";
        }
        finally
        {
            syncing = false;
        }
    }
    public static Chat[] Ordered(IEnumerable<Chat> webRows, IEnumerable<Chat> localRows)
    {
        return webRows.OrderBy(x => x.current).Concat(localRows).ToArray();
    }
    async Task Submit(Map m)
    {
        var ids = js.ConvertToType<string[]>(m["ids"]);
        var gids = js.ConvertToType<string[]>(m["cloud"]);
        bool pin = (bool)m["pins"], proj = (bool)m["projects"];
        var local = rows.Where(c => ids.Contains(c.id) && (!c.sub || (bool)m["system"]) &&
                                    Allowed(c.pin, c.project, c.current, pin, proj))
                        .ToArray();
        var online = cloud.Where(c => gids.Contains(c.id) && !c.pin).ToArray();
        if (local.Length != ids.Length || online.Length != gids.Length)
            throw new Exception("選取內容已變更，請重新核對。");
        if (online.Length > 0)
        {
            ShowWeb();
            await web.ExecuteScriptAsync("if(location.origin==='https://chatgpt.com')window.__deskStop?.()");
            var fresh = await Page<Chat[]>("list");
            foreach (var c in online)
            {
                var hits = fresh.Where(x => x.id == c.id).ToArray();
                if (hits.Length != 1 || hits[0].title != c.title || hits[0].pin)
                    throw new Exception("請展開 ChatGPT 網頁側欄，重新同步後核對選取。");
                c.current = hits[0].current;
            }
        }
        await Delete(Ordered(online, local), online.Length > 0, pin, proj);
    }

    async void OnMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (busy || reviewing || e.Source != "about:blank")
            return;
        try
        {
            var m = js.Deserialize<Map>(e.WebMessageAsJson);
            switch ((string)m["type"])
            {
            case "layout":
                split = Math.Max(.2, Math.Min(.65, Convert.ToDouble(m["ratio"])));
                PositionWeb();
                break;
            case "local":
                remote.Visible = false;
                Text = "ChatDesk";
                break;
            case "openCloud": {
                var c = cloud.Single(x => x.id == (string)m["id"]);
                ShowWeb();
                await Page<bool>("read", c);
                break;
            }
            case "load":
                await SyncCloud();
                await LoadList();
                break;
            case "read": {
                remote.Visible = false;
                Text = "ChatDesk";
                var c = rows.First(x => x.id == (string)m["id"]);
                try
                {
                    Post(await Task.Run(() => Messages(c)));
                }
                catch (Exception ex)
                {
                    Post(new { type = "log", id = c.id, info = "無法讀取訊息 · " + ex.Message, items = new object[0] });
                }
                break;
            }
            case "gpt":
                if (!opening)
                {
                    opening = true;
                    try
                    {
                        await OpenWeb();
                    }
                    finally
                    {
                        opening = false;
                    }
                }
                break;
            case "delete":
                if (reviewing) return;
                reviewing=true;
                try { await Submit(m); } finally { reviewing=false; }
                break;
            }
        }
        catch (Exception ex)
        {
            if (remote.Visible)
                MessageBox.Show(this, ex.Message, "ChatDesk");
            else
                Post(new { type = "status", text = ex.Message });
        }
    }
    async Task OpenWeb()
    {
        if (web.CoreWebView2 == null)
        {
            if (MessageBox.Show(this,
                                "這是非官方的實驗功能，會在 ChatGPT 網頁讀取側欄標題與 " +
                                    "ID，並將聊天列整合至左側。網站改版可能造成誤判。請先確認你有權使用此功能，並核對" +
                                    "帳號。是否繼續？",
                                "啟用 ChatGPT 網頁整合", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            var options = env.CreateCoreWebView2ControllerOptions();
            options.IsInPrivateModeEnabled = true;
            options.ProfileName = "PrivateChats";
            await web.EnsureCoreWebView2Async(env, options);
            Harden(web.CoreWebView2);
            web.CoreWebView2.NavigationStarting += (s, e) =>
            {
                navigation++;
                if (!busy)
                    ResetCloud();
                if (!Trusted(e.Uri) && !LoginRedirect(web.CoreWebView2.Source, e.Uri))
                {
                    e.Cancel = true;
                    Text = "ChatDesk · 已封鎖轉址至 " + BlockedHost(e.Uri);
                }
            };
            if (!web.CoreWebView2.Profile.IsInPrivateModeEnabled)
                throw new Exception("無法開啟私人模式");
            web.CoreWebView2.Settings.IsWebMessageEnabled = false;
            web.CoreWebView2.SourceChanged += (s, e) =>
            {
                Uri url; if (!Uri.TryCreate(web.CoreWebView2.Source, UriKind.Absolute, out url)) return;
                if (url != null && Trusted(url.AbsoluteUri) && url.Host != "chatgpt.com")
                {
                    poll.Stop();
                    loginLayout = true;
                    PositionWeb();
                }
                else if (url != null && url.GetLeftPart(UriPartial.Authority) == "https://chatgpt.com")
                    poll.Start();
            };
            web.CoreWebView2.NavigationCompleted += (s, e) =>
            {
                if (!e.IsSuccess && e.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled)
                    Text = "ChatDesk · 載入失敗 " + e.WebErrorStatus + " · 可按「重試登入」";
                else if (e.IsSuccess && web.Source != null && web.Source.IdnHost == "accounts.google.com")
                    Text = "ChatDesk · Google 可能限制內嵌登入。若卡住，請用「瀏覽器開啟」。";
            };
            web.CoreWebView2.DOMContentLoaded += async (s, e) =>
            {
                try
                {
                    if (web.Source != null && web.Source.GetLeftPart(UriPartial.Authority) == "https://chatgpt.com")
                        await web.ExecuteScriptAsync(Resource("inject.js"));
                }
                catch
                {
                }
            };
            web.Source = new Uri("https://chatgpt.com/");
        }
        if (!web.CoreWebView2.Profile.IsInPrivateModeEnabled)
            throw new Exception("無法確認私人模式");
        ShowWeb();
        if (web.Source != null && web.Source.Host == "chatgpt.com") poll.Start();
        await SyncCloud();
    }
    async Task Delete(Chat[] targets, bool online, bool pin, bool proj)
    {
        if (busy || targets.Length == 0)
            return;
        if (!Valid(targets))
            throw new Exception("清單有重複或無效的聊天 ID，請重新整理。");
        int initial = navigation;
        if (!Review(targets, online))
            return;
        if (online && initial != navigation)
            throw new Exception("頁面已切換，請重新核對。");
        int consecutive = 0;
        stop = false;
        halt.Visible = true;
        halt.BringToFront();
        busy = true;
        remote.Enabled = ui.Enabled = false;
        int n = 0;
        string error = "";
        Rpc rpc = null;
        var done = new List<string>();
        var issues = new List<string>();
        int attempted = 0;
        try
        {

            n = await ProcessBatch(targets,
                                   async (c, index) =>
                                   {
                                       attempted = index;
                                       if (online && navigation != initial)
                                           throw new Exception("頁面已變動，批次停止。");
                                       Text = "ChatDesk   ·   正在處理 " + index + " / " + targets.Length;
                                       if (c.online)
                                       {
                                           foreach (string step in new[] { "open", "menu", "confirm", "gone" })
                                           {
                                               if (navigation != initial)
                                                   throw new Exception("導覽已改變，請核對結果。");
                                               await Step(step, c);
                                           }
                                           await Task.Delay(600);
                                           done.Add("g:" + c.id);
                                       }
                                       else
                                       {
                                           if (rpc == null)
                                               rpc = await Task.Run(() => new Rpc());
                                           await Task.Run(() => Local.Remove(rpc, c, pin, proj));
                                           done.Add(c.id);
                                       }
                                       consecutive = 0;
                                   },
                                   async (c, ex) =>
                                   {
                                       issues.Add("第 " + attempted + " 筆 · " +
                                                  (c.online ? "ChatGPT · " : "Codex · ") + c.title + "\r\n" +
                                                  ex.Message);
                                       if (!c.online || navigation != initial)
                                           return false;
                                       consecutive++;
                                       try
                                       {
                                           bool clean = await Recover(c);
                                           return clean && consecutive < 3 && !stop;
                                       }
                                       catch
                                       {
                                           return false;
                                       }
                                   },
                                   () => stop);
        }
        catch (Exception ex)
        {
            error = ex.Message;
        }
        finally
        {
            if (rpc != null)
                rpc.Dispose();
            halt.Visible = false;
            busy = false;
            remote.Enabled = ui.Enabled = true;
            Text = "ChatDesk";
        }
        rows.RemoveAll(c => done.Contains(c.id));
        cloud.RemoveAll(c => done.Contains("g:" + c.id));
        Post(new { type = "done", ids = done });
        int webDone = done.Count(x => x.StartsWith("g:"));
        string summary = (stop ? "使用者已停止。" : "") + "ChatGPT 側欄已移除 " + webDone + " 筆，Codex 完成 " +
                         (n - webDone) + " 筆，未確認 " + issues.Count + " 筆，未處理 " + (targets.Length - attempted) +
                         " 筆。" + error;
        if (issues.Count > 0)
        {
            if (online)
                summary += "\r\n請先核對未確認的聊天。仍在側欄的未完成項目會保留勾選，重新載入網頁後除外。";
            if (attempted < targets.Length && !stop)
                summary +=
                    consecutive >= 3 ? "\r\n連續三筆未確認，已暫停。" : "\r\n無法確認操作環境已恢復，剩餘項目暫停。";
            Report(summary, issues);
        }
        else
            MessageBox.Show(this, summary, "ChatDesk");
    }
    public static async Task<int> ProcessBatch(Chat[] targets, Func<Chat, int, Task> process,
                                               Func<Chat, Exception, Task<bool>> recover, Func<bool> stopped = null)
    {
        int done = 0;
        for (int i = 0; i < targets.Length; i++)
        {
            if (stopped != null && stopped())
                break;
            Exception failure = null;
            try
            {
                await process(targets[i], i + 1);
                done++;
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            if (failure != null && !await recover(targets[i], failure))
                break;
        }
        return done;
    }
    async Task<bool> Recover(Chat c)
    {
        if (web.Source == null || web.Source.GetLeftPart(UriPartial.Authority) != "https://chatgpt.com")
            return false;
        for (int i = 0; i < 14; i++)
        {
            string state = await web.ExecuteScriptAsync(
                "(()=>{if(location.origin!=='https://chatgpt.com'||!window.__deskReady)return -1;const " +
                "open=[...document.querySelectorAll('[role=menu],[role=dialog],[role=alertdialog]')].filter(e=>e." +
                "getClientRects().length&&e.getAttribute('data-state')!=='closed');if(!open.length){delete " +
                "window.__deskTarget;return 0}const ctx=window.__deskTarget;if(ctx?.id!==" + js.Serialize(c.id) +
                ("||open.length!==1)return -1;const el=open[0];if(ctx.menu&&el.getAttribute('role')!=='menu'){const " +
                 "cancel=[...el.querySelectorAll('button')].filter(b=>b.getClientRects().length&&/^(取消|Cancel)$/" +
                 "i.test(b.innerText.trim()));if(cancel.length===1&&") +
                i + "===0){cancel[0].click();return 2}}return 1})()");
            if (state == "0")
                return true;
            if (state == "-1" || state == "null")
                return false;
            if (state == "1" && (i == 0 || i == 5))
            {
                foreach (var kind in new[] { "keyDown", "keyUp" })
                    await web.CoreWebView2.CallDevToolsProtocolMethodAsync(
                        "Input.dispatchKeyEvent",
                        js.Serialize(new { type = kind, key = "Escape", code = "Escape", windowsVirtualKeyCode = 27 }));
            }
            await Task.Delay(200);
        }
        return false;
    }
    void Report(string summary, List<string> issues)
    {
        using (var f = new Form { Icon = this.Icon, Text = "ChatDesk · 批次結果",
                                  StartPosition = FormStartPosition.CenterParent, Width = 680, Height = 420,
                                  Font = new Font("Microsoft JhengHei UI", 10) })
        {
            var text =
                new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                              Dock = DockStyle.Fill, Text = summary + "\r\n\r\n" + string.Join("\r\n\r\n", issues) };
            f.Controls.Add(text);
            f.ShowDialog(this);
        }
    }
    public Desk()
    {
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(typeof(Desk).Assembly.Location);
        ShowIcon = true;
        Text = "ChatDesk";
        BackColor = Color.FromArgb(33, 33, 33);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        float scale;
        using (var g = CreateGraphics()) scale = g.DpiX / 96f;
        var area = Screen.FromControl(this).WorkingArea;
        Size = new Size(Math.Min(area.Width, (int)(1200 * scale)), Math.Min(area.Height, (int)(820 * scale)));
        MinimumSize = new Size(780, Math.Max(500, (int)(400 * scale)));
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(5),
                                        BackColor = Color.FromArgb(20, 23, 26) };
        foreach (string label in new[] { "顯示左欄", "同步清單", "全部展開", "停止載入", "重試登入", "瀏覽器開啟", "清除工作階段" })
        {
            var b = new Button { Text = label,
                                 AutoSize = true,
                                 Font = new Font("Microsoft JhengHei UI", 10),
                                 FlatStyle = FlatStyle.Flat,
                                 Padding = new Padding(4, 2, 4, 2),
                                 Cursor = Cursors.Hand,
                                 ForeColor = label == "清除工作階段" ? Color.FromArgb(255, 180, 182)
                                     : label == "同步清單" ? Color.FromArgb(146, 231, 205) : Color.FromArgb(218, 226, 232),
                                 BackColor = label == "同步清單" ? Color.FromArgb(35, 58, 54) : bar.BackColor };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(44, 51, 57);
            bar.Controls.Add(b);
            b.Click += async (s, e) =>
            {
                try
                {
                    if (label == "顯示左欄")
                    {
                        loginLayout = false;
                        PositionWeb();
                        return;
                    }
                    if (label == "瀏覽器開啟")
                    {
                        if (MessageBox.Show(this, "將在預設瀏覽器開啟 ChatGPT。登入狀態和聊天清單不會同步回 ChatDesk。要繼續嗎？",
                                            "另開 ChatGPT", MessageBoxButtons.YesNo) == DialogResult.Yes)
                            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://chatgpt.com/") { UseShellExecute = true });
                        return;
                    }
                    if (label == "重試登入")
                    {
                        if (MessageBox.Show(this, "將離開目前頁面，清空 ChatGPT 勾選並重新開啟登入頁。未送出的內容可能遺失。要繼續嗎？",
                                            "重試登入", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                                            MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                            return;
                        ResetCloud();
                        loginLayout = true;
                        PositionWeb();
                        web.CoreWebView2.Stop();
                        web.CoreWebView2.Navigate("https://chatgpt.com/");
                        return;
                    }
                    if (label == "清除工作階段")
                    {
                        if (MessageBox.Show(this, "清除本視窗的瀏覽資料和登入狀態？勾選也將清空。", "ChatDesk",
                                            MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                                            MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                            return;
                        ResetCloud();
                        loginLayout = true;
                        PositionWeb();
                        web.CoreWebView2.Stop();
                        await web.CoreWebView2.Profile.ClearBrowsingDataAsync();
                        web.Source = new Uri("https://chatgpt.com/");
                        return;
                    }
                    if (label == "同步清單")
                    {
                        await SyncCloud();
                        return;
                    }
                    if (web.Source == null || web.Source.GetLeftPart(UriPartial.Authority) != "https://chatgpt.com")
                        throw new Exception("請登入 ChatGPT");
                    if (label == "全部展開")
                    {
                        await web.ExecuteScriptAsync("window.__deskExpand?.()");
                        return;
                    }
                    if (label == "停止載入")
                        await web.ExecuteScriptAsync("window.__deskStop?.()");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message);
                }
            };
        }
        remote.Controls.Add(web);
        remote.Controls.Add(bar);
        Controls.Add(ui);
        Controls.Add(remote);
        Controls.Add(halt);
        ui.Resize += (s, e) => PositionWeb();
        poll.Tick += async (s, e) =>
        {
            if (remote.Visible && !busy)
                await SyncCloud();
        };
        FormClosed += (s, e) => poll.Dispose();
        halt.Click += (s, e) => stop = true;
        FormClosing += (s, e) => e.Cancel = busy;
        Shown += async (s, e) =>
        {
            try
            {
                env = await CoreWebView2Environment.CreateAsync(
                    null, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                       "ChatDesk", "OpenSourceProfile"));
                await ui.EnsureCoreWebView2Async(env);
                Harden(ui.CoreWebView2);
                ui.CoreWebView2.Settings.IsZoomControlEnabled = false;
                bool first = true;
                ui.CoreWebView2.NavigationStarting += (a, b) =>
                {
                    b.Cancel = !first;
                    first = false;
                };
                ui.CoreWebView2.WebMessageReceived += OnMessage;
                string html = Resource("ui.html").Replace("CHATDESK_LOGO", Resource("logo.svg")).Replace("\r\n", "\n");
                int start = html.IndexOf("<script>", StringComparison.Ordinal) + 8;
                string code = html.Substring(start, html.IndexOf("</script>", start, StringComparison.Ordinal) - start);
                using (var sha = System.Security.Cryptography.SHA256.Create())
                {
                    string hash = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(code)));
                    ui.NavigateToString(html.Replace("SCRIPT_HASH", hash));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        };
    }
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new Desk());
    }
}
