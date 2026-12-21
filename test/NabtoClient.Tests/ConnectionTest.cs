using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;


namespace Nabto.Edge.Client.Tests;


public class ConnectionTest
{

    [Fact]
    public void createDestroyConnection()
    {
        var client = NabtoClient.Create();
        for (int i = 0; i < 100; i++)
        {
            var connection = client.CreateConnection(new ConnectionOptions());
        }
    }

    [Fact]
    public void InvalidOptionThrowsArgumentException()
    {
        using var client = NabtoClient.Create();
        Assert.Throws<ArgumentException>(() => client.CreateConnection(new ConnectionOptions { PrivateKey = "not a private key" }));
        using var connection = client.CreateConnection(new ConnectionOptions());
        Assert.Throws<ArgumentException>(() => connection.UpdateOptions(new ConnectionOptions { PrivateKey = "not a private key" }));
    }

    [Fact]
    public async Task ConnectFails()
    {
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());
        var exception = await Assert.ThrowsAsync<NabtoException>(() => connection.ConnectAsync());
        Assert.Equal(NabtoErrorCode.InvalidState, exception.Error);
    }

    [Fact]
    public async Task ConnectNoChannelsException()
    {
        var client = NabtoClient.Create();
        var device = TestDevices.GetCoapDevice();
        device.DeviceId = "foo";
        var connection = client.CreateConnection(new ConnectionOptions());
        connection.UpdateOptions(device.GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        var exception = await Assert.ThrowsAsync<NabtoException>(() => connection.ConnectAsync());
        Assert.Equal(NabtoErrorCode.NoChannels, exception.Error);
    }

    [Fact]
    public async Task GetConnectionType()
    {
        var client = NabtoClient.Create();

        // using var loggerFactory = LoggerFactory.Create (builder => builder.AddConsole().AddDebug().SetMinimumLevel(LogLevel.Trace));
        // var logger = loggerFactory.CreateLogger<NabtoClient>();
        // client.SetLogger(logger);

        var connection = client.CreateConnection(new ConnectionOptions());
        var device = TestDevices.GetCoapDevice();
        device.Local = false;
        device.P2p = false;
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        connection.UpdateOptions(device.GetConnectOptions());

        var serializerOptions = new JsonSerializerOptions { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
        var options = device.GetConnectOptions();
        string jsonString = JsonSerializer.Serialize(options, serializerOptions);
        //        Console.WriteLine("Connection.options: {0}", jsonString);

        await connection.ConnectAsync();
        var type = connection.GetConnectionType();
        Assert.Equal(ConnectionType.Relay, type);
    }


    [Fact]
    public async Task ConnectOk()
    {
        var client = NabtoClient.Create();

        //using var loggerFactory = LoggerFactory.Create (builder => builder.AddConsole());
        //var logger = loggerFactory.CreateLogger<NabtoClient>();
        //client.SetLogger(logger);

        var connection = client.CreateConnection(new ConnectionOptions());
        var device = TestDevices.GetCoapDevice();
        connection.UpdateOptions(device.GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        var deviceFingerprint = connection.GetDeviceFingerprint();
        Assert.Equal(deviceFingerprint, device.Fingerprint);
    }

    [Fact]
    public async Task AsyncClose()
    {
        var client = NabtoClient.Create();

        //using var loggerFactory = LoggerFactory.Create (builder => builder.AddConsole());
        //var logger = loggerFactory.CreateLogger<NabtoClient>();
        //client.SetLogger(logger);

        var connection = client.CreateConnection(new ConnectionOptions());
        var device = TestDevices.GetCoapDevice();
        connection.UpdateOptions(device.GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        await connection.CloseAsync();
    }

    [Fact]
    public async Task TestConnectionEvents()
    {
        var connected = new TaskCompletionSource<bool>();
        var closed = new TaskCompletionSource<bool>();
        var client = NabtoClient.Create();
        //using var loggerFactory = LoggerFactory.Create (builder => builder.AddConsole().AddDebug().SetMinimumLevel(LogLevel.Trace));
        //var logger = loggerFactory.CreateLogger<NabtoClient>();
        //client.SetLogger(logger);
        var connection = client.CreateConnection(new ConnectionOptions());
        connection.StateChanged += ((_, args) =>
        {
            var e = args.Event;
            //Console.WriteLine("event {0}", e);
            if (e == ConnectionEvent.Connected) { connected.SetResult(true); } else if (e == ConnectionEvent.Closed) { closed.SetResult(true); }
        });
        var device = TestDevices.GetCoapDevice();
        connection.UpdateOptions(device.GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        await connection.CloseAsync();
        Assert.True(await connected.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.True(await closed.Task.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task TestPasswordAuthenticate()
    {
        var connected = new TaskCompletionSource<bool>();
        var closed = new TaskCompletionSource<bool>();
        var client = NabtoClient.Create();
        //using var loggerFactory = LoggerFactory.Create (builder => builder.AddConsole().AddDebug().SetMinimumLevel(LogLevel.Trace));
        //var logger = loggerFactory.CreateLogger<NabtoClient>();
        //client.SetLogger(logger);
        var connection = client.CreateConnection(new ConnectionOptions());
        var device = TestDevices.GetPasswordAuthenticateDevice();
        connection.UpdateOptions(device.GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        Assert.NotNull(device.Password);
        await connection.PasswordAuthenticateAsync("", device.Password);
        await connection.CloseAsync();
    }

    [Fact]
    public void TestSyncDispose()
    {
        var client = NabtoClient.Create();
        using (var connection = client.CreateConnection(new ConnectionOptions()))
        {
            // todo: use a mock framework and inject the nabto resources as dependencies to actually test; for now just put a breakpoint in the dispose impl 
            //            Console.WriteLine("Invoking Dispose after this line");
        }
    }

    [Fact]
    public async Task TestAsyncDispose()
    {
        var client = NabtoClient.Create();
        await using (var connection = client.CreateConnection(new ConnectionOptions()))
        {
            // todo: use a mock framework and inject the nabto resources as dependencies to actually test; for now just put a breakpoint in the dispose impl
            //            Console.WriteLine("Invoking AsyncDispose after this line");
        }
    }

    [Fact]
    public void TestSyncDoubleDisposeOk()
    {
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());

        connection.Dispose();

        Exception ex = Record.Exception(() => connection.Dispose());
        Assert.Null(ex);
    }

    [Fact]
    public async Task TestAsyncDoubleDisposalOk()
    {
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());

        await connection.DisposeAsync();

        Exception ex = await Record.ExceptionAsync(async () => await connection.DisposeAsync());
        Assert.Null(ex);
    }

    [Fact]
    public async Task GracefullyHandleDisposeClientBeforeConnect()
    {
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());
        var device = TestDevices.GetCoapDevice();
        connection.UpdateOptions(device.GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });

        await client.DisposeAsync();
        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await connection.ConnectAsync());
    }

    [Fact]
    public async Task GracefullyHandleDisposeClientBeforeCoapRequest()
    {
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());
        var device = TestDevices.GetCoapDevice();
        connection.UpdateOptions(device.GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        await client.DisposeAsync();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => connection.CoapAsync(CoapMethod.Get, "/hello-world"));
    }

    [Fact]
    public void TestGetOptions()
    {
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());
        var uid = Guid.NewGuid().ToString();
        connection.UpdateOptions(new ConnectionOptions { AppName = uid });
        var options = connection.GetOptions();
        Assert.Equal(options.AppName, uid);
    }

    [Fact]
    public async Task TestConnectNotAttached()
    {
        var waitingForAttach = false;
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());
        connection.StateChanged += ((_, args) =>
        {
            var e = args.Event;
            if (e == ConnectionEvent.WaitingForAttach) { waitingForAttach = true; }
        });
        connection.UpdateOptions(TestDevices.GetNotAttachedDevice().GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        var ex = await Assert.ThrowsAsync<NabtoException>(() => connection.ConnectAsync());
        Assert.Equal(NabtoErrorCode.NoChannels, ex.Error);
        Assert.Equal(NabtoErrorCode.NotAttached, connection.ChannelErrors.Remote);
        Assert.False(waitingForAttach);
    }

    [Fact]
    public async Task TestConnectWaitingForAttach()
    {
        var waitingForAttach = new TaskCompletionSource<bool>();
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());
        connection.StateChanged += ((_, args) =>
        {
            var e = args.Event;
            if (e == ConnectionEvent.WaitingForAttach) { waitingForAttach.TrySetResult(true); }
        });
        connection.UpdateOptions(TestDevices.GetNotAttachedDevice().GetConnectOptions());
        // The event is emitted when the basestation reports that the device is not attached, which can
        // take a while on a cold start, so do not race it against a short connect timeout.
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey(), IgnoreDeviceNotAttached = true, ConnectTimeout = 30000 });
        using var cts = new CancellationTokenSource();
        var connectTask = connection.ConnectAsync(cts.Token);
        Assert.True(await waitingForAttach.Task.WaitAsync(TimeSpan.FromSeconds(20)));
        cts.Cancel();
        var ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => connectTask);
        Assert.Equal(cts.Token, ex.CancellationToken);
        // Cancelling stopped the connection.
        var coapEx = await Assert.ThrowsAsync<NabtoException>(() => connection.CoapAsync(CoapMethod.Get, "/hello-world"));
        Assert.Equal(NabtoErrorCode.Stopped, coapEx.Error);
    }

    [Fact]
    public async Task TestConnectWaitingForAttachTimeout()
    {
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());
        connection.UpdateOptions(TestDevices.GetNotAttachedDevice().GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey(), IgnoreDeviceNotAttached = true, ConnectTimeout = 2000 });
        var ex = await Assert.ThrowsAsync<NabtoException>(() => connection.ConnectAsync());
        Assert.Equal(NabtoErrorCode.Timeout, ex.Error);
    }

    [Fact]
    public async Task TestGetDirectCandidatesChannelErrorCode()
    {
        // Direct candidates are not enabled, so the channel is never used.
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());
        var device = TestDevices.GetCoapDevice();
        connection.UpdateOptions(device.GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        Assert.Equal(NabtoErrorCode.None, connection.ChannelErrors.DirectCandidates);
        await connection.CloseAsync();
    }

    [Fact]
    public void TestGetOptionsAttachAndTimeouts()
    {
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());
        connection.UpdateOptions(new ConnectionOptions { IgnoreDeviceNotAttached = true, ConnectTimeout = 4242, MdnsTimeout = 1234 });
        var options = connection.GetOptions();
        Assert.True(options.IgnoreDeviceNotAttached);
        Assert.Equal(4242, options.ConnectTimeout);
        Assert.Equal(1234, options.MdnsTimeout);
    }

    [Fact]
    public void CreateWithOptions()
    {
        using var client = NabtoClient.Create();
        using var connection = client.CreateConnection(new ConnectionOptions { ProductId = "pr-12345678", DeviceId = "de-12345678" });
        connection.UpdateOptions(new ConnectionOptions { AppName = "app" });
        var options = connection.GetOptions();
        Assert.Equal("pr-12345678", options.ProductId);
        Assert.Equal("de-12345678", options.DeviceId);
        Assert.Equal("app", options.AppName);
    }

    [Fact]
    public void OptionsAsJson()
    {
        using var client = NabtoClient.Create();
        using var connection = client.CreateConnection(new ConnectionOptions { ProductId = "pr-12345678" });
        connection.UpdateOptions("{\"DeviceId\": \"de-12345678\"}");
        var options = JsonDocument.Parse(connection.GetOptionsAsJson()).RootElement;
        Assert.Equal("pr-12345678", options.GetProperty("ProductId").GetString());
        Assert.Equal("de-12345678", options.GetProperty("DeviceId").GetString());
        Assert.Equal("de-12345678", connection.GetOptions().DeviceId);
    }

    [Fact]
    public void InvalidJsonOptions()
    {
        using var client = NabtoClient.Create();
        using var connection = client.CreateConnection(new ConnectionOptions());
        Assert.Throws<ArgumentException>(() => connection.UpdateOptions("not json"));
        Assert.Throws<ArgumentException>(() => connection.UpdateOptions("{\"NoSuchOption\": 1}"));
    }

    // Reads events until Closed. The listener is created before this returns, so no event after the
    // call is missed.
    private static async Task<List<ConnectionEvent>> ReadUntilClosedAsync(IAsyncEnumerable<ConnectionEvent> events)
    {
        var result = new List<ConnectionEvent>();
        await foreach (var e in events)
        {
            result.Add(e);
            if (e == ConnectionEvent.Closed)
            {
                break;
            }
        }
        return result;
    }

    [Fact]
    public async Task TwoEventReadersGetTheSameEvents()
    {
        using var client = NabtoClient.Create();
        using var connection = client.CreateConnection(TestDevices.GetCoapDevice().GetConnectOptions() with { PrivateKey = client.CreatePrivateKey() });
        var first = ReadUntilClosedAsync(connection.ReadEventsAsync());
        var second = ReadUntilClosedAsync(connection.ReadEventsAsync());
        await connection.ConnectAsync();
        await connection.CloseAsync();
        var timeout = Task.Delay(TimeSpan.FromSeconds(10));
        Assert.NotSame(timeout, await Task.WhenAny(Task.WhenAll(first, second), timeout));
        Assert.Equal(new[] { ConnectionEvent.Connected, ConnectionEvent.Closed }, (await first).Where(e => e != ConnectionEvent.ChannelChanged));
        Assert.Equal(await first, await second);
    }

    [Fact]
    public async Task CancelReadingEvents()
    {
        using var client = NabtoClient.Create();
        using var connection = client.CreateConnection(new ConnectionOptions());
        using var cts = new CancellationTokenSource();
        var reading = ReadUntilClosedAsync(connection.ReadEventsAsync(cts.Token));
        cts.Cancel();
        var ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => reading);
        Assert.Equal(cts.Token, ex.CancellationToken);
    }

    [Fact]
    public async Task EventsEndWhenTheConnectionIsDisposed()
    {
        using var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());
        var reading = ReadUntilClosedAsync(connection.ReadEventsAsync());
        connection.Dispose();
        var timeout = Task.Delay(TimeSpan.FromSeconds(10));
        Assert.Same(reading, await Task.WhenAny(reading, timeout));
        Assert.Empty(await reading);
    }

    [Fact]
    public async Task EventsEndWhenTheClientIsDisposedBetweenEvents()
    {
        var client = NabtoClient.Create();
        using var connection = client.CreateConnection(TestDevices.GetCoapDevice().GetConnectOptions() with { PrivateKey = client.CreatePrivateKey() });
        var events = new List<ConnectionEvent>();
        var connected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reading = Task.Run(async () =>
        {
            await foreach (var e in connection.ReadEventsAsync())
            {
                events.Add(e);
                // Disposed while the consumer handles an event, before the next one is requested.
                await connected.Task;
                client.Dispose();
            }
        });
        await connection.ConnectAsync();
        connected.SetResult();
        await reading.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(new[] { ConnectionEvent.Connected }, events);
    }

    [Fact]
    public async Task NullArgumentsAreRejectedBeforeTheSdk()
    {
        using var client = NabtoClient.Create();
        using var connection = client.CreateConnection(new ConnectionOptions());
        await Assert.ThrowsAsync<ArgumentNullException>(() => connection.PasswordAuthenticateAsync(null!, "p"));
        await Assert.ThrowsAsync<ArgumentNullException>(() => connection.PasswordAuthenticateAsync("u", null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => connection.CoapAsync(CoapMethod.Get, null!));
    }
}
