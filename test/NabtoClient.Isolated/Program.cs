using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Nabto.Edge.Client;

// Usage: NabtoClient.Isolated <scenario> [args]
//
// Scenarios which connect to a device read its connection options (JSON) from the environment
// variable NABTO_TEST_OPTIONS.
//
// Exit code 0 means the scenario passed and 1 that it failed, with the reason on stderr. Any other
// exit code means the process crashed, which is what these scenarios are meant to catch.
if (args.Length < 1)
{
    Console.Error.WriteLine("usage: NabtoClient.Isolated <scenario> [args]");
    return 2;
}

try
{
    switch (args[0])
    {
        case "mdns-result-after-compaction": await Scenarios.MdnsResultAfterCompaction(); break;
        case "logger-throws": await Scenarios.LoggerThrows(); break;
        case "get-options-repeated": Scenarios.GetOptionsRepeated(int.Parse(args[1])); break;
        case "concurrent-dispose": await Scenarios.ConcurrentDispose(int.Parse(args[1])); break;
        case "free-order": await Scenarios.FreeOrder(); break;
        case "close-then-dispose": await Scenarios.CloseThenDispose(int.Parse(args[1])); break;
        case "write-during-collections": await Scenarios.WriteDuringCollections(int.Parse(args[1]), int.Parse(args[2])); break;
        default:
            Console.Error.WriteLine($"unknown scenario {args[0]}");
            return 2;
    }
    return 0;
}
catch (Exception e)
{
    Console.Error.WriteLine(e);
    return 1;
}

static class Scenarios
{
    private static readonly TimeSpan ResultTimeout = TimeSpan.FromSeconds(10);

    private static async Task<INabtoConnection> ConnectAsync(INabtoClient client)
    {
        var json = Environment.GetEnvironmentVariable("NABTO_TEST_OPTIONS")
            ?? throw new InvalidOperationException("NABTO_TEST_OPTIONS is not set");
        var options = System.Text.Json.JsonSerializer.Deserialize<ConnectionOptions>(json)
            ?? throw new InvalidOperationException("NABTO_TEST_OPTIONS is null");
        var connection = client.CreateConnection(options with { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        return connection;
    }

    // B1: the SDK wrote each mDNS result pointer into a managed field when a result arrived,
    // after the native call which got the field's address has returned. The scenario makes sure
    // the call is waiting (no cached results left), moves the field with a compacting collection,
    // and then asks the parent for a new device. Its result is written to the old address, so the
    // wrapper reads a stale or freed result: the scenario crashes or never sees the new device.
    public static async Task MdnsResultAfterCompaction()
    {
        using var client = NabtoClient.Create();
        using var stop = new CancellationTokenSource();
        var results = Channel.CreateUnbounded<MdnsResult>();

        // Allocated just before the scan, so what the scan allocates moves when these are collected.
        var garbage = Enumerable.Range(0, 10000).Select(_ => new byte[64]).ToList();
        var scan = Task.Run(async () =>
        {
            try
            {
                await foreach (var r in client.ScanMdnsAsync(cancellationToken: stop.Token))
                {
                    results.Writer.TryWrite(r);
                }
            }
            catch (OperationCanceledException)
            {
            }
        });
        while (await ReadAsync(results.Reader, TimeSpan.FromSeconds(2)) != null)
        {
        }
        GC.KeepAlive(garbage);
        garbage = null;
        for (int i = 0; i < 3; i++)
        {
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        }

        Console.WriteLine("ready");
        var deviceId = Console.ReadLine() ?? throw new Exception("no device id on stdin");
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(20);
        while (true)
        {
            var remaining = deadline - DateTime.UtcNow;
            var result = remaining > TimeSpan.Zero ? await ReadAsync(results.Reader, remaining) : null;
            if (result == null)
            {
                throw new Exception($"no mDNS result for the new device {deviceId}");
            }
            if (result.DeviceId == deviceId)
            {
                break;
            }
        }
        stop.Cancel();
        await scan;
        Console.WriteLine("found");
    }

    private static async Task<T?> ReadAsync<T>(ChannelReader<T> reader, TimeSpan timeout) where T : class
    {
        using var cts = new CancellationTokenSource(timeout);
        try
        {
            return await reader.ReadAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    // B7: an exception from the logger crosses into native code, which terminates the process.
    public static async Task LoggerThrows()
    {
        using var client = NabtoClient.Create(new NabtoClientOptions { LoggerFactory = new ThrowingLoggerFactory() });
        using var connection = await ConnectAsync(client);
        var response = await connection.CoapAsync(CoapMethod.Get, "/hello-world");
        if (response.StatusCode != 205)
        {
            throw new Exception($"unexpected status {response.StatusCode}");
        }
        await connection.CloseAsync();
    }

    // B2: the options string is freed by the marshaller with CoTaskMemFree instead of
    // nabto_client_string_free. On Windows that is a different allocator than the SDK's.
    public static void GetOptionsRepeated(int count)
    {
        using var client = NabtoClient.Create();
        using var connection = client.CreateConnection(new ConnectionOptions { ProductId = "pr-12345678", DeviceId = "de-12345678" });
        for (int i = 0; i < count; i++)
        {
            var options = connection.GetOptions();
            if (options.ProductId != "pr-12345678")
            {
                throw new Exception($"call {i}: unexpected options {options}");
            }
            // Allocate, so heap corruption from the previous call is likely to be noticed.
            _ = new byte[1024];
        }
    }

    // B14: Dispose is not thread-safe, so disposing a connection on several threads while others
    // use it frees the native connection more than once, or while it is being used.
    public static async Task ConcurrentDispose(int rounds)
    {
        using var client = NabtoClient.Create();
        for (int round = 0; round < rounds; round++)
        {
            var connection = await ConnectAsync(client);
            var users = Enumerable.Range(0, 8).Select(_ => Task.Run(async () =>
            {
                while (true)
                {
                    try
                    {
                        await connection.CoapAsync(CoapMethod.Get, "/hello-world");
                    }
                    catch (Exception e) when (e is ObjectDisposedException || e is NabtoException)
                    {
                        return;
                    }
                }
            })).ToArray();
            await Task.Delay(50);
            var disposers = Enumerable.Range(0, 8).Select(_ => Task.Run(() => connection.Dispose())).ToArray();
            await Task.WhenAll(disposers);
            await Task.WhenAll(users);
        }
    }

    // B24: closing a connection ends its event loop, which frees the native listener. Dispose()
    // right after stops the same listener, and can do so while it is being freed.
    public static async Task CloseThenDispose(int rounds)
    {
        using var client = NabtoClient.Create();
        for (int i = 0; i < rounds; i++)
        {
            // Each step is reported, so a scenario which hangs on CI shows which step it hung in.
            var connection = await Step($"round {i}: connect", () => ConnectAsync(client));
            await Step($"round {i}: close", () => connection.CloseAsync());
            await Step($"round {i}: dispose", () => { connection.Dispose(); return Task.CompletedTask; });
        }
    }

    private static async Task Step(string name, Func<Task> step) => await Step(name, async () => { await step(); return true; });

    private static async Task<T> Step<T>(string name, Func<Task<T>> step)
    {
        var started = System.Diagnostics.Stopwatch.StartNew();
        Console.WriteLine($"{DateTime.UtcNow:HH:mm:ss.fff} {name}");
        var result = await step();
        Console.WriteLine($"{DateTime.UtcNow:HH:mm:ss.fff} {name}: done after {started.ElapsedMilliseconds} ms");
        return result;
    }

    // B25: WriteAsync did not use its native buffer after awaiting the write, so in Release builds
    // the buffer could be finalized, and its memory freed, while the SDK was still sending it. The
    // stream device echoes, so the data read back shows whether the buffer was intact.
    public static async Task WriteDuringCollections(int rounds, int size)
    {
        using var client = NabtoClient.Create();
        using var connection = await ConnectAsync(client);
        using var stream = await connection.OpenStreamAsync(42);
        var random = new Random(42);
        for (int round = 0; round < rounds; round++)
        {
            var data = new byte[size];
            random.NextBytes(data);
            var write = stream.WriteAsync(data).AsTask();
            while (!write.IsCompleted)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                // Reuse the freed memory, so a use after free sends different bytes.
                for (int i = 0; i < 16; i++)
                {
                    var garbage = System.Runtime.InteropServices.Marshal.AllocHGlobal(size);
                    unsafe { new Span<byte>((void*)garbage, size).Fill(0xee); }
                    System.Runtime.InteropServices.Marshal.FreeHGlobal(garbage);
                }
            }
            await write;
            var echo = new byte[size];
            await stream.ReadExactlyAsync(echo);
            if (!echo.AsSpan().SequenceEqual(data))
            {
                int first = 0;
                while (echo[first] == data[first]) first++;
                throw new Exception($"round {round}: the echoed data differs from what was written, first at byte {first}");
            }
        }
    }

    // B3 (withdrawn): guards that any free order is safe, as the SDK documents by its tests.
    public static async Task FreeOrder()
    {
        var client = NabtoClient.Create();
        var connection = await ConnectAsync(client);
        // A request, a stream open and a tunnel open in flight when the client is freed.
        var request = connection.CoapAsync(CoapMethod.Get, "/hello-world");
        var stream = connection.OpenStreamAsync(42);
        var tunnel = connection.OpenTcpTunnelAsync("http");
        client.Dispose();
        connection.Dispose();
        try
        {
            await request;
        }
        catch (NabtoException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        try
        {
            (await stream).Dispose();
        }
        catch (NabtoException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        try
        {
            (await tunnel).Dispose();
        }
        catch (NabtoException)
        {
        }
        catch (ObjectDisposedException)
        {
        }

        await CreateAndDropAsync();
        for (int i = 0; i < 5; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task CreateAndDropAsync()
    {
        var client = NabtoClient.Create();
        var connection = await ConnectAsync(client);
        _ = connection.OpenStreamAsync(42).ContinueWith(t => t.Exception, TaskScheduler.Default);
        _ = connection.OpenTcpTunnelAsync("http").ContinueWith(t => t.Exception, TaskScheduler.Default);
        _ = connection.CoapAsync(CoapMethod.Get, "/hello-world").ContinueWith(t => t.Exception, TaskScheduler.Default);
    }

    private sealed class ThrowingLoggerFactory : ILoggerFactory
    {
        public ILogger CreateLogger(string categoryName) => new ThrowingLogger();

        public void AddProvider(ILoggerProvider provider) => throw new NotSupportedException();

        public void Dispose()
        {
        }
    }

    private sealed class ThrowingLogger : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            throw new InvalidOperationException("logger failure (expected by the test)");
        }
    }
}
