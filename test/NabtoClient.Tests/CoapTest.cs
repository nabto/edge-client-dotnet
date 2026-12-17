using Xunit;

namespace Nabto.Edge.Client.Tests;

public class CoapTest
{
    private static async Task<(INabtoClient Client, INabtoConnection Connection)> ConnectAsync()
    {
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(new ConnectionOptions());
        connection.UpdateOptions(TestDevices.GetCoapDevice().GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        return (client, connection);
    }

    [Fact]
    public async Task GetCoapHelloWorld()
    {
        var (client, connection) = await ConnectAsync();
        using (client)
        using (connection)
        {
            var response = await connection.CoapAsync(CoapMethod.Get, "/hello-world");

            Assert.Equal(205, response.StatusCode);
            Assert.Equal(CoapContentFormat.TextPlain, response.ContentFormat);
            Assert.True(response.Payload.Length > 4);
        }
    }

    [Fact]
    public async Task ResponseOutlivesTheConnection()
    {
        var (client, connection) = await ConnectAsync();
        CoapResponse response;
        using (client)
        using (connection)
        {
            response = await connection.CoapAsync(CoapMethod.Get, "/hello-world");
        }
        Assert.Equal(205, response.StatusCode);
        Assert.True(response.Payload.Length > 4);
    }

    [Fact]
    public async Task NotFoundIsAResponse()
    {
        var (client, connection) = await ConnectAsync();
        using (client)
        using (connection)
        {
            var response = await connection.CoapAsync(CoapMethod.Get, "/does-not-exist");
            Assert.Equal(404, response.StatusCode);
        }
    }

    [Fact]
    public async Task PayloadWithoutContentFormatIsRejected()
    {
        using var client = NabtoClient.Create();
        using var connection = client.CreateConnection(new ConnectionOptions());
        await Assert.ThrowsAsync<ArgumentException>(() => connection.CoapAsync(CoapMethod.Post, "/hello-world", new byte[] { 1 }));
    }

    [Fact]
    public async Task DisposedConnection()
    {
        var (client, connection) = await ConnectAsync();
        using (client)
        {
            connection.Dispose();
            await Assert.ThrowsAsync<ObjectDisposedException>(() => connection.CoapAsync(CoapMethod.Get, "/hello-world"));
        }
    }

    [Fact]
    public async Task CancelledBeforeTheRequest()
    {
        var (client, connection) = await ConnectAsync();
        using (client)
        using (connection)
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => connection.CoapAsync(CoapMethod.Get, "/hello-world", cancellationToken: cts.Token));
        }
    }

    [Fact]
    public async Task CancelRequest()
    {
        var (client, connection) = await ConnectAsync();
        using (client)
        using (connection)
        {
            using var cts = new CancellationTokenSource();
            var task = connection.CoapAsync(CoapMethod.Get, "/hello-world", cancellationToken: cts.Token);
            cts.Cancel();
            // The request may have completed before it was stopped.
            var ex = await Record.ExceptionAsync(() => task);
            if (ex != null)
            {
                var canceled = Assert.IsAssignableFrom<OperationCanceledException>(ex);
                Assert.Equal(cts.Token, canceled.CancellationToken);
            }
            // The connection is still usable.
            var response = await connection.CoapAsync(CoapMethod.Get, "/hello-world");
            Assert.Equal(205, response.StatusCode);
        }
    }
}
