using Xunit;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Sockets;

namespace Nabto.Edge.Client.Tests;

public class TcpTunnelTest
{

    private static async Task<INabtoConnection> CreateTcpTunnelDeviceConnectionAsync()
    {
        var client = NabtoClient.Create();
        // using var loggerFactory = LoggerFactory.Create (builder => builder.AddConsole());
        // var logger = loggerFactory.CreateLogger<NabtoClient>();
        // client.SetLogger(logger);
        var connection = client.CreateConnection(new ConnectionOptions());
        var device = TestDevices.GetTcpTunnelDevice();
        connection.UpdateOptions(device.GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        return connection;
    }

    [Fact]
    public async Task TestOpenClose()
    {
        var connection = await CreateTcpTunnelDeviceConnectionAsync();
        var tunnel = connection.CreateTcpTunnel();

        ushort localPort = 0;
        await tunnel.OpenAsync("http", localPort);
        await tunnel.CloseAsync();
    }

    [Fact]
    public async Task TestGetDataFromTunnel()
    {
        var connection = await CreateTcpTunnelDeviceConnectionAsync();
        var tunnel = connection.CreateTcpTunnel();

        ushort localPort = 0;
        await tunnel.OpenAsync("http", localPort);
        ushort boundPort = tunnel.GetLocalPort();
        HttpClient client = new HttpClient();

        using HttpResponseMessage response = await client.GetAsync("http://127.0.0.1:" + boundPort + "/");
        response.EnsureSuccessStatusCode();
        string responseBody = await response.Content.ReadAsStringAsync();
        await tunnel.CloseAsync();
    }

    // TODO 2023-01-19 there is a bug in the nabto cliend sdk SC-1944.
    // [Fact]
    // public async void TestOpenTunnelUsedPort()
    // {
    //     IPAddress localAddr = IPAddress.Parse("127.0.0.1");
    //     TcpListener server = new TcpListener(localAddr, 0);
    //     server.Start();
    //     int localPort = ((IPEndPoint)server.LocalEndpoint).Port;

    //     var connection = await CreateTcpTunnelDeviceConnectionAsync();
    //     var tunnel = connection.CreateTcpTunnel();

    //     var ex = await Assert.ThrowsAsync<NabtoException>(() => tunnel.OpenAsync("http", (ushort)localPort));
    //     Assert.Equal(NabtoErrorCode.PortInUse, ex.Error);
    // }

    [Fact]
    public async Task TestDisposeTunnel()
    {
        var connection = await CreateTcpTunnelDeviceConnectionAsync();
        var tunnel = connection.CreateTcpTunnel();
        ushort localPort = 0;
        await tunnel.OpenAsync("http", localPort);
        await tunnel.DisposeAsync();
        Assert.Throws<ObjectDisposedException>(() => tunnel.GetLocalPort());
    }

    [Fact]
    public async Task TestStopTunnel()
    {
        var connection = await CreateTcpTunnelDeviceConnectionAsync();
        var tunnel = connection.CreateTcpTunnel();
        ushort localPort = 0;
        var task = tunnel.OpenAsync("http", localPort);
        tunnel.Stop();
        Exception ex = await Record.ExceptionAsync(async () => await task);
        Assert.IsType<NabtoException>(ex);
        Assert.Equal(NabtoErrorCode.Stopped, ((NabtoException)ex).Error);
    }

}
