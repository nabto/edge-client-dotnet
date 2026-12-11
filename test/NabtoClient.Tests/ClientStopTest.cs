using Xunit;

namespace Nabto.Edge.Client.Tests;

// Operations on a stopped client must fail with STOPPED instead of hanging. The timeouts make a
// hang fail the test.
public class ClientStopTest
{
    private const int Timeout = 20000;

    private static async Task<(INabtoClient, IConnection)> ConnectAsync(TestDevice device)
    {
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();
        connection.SetOptions(device.GetConnectOptions());
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        return (client, connection);
    }

    private static async Task AssertStoppedAsync(Func<Task> operation)
    {
        var ex = await Assert.ThrowsAsync<NabtoException>(operation);
        Assert.Equal(NabtoClientError.STOPPED, ex.ErrorCode);
    }

    [Fact(Timeout = Timeout)]
    public async Task ConnectAfterStop()
    {
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();
        connection.SetOptions(TestDevices.GetCoapDevice().GetConnectOptions());
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        client.Stop();
        await AssertStoppedAsync(() => connection.ConnectAsync());
    }

    [Fact(Timeout = Timeout)]
    public async Task CoapAfterStop()
    {
        var (client, connection) = await ConnectAsync(TestDevices.GetCoapDevice());
        var coapRequest = connection.CreateCoapRequest("GET", "/hello-world");
        client.Stop();
        await AssertStoppedAsync(() => coapRequest.ExecuteAsync());
    }

    [Fact(Timeout = Timeout)]
    public async Task CloseAfterStop()
    {
        var (client, connection) = await ConnectAsync(TestDevices.GetCoapDevice());
        client.Stop();
        await AssertStoppedAsync(() => connection.CloseAsync());
    }

    [Fact(Timeout = Timeout)]
    public async Task StreamOpenAfterStop()
    {
        var (client, connection) = await ConnectAsync(TestDevices.GetStreamDevice());
        var stream = connection.CreateStream();
        client.Stop();
        await AssertStoppedAsync(() => stream.OpenAsync(42));
    }

    [Fact(Timeout = Timeout)]
    public async Task StreamWriteAfterStop()
    {
        var (client, connection) = await ConnectAsync(TestDevices.GetStreamDevice());
        var stream = connection.CreateStream();
        await stream.OpenAsync(42);
        client.Stop();
        await AssertStoppedAsync(() => stream.WriteAsync(System.Text.Encoding.UTF8.GetBytes("hello")));
    }

    [Fact(Timeout = Timeout)]
    public async Task TcpTunnelOpenAfterStop()
    {
        var (client, connection) = await ConnectAsync(TestDevices.GetTcpTunnelDevice());
        var tunnel = connection.CreateTcpTunnel();
        client.Stop();
        await AssertStoppedAsync(() => tunnel.OpenAsync("http", 0));
    }

    [Fact(Timeout = Timeout)]
    public async Task PendingConnectIsStopped()
    {
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();
        var waitingForAttach = new TaskCompletionSource();
        connection.ConnectionEventHandlers += e => { if (e == IConnection.ConnectionEvent.WaitingForAttach) { waitingForAttach.TrySetResult(); } };
        connection.SetOptions(TestDevices.GetNotAttachedDevice().GetConnectOptions());
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey(), IgnoreDeviceNotAttached = true, ConnectTimeout = 60000 });
        var connectTask = connection.ConnectAsync();
        await waitingForAttach.Task;
        client.Stop();
        await AssertStoppedAsync(() => connectTask);
    }

    [Fact(Timeout = Timeout)]
    public async Task PendingStreamReadIsStopped()
    {
        var (client, connection) = await ConnectAsync(TestDevices.GetStreamDevice());
        var stream = connection.CreateStream();
        await stream.OpenAsync(42);
        // Nothing is written, so the read stays pending.
        var readTask = stream.ReadSomeAsync(42);
        await Task.Delay(200);
        Assert.False(readTask.IsCompleted);
        client.Stop();
        await AssertStoppedAsync(() => readTask);
    }

    [Fact(Timeout = Timeout)]
    public async Task PendingConnectIsStoppedByDispose()
    {
        var client = INabtoClient.Create();
        var connection = client.CreateConnection();
        var waitingForAttach = new TaskCompletionSource();
        connection.ConnectionEventHandlers += e => { if (e == IConnection.ConnectionEvent.WaitingForAttach) { waitingForAttach.TrySetResult(); } };
        connection.SetOptions(TestDevices.GetNotAttachedDevice().GetConnectOptions());
        connection.SetOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey(), IgnoreDeviceNotAttached = true, ConnectTimeout = 60000 });
        var connectTask = connection.ConnectAsync();
        await waitingForAttach.Task;
        await client.DisposeAsync();
        await AssertStoppedAsync(() => connectTask);
    }

    [Fact(Timeout = Timeout)]
    public async Task SynchronousCallsAfterStop()
    {
        var (client, connection) = await ConnectAsync(TestDevices.GetStreamDevice());
        var stream = connection.CreateStream();
        await stream.OpenAsync(42);
        var scanner = client.CreateMdnsScanner();
        client.Stop();
        // Run on another thread, so a call blocking forever fails the test with the timeout.
        await Task.Run(() =>
        {
            Assert.Equal(NabtoClientError.STOPPED, Assert.Throws<NabtoException>(() => connection.SetOptions(new ConnectionOptions { AppName = "app" })).ErrorCode);
            Assert.Equal(NabtoClientError.STOPPED, Assert.Throws<NabtoException>(() => connection.GetOptions()).ErrorCode);
            Assert.Equal(NabtoClientError.STOPPED, Assert.Throws<NabtoException>(() => connection.GetConnectionType()).ErrorCode);
            Assert.Equal(NabtoClientError.STOPPED, Assert.Throws<NabtoException>(() => scanner.Start()).ErrorCode);
            connection.Stop();
            stream.Dispose();
            scanner.Dispose();
            connection.Dispose();
            client.Dispose();
        });
    }

    [Fact]
    public void StopTwice()
    {
        var client = INabtoClient.Create();
        client.Stop();
        client.Stop();
        client.Dispose();
    }
}
