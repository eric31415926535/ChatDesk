using System;
using System.Linq;
class Safety
{
    public static void Check()
    {
        if (Desk.PageZoom(true, 500) != 1 || Desk.PageZoom(false, 500) != .75 || Desk.PageZoom(false, 900) != 1)
            throw new Exception("login zoom");
        foreach (string url in new[] { "http://chatgpt.com/", "https://chatgpt.com.example.org",
                                       "https://chatgpt.com:9000", "file:///example", "https://test" + "@chatgpt.com/",
                                       "javascript:void(0)" })
            if (Desk.Trusted(url))
                throw new Exception("origin accepted");
        if (!Desk.Trusted("https://chatgpt.com/") || !Desk.Trusted("https://auth.openai.com/"))
            throw new Exception("origin blocked");
        const string google = "https://accounts.google.com/";
        const string youtube = "https://accounts.youtube.com/";
        const string tw = "https://accounts.google.com.tw/";
        if (Desk.Trusted(tw) || !Desk.LoginRedirect(google, tw) ||
            !Desk.LoginRedirect(youtube, tw) || !Desk.LoginRedirect(tw, youtube) ||
            !Desk.LoginRedirect(tw, tw) || Desk.LoginRedirect("https://chatgpt.com/", tw) ||
            Desk.LoginRedirect(google, "https://accounts.google.com.tw.example.org/") ||
            Desk.LoginRedirect(google, "http://accounts.google.com.tw/") ||
            Desk.LoginRedirect(google, "https://accounts.google.com.tw:9000/") ||
            Desk.Trusted(youtube) || !Desk.LoginRedirect(youtube, youtube) ||

            Desk.LoginRedirect("https://accounts.google.com.example.org/", youtube) ||
            Desk.LoginRedirect(google, "https://www.youtube.com/") ||
            !Desk.LoginRedirect(google, youtube) || Desk.LoginRedirect("https://chatgpt.com/", youtube) ||
            Desk.LoginRedirect(google, "https://accounts.youtube.com.example.org/") ||
            Desk.LoginRedirect(google, "http://accounts.youtube.com/") ||
            Desk.LoginRedirect(google, "https://accounts.youtube.com:9000/") ||
            Desk.BlockedHost("https://example.org/private?code=secret#fragment") != "example.org")
            throw new Exception("login redirect");
        var c = new Chat { id = Guid.NewGuid().ToString(), title = "Example" };
        if (!Desk.Valid(new[] { c }) || Desk.Valid(new[] { c, c }) || Desk.Valid(new Chat[0]) ||
            Desk.Valid(new[] { new Chat { id = "bad", title = "title" } }))
            throw new Exception("target validation");
        if (Desk.Allowed(true, false, false, true, true) || Desk.Allowed(false, true, false, true, true) ||
            Desk.Allowed(false, false, true, false, false))
            throw new Exception("protection");
        var g = new Chat { id = c.id, title = "Same ID", online = true, current = true };
        var other = new Chat { id = Guid.NewGuid().ToString(), title = "Other", online = true };
        var batch = Desk.Ordered(new[] { g, other }, new[] { c });
        if (!Desk.Valid(batch) || batch[0] != other || batch[1] != g || batch[2] != c)
            throw new Exception("platform order");
        Console.WriteLine("PASS origin, target, protections");
    }
}
