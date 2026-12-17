using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Nabto.Edge.Client.Impl;

namespace Nabto.Edge.Client.Tests;

// One test per finding of the December 2026 code review (IDs as in the redesign plan). Tests for
// findings which are not fixed yet use [KnownFailingFact]. Scenarios which crash the process when
// the bug is present run in a child process (NabtoClient.Isolated).

[Trait("Category", "Regression")]
public class RegressionTest
{
    private const int Timeout = 120000;

    private static async Task<INabtoConnection> ConnectAsync(INabtoClient client, TestDevice device)
    {
        var connection = client.CreateConnection(new ConnectionOptions());
        connection.UpdateOptions(device.GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        return connection;
    }

    [Fact]
    [Trait("Regression", "B1")]
    public async Task MdnsResultArrivesAfterCompaction()
    {
        // Like MdnsTest.TestMdnsScan: macOS Local Network privacy blocks multicast on the GitHub
        // macOS runners, so this is opt in there.
        if (OperatingSystem.IsMacOS() && Environment.GetEnvironmentVariable("NABTO_TEST_LOCAL_MDNS_DEVICE") != "1")
        {
            return;
        }
        TestDeviceRunner? device = null;
        try
        {
            // The new device is started once the scenario has moved its result field.
            var output = await IsolatedScenario.RunAsync("mdns-result-after-compaction", Array.Empty<string>(),
                respond: line =>
                {
                    if (line != "ready")
                    {
                        return null;
                    }
                    device = new TestDeviceRunner();
                    return device.DeviceId;
                });
            Assert.Contains("found", output);
        }
        finally
        {
            device?.Dispose();
        }
    }

    [Fact(Timeout = Timeout)]
    [Trait("Regression", "B2")]
    public async Task GetOptionsRepeatedly()
    {
        // The wrong allocator only matters on Windows, and even there corruption may go unnoticed,
        // so this is a guard; the fix is verified by review (no "out string" marshalling).
        await IsolatedScenario.RunAsync("get-options-repeated", new[] { "1000" });
    }

    [Fact(Timeout = Timeout)]
    [Trait("Regression", "B3")]
    public async Task AnyFreeOrderIsSafe()
    {
        await IsolatedScenario.RunAsync("free-order", Array.Empty<string>(), TestDevices.GetCoapDevice().GetConnectOptions());
    }

    [Fact]
    [Trait("Regression", "B5")]
    public async Task CoapRequestKeepsItsConnectionAlive()
    {
        using var client = NabtoClient.Create();
        var request = StartRequestOnDroppedConnectionAsync(client);
        // Give the garbage collector every chance to collect and finalize the connection while the
        // request runs. Without the fix it does, which stops the connection, and the request fails
        // with STOPPED. With the fix the request keeps its connection alive, so the connection must
        // not be required to go.
        for (int i = 0; i < 5; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Task.Delay(100);
        }

        var response = await request;
        Assert.Equal(205, response.StatusCode);
    }

    // Starts a request on a connection which is referenced by nothing else, so the garbage
    // collector may collect (and finalize) the connection while the request still needs it.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<CoapResponse> StartRequestOnDroppedConnectionAsync(INabtoClient client)
    {
        var connection = await ConnectAsync(client, TestDevices.GetCoapDevice());
        return await connection.CoapAsync(CoapMethod.Get, "/hello-world");
    }

    [Fact]
    [Trait("Regression", "B7")]
    public async Task LoggerExceptionDoesNotEndTheProcess()
    {
        await IsolatedScenario.RunAsync("logger-throws", Array.Empty<string>(), TestDevices.GetCoapDevice().GetConnectOptions());
    }

    [Fact]
    [Trait("Regression", "B8")]
    public async Task ConnectionEventsContinueAfterHandlerThrows()
    {
        using var client = NabtoClient.Create();
        using var connection = client.CreateConnection(new ConnectionOptions());
        connection.UpdateOptions(TestDevices.GetCoapDevice().GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.StateChanged += (_, args) =>
        {
            var e = args.Event;
            if (e == ConnectionEvent.Connected)
            {
                throw new InvalidOperationException("event handler failure (expected by the test)");
            }
            if (e == ConnectionEvent.Closed)
            {
                closed.TrySetResult();
            }
        };
        await connection.ConnectAsync();
        await connection.CloseAsync();
        Assert.True(await Task.WhenAny(closed.Task, Task.Delay(TimeSpan.FromSeconds(10))) == closed.Task,
            "The Closed event was not delivered after a handler threw on Connected");
    }

    [Fact]
    [Trait("Regression", "B10")]
    public async Task EmptyCoapPayload()
    {
        using var client = NabtoClient.Create();
        using var connection = await ConnectAsync(client, TestDevices.GetCoapDevice());
        var response = await connection.CoapAsync(CoapMethod.Get, "/hello-world", Array.Empty<byte>(), CoapContentFormat.TextPlain);
        Assert.Equal(205, response.StatusCode);
    }

    [Fact]
    [Trait("Regression", "B14")]
    public async Task ConcurrentDisposeOfAConnectionInUse()
    {
        await IsolatedScenario.RunAsync("concurrent-dispose", new[] { "10" }, TestDevices.GetCoapDevice().GetConnectOptions());
    }

    [Fact]
    [Trait("Regression", "B24")]
    public async Task DisposeRightAfterClose()
    {
        await IsolatedScenario.RunAsync("close-then-dispose", new[] { "30" }, TestDevices.GetCoapDevice().GetConnectOptions());
    }

    [Fact]
    [Trait("Regression", "B25")]
    public async Task WriteBufferSurvivesCollections()
    {
        // Only Release builds end the buffer's lifetime early, so only they can show the bug.
        await IsolatedScenario.RunAsync("write-during-collections", new[] { "5", "200000" }, TestDevices.GetStreamDevice().GetConnectOptions());
    }

    [Fact]
    [Trait("Regression", "B15")]
    public async Task LoggerOnlyReceivesEnabledLevels()
    {
        var logger = new RecordingLogger(LogLevel.Warning);
        using var client = NabtoClient.Create(new NabtoClientOptions { LoggerFactory = new TestLoggerFactory(logger) });
        using var connection = await ConnectAsync(client, TestDevices.GetCoapDevice());
        await connection.CloseAsync();
        Assert.Equal(0, logger.DisabledLevelCalls);
    }

    [Fact]
    [Trait("Regression", "B28")]
    public async Task ThrowingLoggerDoesNotReplaceStopped()
    {
        // An operation on a stopped client logs at debug level when it ends; a throwing logger
        // must not keep it from ending with STOPPED.
        using var client = NabtoClient.Create(new NabtoClientOptions { LoggerFactory = new TestLoggerFactory(new ThrowingLogger()) });
        using var connection = client.CreateConnection(new ConnectionOptions());
        connection.UpdateOptions(TestDevices.GetCoapDevice().GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        client.Stop();
        var ex = await Assert.ThrowsAsync<NabtoException>(() => connection.ConnectAsync());
        Assert.Equal(NabtoErrorCode.Stopped, ex.Error);
    }

    [Fact]
    [Trait("Regression", "L3")]
    public void InvalidArgumentHasAMessage()
    {
        // INVALID_ARGUMENT became an ArgumentException without a message or the SDK error.
        using var client = NabtoClient.Create();
        using var connection = client.CreateConnection(new ConnectionOptions());
        var ex = Assert.Throws<ArgumentException>(() => connection.UpdateOptions(new ConnectionOptions { PrivateKey = "not a private key" }));
        Assert.False(string.IsNullOrWhiteSpace(ex.Message));
        var inner = Assert.IsType<NabtoException>(ex.InnerException);
        Assert.Equal(NabtoErrorCode.InvalidArgument, inner.Error);
    }

    [Fact]
    [Trait("Regression", "B12")]
    public void ErrorCodesAreAnEnum()
    {
        // The error codes were mutable public static int fields. A test double can still create an
        // exception for a code, and gets the SDK's message and native value.
        var ex = new NabtoException(NabtoErrorCode.NoData);
        Assert.Equal(NabtoErrorCode.NoData, ex.Error);
        Assert.Equal(NabtoErrorCode.NoData, ErrorCodes.ToPublic(ex.NativeErrorCode));
        Assert.False(string.IsNullOrWhiteSpace(ex.Message));
        Assert.IsAssignableFrom<NabtoEdgeException>(ex);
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

    private sealed class RecordingLogger : ILogger
    {
        private readonly LogLevel _minimum;
        private int _disabledLevelCalls;

        public RecordingLogger(LogLevel minimum)
        {
            _minimum = minimum;
        }

        public int DisabledLevelCalls => _disabledLevelCalls;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= _minimum;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                Interlocked.Increment(ref _disabledLevelCalls);
            }
        }
    }
}

// Leak tests: they compare the global live-object counts, so they run alone.
[Trait("Category", "Regression")]
[Collection(LiveNativeObjectsCollection.Name)]
public class LeakRegressionTest
{
    [Fact]
    [Trait("Regression", "B4")]
    public async Task FuturesAreFreedWithoutGarbageCollection()
    {
        LiveNativeObjectsAssert.CollectGarbage();
        var baseline = LiveNativeObjects.Handles;
        using (var client = NabtoClient.Create())
        {
            using var connection = client.CreateConnection(new ConnectionOptions());
            connection.UpdateOptions(TestDevices.GetCoapDevice().GetConnectOptions());
            connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
            await connection.ConnectAsync();
            for (int i = 0; i < 3; i++)
            {
                await connection.CoapAsync(CoapMethod.Get, "/hello-world");
            }
            await connection.CloseAsync();
        }
        await LiveNativeObjectsAssert.HandlesFreedAsync(baseline);
    }

    [Fact]
    [Trait("Regression", "B9")]
    public async Task StreamWritesDoNotLeakNativeMemory()
    {
        LiveNativeObjectsAssert.CollectGarbage();
        var baseline = LiveNativeObjects.MemoryBlocks;
        using (var client = NabtoClient.Create())
        {
            using var connection = client.CreateConnection(new ConnectionOptions());
            connection.UpdateOptions(TestDevices.GetStreamDevice().GetConnectOptions());
            connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
            await connection.ConnectAsync();
            using var stream = await connection.OpenStreamAsync(42);
            var data = System.Text.Encoding.UTF8.GetBytes("hello");
            for (int i = 0; i < 100; i++)
            {
                await stream.WriteAsync(data);
            }
            await stream.CloseAsync();
        }
        // Memory which is freed by a finalizer is not a leak here. The connection's event listener
        // frees its slot a moment after the connection is disposed, so wait for that.
        await LiveNativeObjectsAssert.MemoryFreedAsync(baseline);
    }

    [Fact]
    public async Task StoppedMdnsScansAreFreed()
    {
        LiveNativeObjectsAssert.CollectGarbage();
        var handles = LiveNativeObjects.Handles;
        var memory = LiveNativeObjects.MemoryBlocks;
        using (var client = NabtoClient.Create())
        {
            for (int i = 0; i < 5; i++)
            {
                // Leaving the enumeration early, and cancelling it.
                using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
                try
                {
                    await foreach (var _ in client.ScanMdnsAsync(cancellationToken: cts.Token))
                    {
                        break;
                    }
                }
                catch (OperationCanceledException)
                {
                }
            }
        }
        await LiveNativeObjectsAssert.HandlesFreedAsync(handles);
        await LiveNativeObjectsAssert.MemoryFreedAsync(memory);
    }

    [Fact]
    public async Task StreamDisposedDuringAReadIsFreed()
    {
        // The SDK writes the length of the aborted read after the stream is freed, so the stream's
        // read length slot must outlive the read, and still be freed afterwards.
        LiveNativeObjectsAssert.CollectGarbage();
        var handles = LiveNativeObjects.Handles;
        var memory = LiveNativeObjects.MemoryBlocks;
        using (var client = NabtoClient.Create())
        {
            using var connection = client.CreateConnection(TestDevices.GetStreamDevice().GetConnectOptions() with { PrivateKey = client.CreatePrivateKey() });
            await connection.ConnectAsync();
            for (int i = 0; i < 10; i++)
            {
                var stream = await connection.OpenStreamAsync(42);
                var read = stream.ReadAsync(new byte[42]).AsTask();
                stream.Dispose();
                var ex = await Assert.ThrowsAsync<NabtoException>(() => read);
                Assert.Equal(NabtoErrorCode.Stopped, ex.Error);
            }
            await connection.CloseAsync();
        }
        await LiveNativeObjectsAssert.HandlesFreedAsync(handles);
        await LiveNativeObjectsAssert.MemoryFreedAsync(memory);
    }
}
