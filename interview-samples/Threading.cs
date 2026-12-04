using System.Collections.Concurrent;
using System.Threading.Channels;

namespace InterviewSamples.Threading;

public static class ThreadingDemo
{
    static int _unsafeCounter, _lockCounter, _interlockedCounter;
    static readonly object _gate = new();

    public static async Task Run()
    {
        Console.WriteLine("--- THREADING ---");

        // Q: What is a race condition? ++ is read-modify-write, not atomic.
        Parallel.For(0, 100_000, _ => { _unsafeCounter++; });
        Parallel.For(0, 100_000, _ => { lock (_gate) _lockCounter++; });
        Parallel.For(0, 100_000, _ => Interlocked.Increment(ref _interlockedCounter));
        Console.WriteLine($"unsafe={_unsafeCounter} (usually < 100000) lock={_lockCounter} interlocked={_interlockedCounter}");

        // Q: Deadlock? Two threads take two locks in opposite order. Fix: always the same order.
        var a = new object(); var b = new object();
        var t1 = Task.Run(() => { lock (a) { Thread.Sleep(50); lock (b) { } } });   // a -> b
        var t2 = Task.Run(() => { lock (a) { Thread.Sleep(50); lock (b) { } } });   // SAME order => safe
        await Task.WhenAll(t1, t2);
        Console.WriteLine("Lock ordering: no deadlock");

        // Q: Limit concurrency (e.g. max 3 DB calls)? SemaphoreSlim.
        var sem = new SemaphoreSlim(3);
        var jobs = Enumerable.Range(1, 6).Select(async i =>
        {
            await sem.WaitAsync();
            try { await Task.Delay(100); } finally { sem.Release(); }
        });
        await Task.WhenAll(jobs);
        Console.WriteLine("SemaphoreSlim: 6 jobs, 3 at a time");

        // Q: Thread-safe collection? ConcurrentDictionary.AddOrUpdate is atomic.
        var words = new ConcurrentDictionary<string, int>();
        Parallel.ForEach(new[] { "a", "b", "a", "c", "a" }, w => words.AddOrUpdate(w, 1, (_, n) => n + 1));
        Console.WriteLine($"ConcurrentDictionary: a={words["a"]}");

        // Q: Cancel long work? CancellationToken (cooperative).
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        try { await Task.Delay(5000, cts.Token); }
        catch (OperationCanceledException) { Console.WriteLine("Cancelled via CancellationToken"); }

        // Q: Producer/consumer? Channel<T>.
        var ch = Channel.CreateBounded<int>(2);
        var producer = Task.Run(async () => { for (int i = 1; i <= 5; i++) await ch.Writer.WriteAsync(i); ch.Writer.Complete(); });
        var consumer = Task.Run(async () => { await foreach (var x in ch.Reader.ReadAllAsync()) Console.Write($"{x} "); });
        await Task.WhenAll(producer, consumer);
        Console.WriteLine("<- producer/consumer");

        // Q: async/await vs threads? await frees the thread during I/O (no thread blocked).
        var sw = System.Diagnostics.Stopwatch.StartNew();
        await Task.WhenAll(Task.Delay(300), Task.Delay(300), Task.Delay(300));
        Console.WriteLine($"3 awaits in parallel took ~{sw.ElapsedMilliseconds} ms (not 900)");
    }
}
