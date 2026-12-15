using System;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
class BatchTest
{
    static void Main()
    {
        Safety.Check();
        Run().GetAwaiter().GetResult();
    }
    static async Task Run()
    {
        var t = Enumerable.Range(1, 74).Select(i => new Chat { id = i.ToString(), title = "test" + i }).ToArray();
        var done = new List<string>();
        var fail = new List<string>();
        int count = await Desk.ProcessBatch(t,
                                            async (c, i) =>
                                            {
                                                await Task.Yield();
                                                if (i == 7)
                                                    throw new Exception("title mismatch");
                                                done.Add(c.id);
                                            },
                                            (c, e) =>
                                            {
                                                fail.Add(c.id);
                                                return Task.FromResult(true);
                                            });
        if (count != 73 || fail.Single() != "7" || done.Last() != "74" || done.Distinct().Count() != 73)
            throw new Exception();
        count = await Desk.ProcessBatch(t,
                                        (c, i) =>
                                        {
                                            if (i == 7)
                                                throw new Exception();
                                            return Task.FromResult(true);
                                        },
                                        (c, e) => Task.FromResult(false));
        if (count != 6)
            throw new Exception();
        int calls = 0;
        count = await Desk.ProcessBatch(t,
                                        (c, i) =>
                                        {
                                            calls++;
                                            return Task.FromResult(true);
                                        },
                                        (c, e) => Task.FromResult(false), () => calls >= 2);
        if (count != 2 || calls != 2)
            throw new Exception("stop ignored");
        Console.WriteLine("PASS cancellation");
        Console.WriteLine("PASS 74 selected, 7 skipped, 73 complete; unsafe state stops at 6");
    }
}
