using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Nabto.Edge.Client.Tests;

// DisposeAsync closes gracefully and never throws; Dispose stops at once. Whether a close was made
// is seen in the SDK's trace log, which names each API call.
[Collection(LocalPortsCollection.Name)]
public class TeardownTest
{
    private sealed class MessageLogger : ILogger
    {
        public ConcurrentQueue<string> Messages { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Messages.Enqueue(formatter(state, exception));
        }

        public bool Called(string apiFunction) => Messages.Any(m => m.Contains(apiFunction));
    }

    private static (INabtoClient, MessageLogger) CreateClient()
    {
        var logger = new MessageLogger();
        var client = NabtoClient.Create(new NabtoClientOptions { LoggerFactory = new TestLoggerFactory(logger) });
        return (client, logger);
    }

    private static async Task<INabtoConnection> ConnectAsync(INabtoClient client, TestDevice device)
    {
        var connection = client.CreateConnection(device.GetConnectOptions() with { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        return connection;
    }

    [Fact]
    public async Task DisposeAsyncClosesAConnectedConnection()
    {
        var (client, logger) = CreateClient();
        using var _ = client;
        var connection = await ConnectAsync(client, TestDevices.GetCoapDevice());
        await connection.DisposeAsync();
        Assert.True(logger.Called("nabto_client_connection_close"));
        await Assert.ThrowsAsync<ObjectDisposedException>(() => connection.CoapAsync(CoapMethod.Get, "/hello-world"));
        await connection.DisposeAsync();
    }

    [Fact]
    public async Task DisposeStopsAConnectedConnection()
    {
        var (client, logger) = CreateClient();
        using var _ = client;
        var connection = await ConnectAsync(client, TestDevices.GetCoapDevice());
        connection.Dispose();
        Assert.False(logger.Called("nabto_client_connection_close"));
        Assert.True(logger.Called("nabto_client_connection_stop"));
    }

    [Fact]
    public async Task DisposeAsyncOfAConnectionWhichIsNotConnected()
    {
        using var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());
        await connection.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Throws<ObjectDisposedException>(() => connection.GetConnectionType());
    }

    [Fact]
    public async Task DisposeAsyncAfterTheClientIsDisposed()
    {
        var client = NabtoClient.Create();
        var connection = await ConnectAsync(client, TestDevices.GetCoapDevice());
        var stream = await (await ConnectAsync(client, TestDevices.GetStreamDevice())).OpenStreamAsync(42);
        client.Dispose();
        await stream.DisposeAsync();
        await connection.DisposeAsync();
    }

    [Fact]
    public async Task DisposeAsyncDuringAPendingConnect()
    {
        using var client = NabtoClient.Create();
        var connection = client.CreateConnection(TestDevices.GetNotAttachedDevice().GetConnectOptions() with
        {
            PrivateKey = client.CreatePrivateKey(),
            IgnoreDeviceNotAttached = true,
            ConnectTimeout = 60000,
        });
        var connect = connection.ConnectAsync();
        await Task.Delay(500);
        await connection.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        var ex = await Assert.ThrowsAsync<NabtoException>(() => connect);
        Assert.Equal(NabtoErrorCode.Stopped, ex.Error);
    }

    [Fact]
    public async Task DisposeAsyncClosesAStream()
    {
        var (client, logger) = CreateClient();
        using var _ = client;
        await using var connection = await ConnectAsync(client, TestDevices.GetStreamDevice());
        var stream = await connection.OpenStreamAsync(42);
        await stream.WriteAsync(new byte[] { 1, 2, 3 });
        await stream.DisposeAsync();
        Assert.True(logger.Called("nabto_client_stream_close"));
        await Assert.ThrowsAsync<ObjectDisposedException>(() => stream.ReadAsync(new byte[1]).AsTask());
    }

    [Fact]
    public async Task DisposeAsyncOfAStreamWithAPendingRead()
    {
        await using var client = NabtoClient.Create();
        await using var connection = await ConnectAsync(client, TestDevices.GetStreamDevice());
        var stream = await connection.OpenStreamAsync(42);
        var read = stream.ReadAsync(new byte[42]).AsTask();
        await stream.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        // The device ends its direction when ours is closed, or the dispose stops the stream.
        try
        {
            Assert.Equal(0, await read);
        }
        catch (NabtoException e)
        {
            Assert.Equal(NabtoErrorCode.Stopped, e.Error);
        }
    }

    [Fact]
    public async Task DisposeAsyncOfAStreamWithAPendingWrite()
    {
        var data = new byte[8 * 1024 * 1024];
        await using var client = NabtoClient.Create();
        await using var connection = await ConnectAsync(client, TestDevices.GetStreamDevice());
        var stream = await connection.OpenStreamAsync(42);
        // Nothing reads the echo, so the write takes a while; the close can't run beside it, so the
        // dispose stops the stream.
        var write = stream.WriteAsync(data).AsTask();
        await stream.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        var ex = await Assert.ThrowsAsync<NabtoException>(() => write);
        Assert.Equal(NabtoErrorCode.Stopped, ex.Error);
    }

    [Fact]
    public async Task DisposingAConnectionEndsItsStreams()
    {
        await using var client = NabtoClient.Create();
        var connection = await ConnectAsync(client, TestDevices.GetStreamDevice());
        await using var stream = await connection.OpenStreamAsync(42);
        var read = stream.ReadAsync(new byte[42]).AsTask();
        connection.Dispose();
        await Assert.ThrowsAnyAsync<NabtoException>(() => read.WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task DisposeAsyncClosesATunnel()
    {
        var (client, logger) = CreateClient();
        using var _ = client;
        await using var connection = await ConnectAsync(client, TestDevices.GetTcpTunnelDevice());
        var tunnel = await connection.OpenTcpTunnelAsync("http");
        await tunnel.DisposeAsync();
        Assert.True(logger.Called("nabto_client_tcp_tunnel_close"));
        await TcpTunnelTest.AssertStopsListeningAsync(tunnel.LocalPort);
    }

    [Fact]
    public async Task ACloseWhichTakesTooLongIsCancelled()
    {
        // A close which only ends when it is cancelled, like a close on a link which died.
        using var client = NabtoClient.Create();
        var target = new DisposeCounter();
        CancellationToken closeToken = default;
        var started = System.Diagnostics.Stopwatch.StartNew();
        await Impl.Teardown.CloseThenDisposeAsync((Impl.NabtoClientImpl)client, "test", async ct =>
        {
            closeToken = ct;
            await Task.Delay(Timeout.Infinite, ct);
        }, target, TimeSpan.FromMilliseconds(200));
        Assert.True(closeToken.IsCancellationRequested);
        Assert.Equal(1, target.Count);
        Assert.InRange(started.Elapsed, TimeSpan.FromMilliseconds(150), TimeSpan.FromSeconds(10));
    }

    private sealed class DisposeCounter : IDisposable
    {
        public int Count { get; private set; }

        public void Dispose() => Count++;
    }
}
