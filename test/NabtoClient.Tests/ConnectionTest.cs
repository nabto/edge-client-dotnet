using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;


namespace Nabto.Edge.Client.Tests;


public class ConnectionTest
{

    [Fact]
    public void createDestroyConnection()
    {
        var client = INabtoClient.Create();
        for (int i = 0; i < 100; i++)
        {
            var connection = client.CreateConnection();
        }
    }

    [Fact]
    public void InvalidFormattedJsonToConnectOptionsThrowsArgumentException()
    {
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();
        var ex = Assert.Throws<ArgumentException>(() => connection.SetOptions("Invalid json"));
    }

    [Fact]
    public async Task ConnectFails()
    {
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();
        var exception = await Assert.ThrowsAsync<NabtoException>(() => connection.ConnectAsync());
        Assert.Equal(NabtoClientError.INVALID_STATE, exception.ErrorCode);
    }

    [Fact]
    public async Task ConnectNoChannelsException()
    {
        var client = INabtoClient.Create();
        var device = TestDevices.GetCoapDevice();
        device.DeviceId = "foo";
        var connection = client.CreateConnection();
        connection.SetOptions(device.GetConnectOptions());
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        var exception = await Assert.ThrowsAsync<NabtoException>(() => connection.ConnectAsync());
        Assert.Equal(NabtoClientError.NO_CHANNELS, exception.ErrorCode);
    }

    [Fact]
    public async Task GetConnectionType()
    {
        var client = INabtoClient.Create();

        // using var loggerFactory = LoggerFactory.Create (builder => builder.AddConsole().AddDebug().SetMinimumLevel(LogLevel.Trace));
        // var logger = loggerFactory.CreateLogger<NabtoClient>();
        // client.SetLogger(logger);

        var connection = client.CreateConnection();
        var device = TestDevices.GetCoapDevice();
        device.Local = false;
        device.P2p = false;
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        connection.SetOptions(device.GetConnectOptions());

        var serializerOptions = new JsonSerializerOptions { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
        var options = device.GetConnectOptions();
        string jsonString = JsonSerializer.Serialize(options, serializerOptions);
        //        Console.WriteLine("Connection.options: {0}", jsonString);

        await connection.ConnectAsync();
        var type = connection.GetConnectionType();
        Assert.Equal(IConnection.ConnectionType.Relay, type);
    }


    [Fact]
    public async Task ConnectOk()
    {
        var client = INabtoClient.Create();

        //using var loggerFactory = LoggerFactory.Create (builder => builder.AddConsole());
        //var logger = loggerFactory.CreateLogger<NabtoClient>();
        //client.SetLogger(logger);

        var connection = client.CreateConnection();
        var device = TestDevices.GetCoapDevice();
        connection.SetOptions(device.GetConnectOptions());
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        var deviceFingerprint = connection.GetDeviceFingerprint();
        Assert.Equal(deviceFingerprint, device.Fingerprint);
    }

    [Fact]
    public async Task AsyncClose()
    {
        var client = INabtoClient.Create();

        //using var loggerFactory = LoggerFactory.Create (builder => builder.AddConsole());
        //var logger = loggerFactory.CreateLogger<NabtoClient>();
        //client.SetLogger(logger);

        var connection = client.CreateConnection();
        var device = TestDevices.GetCoapDevice();
        connection.SetOptions(device.GetConnectOptions());
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        await connection.CloseAsync();
    }

    [Fact]
    public async Task TestConnectionEvents()
    {
        var connected = new TaskCompletionSource<bool>();
        var closed = new TaskCompletionSource<bool>();
        var client = INabtoClient.Create();
        //using var loggerFactory = LoggerFactory.Create (builder => builder.AddConsole().AddDebug().SetMinimumLevel(LogLevel.Trace));
        //var logger = loggerFactory.CreateLogger<NabtoClient>();
        //client.SetLogger(logger);
        var connection = client.CreateConnection();
        connection.ConnectionEventHandlers += ((e) =>
        {
            //Console.WriteLine("event {0}", e);
            if (e == IConnection.ConnectionEvent.Connected) { connected.SetResult(true); } else if (e == IConnection.ConnectionEvent.Closed) { closed.SetResult(true); }
        });
        var device = TestDevices.GetCoapDevice();
        connection.SetOptions(device.GetConnectOptions());
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        await connection.CloseAsync();
        Assert.True(connected.Task.Wait(5000));
        Assert.True(closed.Task.Wait(5000));
        Assert.True(connected.Task.Result);
        Assert.True(closed.Task.Result);
    }

    [Fact]
    public async Task TestPasswordAuthenticate()
    {
        var connected = new TaskCompletionSource<bool>();
        var closed = new TaskCompletionSource<bool>();
        var client = INabtoClient.Create();
        //using var loggerFactory = LoggerFactory.Create (builder => builder.AddConsole().AddDebug().SetMinimumLevel(LogLevel.Trace));
        //var logger = loggerFactory.CreateLogger<NabtoClient>();
        //client.SetLogger(logger);
        var connection = client.CreateConnection();
        var device = TestDevices.GetPasswordAuthenticateDevice();
        connection.SetOptions(device.GetConnectOptions());
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        Assert.NotNull(device.Password);
        await connection.PasswordAuthenticateAsync("", device.Password);
        await connection.CloseAsync();
    }

    [Fact]
    public void TestSyncDispose()
    {
        var client = INabtoClient.Create();
        using (var connection = client.CreateConnection())
        {
            // todo: use a mock framework and inject the nabto resources as dependencies to actually test; for now just put a breakpoint in the dispose impl 
            //            Console.WriteLine("Invoking Dispose after this line");
        }
    }

    [Fact]
    public async Task TestAsyncDispose()
    {
        var client = INabtoClient.Create();
        await using (var connection = client.CreateConnection())
        {
            // todo: use a mock framework and inject the nabto resources as dependencies to actually test; for now just put a breakpoint in the dispose impl
            //            Console.WriteLine("Invoking AsyncDispose after this line");
        }
    }

    [Fact]
    public void TestSyncDoubleDisposeOk()
    {
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();

        connection.Dispose();

        Exception ex = Record.Exception(() => connection.Dispose());
        Assert.Null(ex);
    }

    [Fact]
    public async void TestAsyncDoubleDisposalOk()
    {
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();

        await connection.DisposeAsync();

        Exception ex = await Record.ExceptionAsync(async () => await connection.DisposeAsync());
        Assert.Null(ex);
    }

    [Fact]
    public async Task GracefullyHandleDisposeClientBeforeConnect()
    {
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();
        var device = TestDevices.GetCoapDevice();
        connection.SetOptions(device.GetConnectOptions());
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });

        await client.DisposeAsync();
        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await connection.ConnectAsync());
    }

    [Fact]
    public async Task GracefullyHandleDisposeClientBeforeCoapRequest()
    {
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();
        var device = TestDevices.GetCoapDevice();
        connection.SetOptions(device.GetConnectOptions());
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        var coapRequest = connection.CreateCoapRequest("GET", "/hello-world");

        await client.DisposeAsync();
        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await coapRequest.ExecuteAsync());
    }

    [Fact]
    public void TestGetOptions()
    {
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();
        var uid = Guid.NewGuid().ToString();
        connection.SetOptions(new ConnectionOptions { AppName = uid });
        var options = connection.GetOptions();
        Assert.Equal(options.AppName, uid);
    }

    [Fact]
    public async Task TestConnectNotAttached()
    {
        var waitingForAttach = false;
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();
        connection.ConnectionEventHandlers += ((e) =>
        {
            if (e == IConnection.ConnectionEvent.WaitingForAttach) { waitingForAttach = true; }
        });
        connection.SetOptions(TestDevices.GetNotAttachedDevice().GetConnectOptions());
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        var ex = await Assert.ThrowsAsync<NabtoException>(() => connection.ConnectAsync());
        Assert.Equal(NabtoClientError.NO_CHANNELS, ex.ErrorCode);
        Assert.Equal(NabtoClientError.NOT_ATTACHED, connection.GetRemoteChannelErrorCode());
        Assert.False(waitingForAttach);
    }

    [Fact]
    public async Task TestConnectWaitingForAttach()
    {
        var waitingForAttach = new TaskCompletionSource<bool>();
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();
        connection.ConnectionEventHandlers += ((e) =>
        {
            if (e == IConnection.ConnectionEvent.WaitingForAttach) { waitingForAttach.TrySetResult(true); }
        });
        connection.SetOptions(TestDevices.GetNotAttachedDevice().GetConnectOptions());
        // The event is emitted when the basestation reports that the device is not attached, which can
        // take a while on a cold start, so do not race it against a short connect timeout.
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey(), IgnoreDeviceNotAttached = true, ConnectTimeout = 30000 });
        var connectTask = connection.ConnectAsync();
        Assert.True(waitingForAttach.Task.Wait(20000));
        connection.Stop();
        var ex = await Assert.ThrowsAsync<NabtoException>(() => connectTask);
        Assert.Equal(NabtoClientError.STOPPED, ex.ErrorCode);
    }

    [Fact]
    public async Task TestConnectWaitingForAttachTimeout()
    {
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();
        connection.SetOptions(TestDevices.GetNotAttachedDevice().GetConnectOptions());
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey(), IgnoreDeviceNotAttached = true, ConnectTimeout = 2000 });
        var ex = await Assert.ThrowsAsync<NabtoException>(() => connection.ConnectAsync());
        Assert.Equal(NabtoClientError.TIMEOUT, ex.ErrorCode);
    }

    [Fact]
    public async Task TestGetDirectCandidatesChannelErrorCode()
    {
        // Direct candidates are not enabled, so the channel is never used.
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();
        var device = TestDevices.GetCoapDevice();
        connection.SetOptions(device.GetConnectOptions());
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        Assert.Equal(NabtoClientError.NONE, connection.GetDirectCandidatesChannelErrorCode());
        await connection.CloseAsync();
    }

    [Fact]
    public void TestGetOptionsAttachAndTimeouts()
    {
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();
        connection.SetOptions(new ConnectionOptions { IgnoreDeviceNotAttached = true, ConnectTimeout = 4242, MdnsTimeout = 1234 });
        var options = connection.GetOptions();
        Assert.True(options.IgnoreDeviceNotAttached);
        Assert.Equal(4242, options.ConnectTimeout);
        Assert.Equal(1234, options.MdnsTimeout);
    }

    [Fact]
    public async Task TestStop()
    {
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();
        var device = TestDevices.GetCoapDevice();
        connection.SetOptions(device.GetConnectOptions());
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        connection.Stop();
        var coapRequest = connection.CreateCoapRequest("GET", "/hello-world");
        var ex = await Assert.ThrowsAsync<NabtoException>(() => coapRequest.ExecuteAsync());
        Assert.Equal(NabtoClientError.STOPPED, ex.ErrorCode);
    }


}
