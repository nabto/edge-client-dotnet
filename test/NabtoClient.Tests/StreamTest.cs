using Xunit;

namespace Nabto.Edge.Client.Tests;

// The stream device echoes what is written to port 42.
public class StreamTest
{
    private const uint EchoPort = 42;

    private static async Task<INabtoConnection> CreateStreamDeviceConnectionAsync()
    {
        var client = NabtoClient.Create();
        var connection = client.CreateConnection(TestDevices.GetStreamDevice().GetConnectOptions() with { PrivateKey = client.CreatePrivateKey() });
        await connection.ConnectAsync();
        return connection;
    }

    private static byte[] RandomBytes(int length)
    {
        var data = new byte[length];
        new Random(42).NextBytes(data);
        return data;
    }

    [Fact]
    public async Task WriteThenRead()
    {
        await using var connection = await CreateStreamDeviceConnectionAsync();
        await using var stream = await connection.OpenStreamAsync(EchoPort);
        var data = System.Text.Encoding.UTF8.GetBytes("hello");
        await stream.WriteAsync(data);
        var buffer = new byte[42];
        int read = await stream.ReadAsync(buffer);
        Assert.InRange(read, 1, data.Length);
        Assert.Equal(data[..read], buffer[..read]);
    }

    [Fact]
    public async Task ReadExactly()
    {
        await using var connection = await CreateStreamDeviceConnectionAsync();
        await using var stream = await connection.OpenStreamAsync(EchoPort);
        var data = System.Text.Encoding.UTF8.GetBytes("hello");
        await stream.WriteAsync(data);
        var buffer = new byte[data.Length];
        await stream.ReadExactlyAsync(buffer);
        Assert.Equal(data, buffer);
    }

    [Fact]
    public async Task ReadAndWriteAtTheSameTime()
    {
        // More than the stream's buffers hold, so the write only completes while the echo is read.
        var data = RandomBytes(1024 * 1024);
        await using var connection = await CreateStreamDeviceConnectionAsync();
        await using var stream = await connection.OpenStreamAsync(EchoPort);
        var echo = new byte[data.Length];
        var read = stream.ReadExactlyAsync(echo).AsTask();
        await stream.WriteAsync(data);
        await read;
        Assert.True(data.AsSpan().SequenceEqual(echo));
    }

    [Fact]
    public async Task EmptyBuffers()
    {
        await using var connection = await CreateStreamDeviceConnectionAsync();
        await using var stream = await connection.OpenStreamAsync(EchoPort);
        Assert.Equal(0, await stream.ReadAsync(Memory<byte>.Empty));
        await stream.ReadExactlyAsync(Memory<byte>.Empty);
        await stream.WriteAsync(ReadOnlyMemory<byte>.Empty);
    }

    [Fact]
    public async Task ReadAtTheEndOfTheStream()
    {
        await using var connection = await CreateStreamDeviceConnectionAsync();
        await using var stream = await connection.OpenStreamAsync(EchoPort);
        var data = System.Text.Encoding.UTF8.GetBytes("hello");
        await stream.WriteAsync(data);
        // The device closes its direction when it reaches the end of ours.
        await stream.CloseAsync();
        var echo = new byte[data.Length];
        await stream.ReadExactlyAsync(echo);
        Assert.Equal(data, echo);
        Assert.Equal(0, await stream.ReadAsync(new byte[42]));
    }

    [Fact]
    public async Task ReadExactlyPastTheEndOfTheStream()
    {
        await using var connection = await CreateStreamDeviceConnectionAsync();
        await using var stream = await connection.OpenStreamAsync(EchoPort);
        await stream.WriteAsync(System.Text.Encoding.UTF8.GetBytes("hello"));
        await stream.CloseAsync();
        await Assert.ThrowsAsync<EndOfStreamException>(() => stream.ReadExactlyAsync(new byte[42]).AsTask());
    }

    [Fact]
    public async Task WriteAfterClose()
    {
        await using var connection = await CreateStreamDeviceConnectionAsync();
        await using var stream = await connection.OpenStreamAsync(EchoPort);
        await stream.CloseAsync();
        var ex = await Assert.ThrowsAsync<NabtoException>(() => stream.WriteAsync(new byte[] { 1 }).AsTask());
        Assert.Equal(NabtoErrorCode.Closed, ex.Error);
    }

    [Fact]
    public async Task UseAfterDispose()
    {
        await using var connection = await CreateStreamDeviceConnectionAsync();
        var stream = await connection.OpenStreamAsync(EchoPort);
        stream.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => stream.WriteAsync(new byte[] { 1 }).AsTask());
        await Assert.ThrowsAsync<ObjectDisposedException>(() => stream.ReadAsync(new byte[1]).AsTask());
        await Assert.ThrowsAsync<ObjectDisposedException>(() => stream.CloseAsync());
        stream.Dispose();
    }

    [Fact]
    public async Task DisposeStopsAPendingRead()
    {
        await using var connection = await CreateStreamDeviceConnectionAsync();
        var stream = await connection.OpenStreamAsync(EchoPort);
        // Nothing is written, so the read stays pending.
        var read = stream.ReadAsync(new byte[42]).AsTask();
        await Task.Delay(200);
        Assert.False(read.IsCompleted);
        stream.Dispose();
        var ex = await Assert.ThrowsAsync<NabtoException>(() => read);
        Assert.Equal(NabtoErrorCode.Stopped, ex.Error);
    }

    [Fact]
    public async Task CancelAPendingRead()
    {
        await using var connection = await CreateStreamDeviceConnectionAsync();
        await using var stream = await connection.OpenStreamAsync(EchoPort);
        using var cts = new CancellationTokenSource();
        var read = stream.ReadAsync(new byte[42], cts.Token).AsTask();
        await Task.Delay(200);
        Assert.False(read.IsCompleted);
        cts.Cancel();
        var canceled = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => read);
        Assert.Equal(cts.Token, canceled.CancellationToken);
        // Cancelling stops the whole stream.
        var ex = await Assert.ThrowsAsync<NabtoException>(() => stream.WriteAsync(new byte[] { 1 }).AsTask());
        Assert.Equal(NabtoErrorCode.Stopped, ex.Error);
    }

    [Fact]
    public async Task CancelledTokenDoesNotStopTheStream()
    {
        await using var connection = await CreateStreamDeviceConnectionAsync();
        await using var stream = await connection.OpenStreamAsync(EchoPort);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => stream.ReadAsync(new byte[42], new CancellationToken(true)).AsTask());
        var data = System.Text.Encoding.UTF8.GetBytes("hello");
        await stream.WriteAsync(data);
        var echo = new byte[data.Length];
        await stream.ReadExactlyAsync(echo);
        Assert.Equal(data, echo);
    }

    [Fact]
    public async Task CancelOpen()
    {
        await using var connection = await CreateStreamDeviceConnectionAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => connection.OpenStreamAsync(EchoPort, new CancellationToken(true)));
    }

    [Fact]
    public async Task OpenOnAConnectionWhichIsNotConnected()
    {
        using var client = NabtoClient.Create();
        await using var connection = client.CreateConnection(new ConnectionOptions());
        var ex = await Assert.ThrowsAsync<NabtoException>(() => connection.OpenStreamAsync(EchoPort));
        Assert.Equal(NabtoErrorCode.NotConnected, ex.Error);
    }

    [Fact]
    public async Task OneReadAtATime()
    {
        await using var connection = await CreateStreamDeviceConnectionAsync();
        await using var stream = await connection.OpenStreamAsync(EchoPort);
        var read = stream.ReadAsync(new byte[42]).AsTask();
        await Assert.ThrowsAsync<InvalidOperationException>(() => stream.ReadAsync(new byte[42]).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => stream.ReadExactlyAsync(new byte[42]).AsTask());
        // The first read is not disturbed.
        await stream.WriteAsync(new byte[] { 7 });
        Assert.Equal(1, await read);
    }

    [Fact]
    public async Task OneWriteAtATime()
    {
        var data = RandomBytes(8 * 1024 * 1024);
        await using var connection = await CreateStreamDeviceConnectionAsync();
        await using var stream = await connection.OpenStreamAsync(EchoPort);
        // Sending this much takes a while, and longer still as nothing reads the echo yet.
        var write = stream.WriteAsync(data).AsTask();
        await Assert.ThrowsAsync<InvalidOperationException>(() => stream.WriteAsync(new byte[] { 1 }).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(() => stream.CloseAsync());
        var echo = new byte[data.Length];
        await stream.ReadExactlyAsync(echo);
        await write;
        Assert.True(data.AsSpan().SequenceEqual(echo));
    }

    [Fact]
    public async Task AsStream()
    {
        var data = RandomBytes(100000);
        await using var connection = await CreateStreamDeviceConnectionAsync();
        var nabtoStream = await connection.OpenStreamAsync(EchoPort);
        await using var stream = nabtoStream.AsStream();
        Assert.True(stream.CanRead);
        Assert.True(stream.CanWrite);
        Assert.False(stream.CanSeek);
        var write = Task.Run(async () =>
        {
            await stream.WriteAsync(data, 0, data.Length);
            await stream.FlushAsync();
            await nabtoStream.CloseAsync();
        });
        var echo = new MemoryStream();
        await stream.CopyToAsync(echo);
        await write;
        Assert.True(data.AsSpan().SequenceEqual(echo.ToArray()));
    }

    [Fact]
    public async Task AsStreamSynchronously()
    {
        await using var connection = await CreateStreamDeviceConnectionAsync();
        var nabtoStream = await connection.OpenStreamAsync(EchoPort);
        using var stream = nabtoStream.AsStream();
        var data = System.Text.Encoding.UTF8.GetBytes("hello");
        stream.Write(data, 0, data.Length);
        var echo = new byte[data.Length];
        stream.ReadExactly(echo);
        Assert.Equal(data, echo);
        stream.Dispose();
        // Disposing the adapter disposes the stream.
        await Assert.ThrowsAsync<ObjectDisposedException>(() => nabtoStream.WriteAsync(data).AsTask());
    }
}
