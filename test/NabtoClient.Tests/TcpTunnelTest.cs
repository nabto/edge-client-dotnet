using Xunit;
using System.Net;
using System.Net.Sockets;

namespace Nabto.Edge.Client.Tests;

// The tunnel device has an "http" service with a web server behind it.
[Collection(LocalPortsCollection.Name)]
public class TcpTunnelTest
{
    private static async Task<INabtoConnection> CreateTcpTunnelDeviceConnectionAsync()
    {
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(TestDevices.GetTcpTunnelDevice().GetConnectOptions() with { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        return connection;
    }

    private static async Task GetAsync(ushort port)
    {
        using var http = new HttpClient();
        using var response = await http.GetAsync($"http://127.0.0.1:{port}/");
        response.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task OpenClose()
    {
        await using var connection = await CreateTcpTunnelDeviceConnectionAsync();
        await using var tunnel = await connection.OpenTcpTunnelAsync("http");
        Assert.NotEqual(0, tunnel.LocalPort);
        await tunnel.CloseAsync();
        // The port is kept after the close.
        Assert.NotEqual(0, tunnel.LocalPort);
    }

    [Fact]
    public async Task GetDataThroughTheTunnel()
    {
        await using var connection = await CreateTcpTunnelDeviceConnectionAsync();
        await using var tunnel = await connection.OpenTcpTunnelAsync("http");
        await GetAsync(tunnel.LocalPort);
        await tunnel.CloseAsync();
    }

    [Fact]
    public async Task ChosenLocalPort()
    {
        // Find a free port, then let the tunnel listen on it.
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        ushort port = (ushort)((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        await using var connection = await CreateTcpTunnelDeviceConnectionAsync();
        await using var tunnel = await connection.OpenTcpTunnelAsync("http", port);
        Assert.Equal(port, tunnel.LocalPort);
        await GetAsync(port);
    }

    [Fact]
    public async Task UnknownService()
    {
        await using var connection = await CreateTcpTunnelDeviceConnectionAsync();
        var ex = await Assert.ThrowsAsync<NabtoException>(() => connection.OpenTcpTunnelAsync("no-such-service"));
        Assert.Equal(NabtoErrorCode.NotFound, ex.Error);
    }

    [Fact]
    public async Task OpenOnAConnectionWhichIsNotConnected()
    {
        using var client = NabtoClient.Create();
        await using var connection = client.CreateConnection(new ConnectionOptions());
        var ex = await Assert.ThrowsAsync<NabtoException>(() => connection.OpenTcpTunnelAsync("http"));
        Assert.Equal(NabtoErrorCode.NotConnected, ex.Error);
    }

    [Fact]
    public async Task OpenTunnelOnAUsedPort()
    {
        var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        try
        {
            ushort port = (ushort)((IPEndPoint)server.LocalEndpoint).Port;
            await using var connection = await CreateTcpTunnelDeviceConnectionAsync();
            var ex = await Assert.ThrowsAsync<NabtoException>(() => connection.OpenTcpTunnelAsync("http", port));
            // On Windows, .NET binds the listener with SO_EXCLUSIVEADDRUSE, so the SDK's bind fails
            // with WSAEACCES instead of WSAEADDRINUSE, which the SDK reports as PrivilegedPort.
            Assert.Equal(OperatingSystem.IsWindows() ? NabtoErrorCode.PrivilegedPort : NabtoErrorCode.PortInUse, ex.Error);
        }
        finally
        {
            server.Stop();
        }
    }

    [Fact]
    public async Task CloseAfterDispose()
    {
        await using var connection = await CreateTcpTunnelDeviceConnectionAsync();
        var tunnel = await connection.OpenTcpTunnelAsync("http");
        ushort port = tunnel.LocalPort;
        await tunnel.DisposeAsync();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => tunnel.CloseAsync());
        Assert.Equal(port, tunnel.LocalPort);
    }

    [Fact]
    public async Task DisposeStopsListening()
    {
        await using var connection = await CreateTcpTunnelDeviceConnectionAsync();
        var tunnel = await connection.OpenTcpTunnelAsync("http");
        tunnel.Dispose();
        await AssertStopsListeningAsync(tunnel.LocalPort);
    }

    /// <summary>
    /// The SDK closes the listening socket on its io thread, so a connect right after the tunnel is
    /// freed can still succeed; wait for the port to refuse connections.
    /// </summary>
    internal static async Task AssertStopsListeningAsync(ushort port)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
        while (true)
        {
            using var socket = new TcpClient();
            try
            {
                await socket.ConnectAsync(IPAddress.Loopback, port);
            }
            catch (SocketException)
            {
                return;
            }
            Assert.True(DateTime.UtcNow < deadline, $"Port {port} still accepts connections after the tunnel was freed");
            await Task.Delay(50);
        }
    }

    [Fact]
    public async Task CancelOpen()
    {
        await using var connection = await CreateTcpTunnelDeviceConnectionAsync();
        using var cts = new CancellationTokenSource();
        var open = connection.OpenTcpTunnelAsync("http", cancellationToken: cts.Token);
        cts.Cancel();
        // The open may finish before the cancellation reaches it.
        try
        {
            await using var tunnel = await open;
        }
        catch (OperationCanceledException e)
        {
            Assert.Equal(cts.Token, e.CancellationToken);
        }
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => connection.OpenTcpTunnelAsync("http", cancellationToken: new CancellationToken(true)));
    }
}
