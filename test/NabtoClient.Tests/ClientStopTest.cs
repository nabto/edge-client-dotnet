using Xunit;

namespace Nabto.Edge.Client.Tests;

// Operations on a stopped client must fail with STOPPED instead of hanging. The timeouts make a
// hang fail the test. They include connecting to a remote test device, which can take most of a
// minute on a loaded CI runner.
public class ClientStopTest
{
    private const int Timeout = 120000;

    private static async Task<(INabtoClient, INabtoConnection)> ConnectAsync(TestDevice device)
    {
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());
        connection.UpdateOptions(device.GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        return (client, connection);
    }

    private static async Task AssertStoppedAsync(Func<Task> operation)
    {
        var ex = await Assert.ThrowsAsync<NabtoException>(operation);
        Assert.Equal(NabtoErrorCode.Stopped, ex.Error);
    }

    [Fact(Timeout = Timeout)]
    public async Task ConnectAfterStop()
    {
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());
        connection.UpdateOptions(TestDevices.GetCoapDevice().GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        client.Stop();
        await AssertStoppedAsync(() => connection.ConnectAsync());
    }

    [Fact(Timeout = Timeout)]
    public async Task CoapAfterStop()
    {
        var (client, connection) = await ConnectAsync(TestDevices.GetCoapDevice());
        client.Stop();
        await AssertStoppedAsync(() => connection.CoapAsync(CoapMethod.Get, "/hello-world"));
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
        client.Stop();
        await AssertStoppedAsync(() => connection.OpenStreamAsync(42));
    }

    [Fact(Timeout = Timeout)]
    public async Task StreamWriteAfterStop()
    {
        var (client, connection) = await ConnectAsync(TestDevices.GetStreamDevice());
        var stream = await connection.OpenStreamAsync(42);
        client.Stop();
        await AssertStoppedAsync(() => stream.WriteAsync(System.Text.Encoding.UTF8.GetBytes("hello")).AsTask());
    }

    [Fact(Timeout = Timeout)]
    public async Task TcpTunnelOpenAfterStop()
    {
        var (client, connection) = await ConnectAsync(TestDevices.GetTcpTunnelDevice());
        client.Stop();
        await AssertStoppedAsync(() => connection.OpenTcpTunnelAsync("http"));
    }

    [Fact(Timeout = Timeout)]
    public async Task PendingConnectIsStopped()
    {
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());
        var waitingForAttach = new TaskCompletionSource();
        connection.StateChanged += (_, args) => { if (args.Event == ConnectionEvent.WaitingForAttach) { waitingForAttach.TrySetResult(); } };
        connection.UpdateOptions(TestDevices.GetNotAttachedDevice().GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey(), IgnoreDeviceNotAttached = true, ConnectTimeout = 60000 });
        var connectTask = connection.ConnectAsync();
        await waitingForAttach.Task;
        client.Stop();
        await AssertStoppedAsync(() => connectTask);
    }

    [Fact(Timeout = Timeout)]
    public async Task PendingStreamReadIsStopped()
    {
        var (client, connection) = await ConnectAsync(TestDevices.GetStreamDevice());
        var stream = await connection.OpenStreamAsync(42);
        // Nothing is written, so the read stays pending.
        var readTask = stream.ReadAsync(new byte[42]).AsTask();
        await Task.Delay(200);
        Assert.False(readTask.IsCompleted);
        client.Stop();
        await AssertStoppedAsync(() => readTask);
    }

    [Fact(Timeout = Timeout)]
    public async Task PendingConnectIsStoppedByDispose()
    {
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());
        var waitingForAttach = new TaskCompletionSource();
        connection.StateChanged += (_, args) => { if (args.Event == ConnectionEvent.WaitingForAttach) { waitingForAttach.TrySetResult(); } };
        connection.UpdateOptions(TestDevices.GetNotAttachedDevice().GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey(), IgnoreDeviceNotAttached = true, ConnectTimeout = 60000 });
        var connectTask = connection.ConnectAsync();
        await waitingForAttach.Task;
        await client.DisposeAsync();
        await AssertStoppedAsync(() => connectTask);
    }

    [Fact(Timeout = Timeout)]
    public async Task SynchronousCallsAfterStop()
    {
        var (client, connection) = await ConnectAsync(TestDevices.GetStreamDevice());
        var stream = await connection.OpenStreamAsync(42);
        client.Stop();
        // Run on another thread, so a call blocking forever fails the test with the timeout.
        await Task.Run(() =>
        {
            Assert.Equal(NabtoErrorCode.Stopped, Assert.Throws<NabtoException>(() => connection.UpdateOptions(new ConnectionOptions { AppName = "app" })).Error);
            Assert.Equal(NabtoErrorCode.Stopped, Assert.Throws<NabtoException>(() => connection.GetOptions()).Error);
            Assert.Equal(NabtoErrorCode.Stopped, Assert.Throws<NabtoException>(() => connection.GetConnectionType()).Error);
            stream.Dispose();
            connection.Dispose();
            client.Dispose();
        });
    }

    [Fact(Timeout = Timeout)]
    public async Task MdnsScanAfterStop()
    {
        using var client = NabtoClient.Create();
        client.Stop();
        await AssertStoppedAsync(async () =>
        {
            await foreach (var _ in client.ScanMdnsAsync())
            {
            }
        });
    }

    [Fact]
    public void StopTwice()
    {
        var client = NabtoClient.Create();
        client.Stop();
        client.Stop();
        client.Dispose();
    }
}
