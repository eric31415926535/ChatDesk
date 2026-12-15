using System;
using System.Linq;
class Safety
{
    public static void Check()
    {
        foreach (string url in new[] { "http://chatgpt.com/", "https://chatgpt.com.example.org",
                                       "https://chatgpt.com:9000", "file:///example", "https://test" + "@chatgpt.com/",
                                       "javascript:void(0)" })
            if (Desk.Trusted(url))
                throw new Exception("origin accepted");
        if (!Desk.Trusted("https://chatgpt.com/") || !Desk.Trusted("https://auth.openai.com/"))
            throw new Exception("origin blocked");
        var c = new Chat { id = Guid.NewGuid().ToString(), title = "Example" };
        if (!Desk.Valid(new[] { c }) || Desk.Valid(new[] { c, c }) || Desk.Valid(new Chat[0]) ||
            Desk.Valid(new[] { new Chat { id = "bad", title = "title" } }))
            throw new Exception("target validation");
        if (Desk.Allowed(true, false, false, true, true) || Desk.Allowed(false, true, false, true, true) ||
            Desk.Allowed(false, false, true, false, false))
            throw new Exception("protection");
        Console.WriteLine("PASS origin, target, protections");
    }
}

