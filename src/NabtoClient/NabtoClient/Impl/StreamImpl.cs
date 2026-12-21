using System.Buffers;
using System.Runtime.InteropServices;

namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <inheritdoc/>
internal sealed class StreamImpl : INabtoStream
{
    private readonly StreamHandle _handle;
    private readonly NabtoClientImpl _client;
    // Keeps the connection from being finalized, and stopped, while the stream is in use.
    private readonly ConnectionImpl _connection;
    private bool _disposed;
    // 1 while a read, or a write or close, is in progress.
    private int _reading;
    private int _writing;

    internal static async Task<INabtoStream> OpenAsync(NabtoClientImpl client, ConnectionImpl connection, uint port, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var handle = NabtoHandle.Wrap<StreamHandle>(NativeMethods.nabto_client_stream_new(connection.Handle), "Stream");
        var stream = new StreamImpl(client, connection, handle);
        try
        {
            await NativeAsync.RunAsync(client, future => NativeMethods.nabto_client_stream_open(handle, future, port), stream.Stop, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
        return stream;
    }

    private StreamImpl(NabtoClientImpl client, ConnectionImpl connection, StreamHandle handle)
    {
        _client = client;
        _connection = connection;
        _handle = handle;
    }

    private StreamHandle Handle
    {
        get
        {
            if (_disposed)
            {
                throw new ObjectDisposedException("Stream", "The Stream instance has been disposed.");
            }
            return _handle;
        }
    }

    // The SDK stops a pending read, write or close only by stopping the stream.
    private void Stop()
    {
        NativeMethods.nabto_client_stream_stop(Handle);
    }

    private static void Begin(ref int inProgress, string what)
    {
        if (Interlocked.Exchange(ref inProgress, 1) != 0)
        {
            throw new InvalidOperationException($"Another {what} is in progress on the stream.");
        }
    }

    // Async methods can't use pointers, so the calls which pass the pinned buffers are made here.
    // The SDK resolves the future only after it has stopped using the buffer and the read length
    // slot, and RunAsync returns only after that, so the buffer stays pinned, and the slot
    // allocated (by the handle use), while the SDK uses them.
    private static unsafe void ReadSome(StreamHandle stream, FutureHandle future, MemoryHandle buffer, int length)
    {
        NativeMethods.nabto_client_stream_read_some(stream, future, (byte*)buffer.Pointer, (nuint)length, (nuint*)stream.ReadLengthSlot);
    }

    private static unsafe void ReadAll(StreamHandle stream, FutureHandle future, MemoryHandle buffer, int length)
    {
        NativeMethods.nabto_client_stream_read_all(stream, future, (byte*)buffer.Pointer, (nuint)length, (nuint*)stream.ReadLengthSlot);
    }

    private static unsafe void Write(StreamHandle stream, FutureHandle future, MemoryHandle data, int length)
    {
        NativeMethods.nabto_client_stream_write(stream, future, (byte*)data.Pointer, (nuint)length);
    }

    /// <inheritdoc/>
    public async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        var handle = Handle;
        Begin(ref _reading, "read");
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (buffer.IsEmpty)
            {
                return 0;
            }
            using var use = handle.Use();
            using var pin = buffer.Pin();
            await NativeAsync.RunAsync(_client, future => ReadSome(handle, future, pin, buffer.Length), Stop, cancellationToken).ConfigureAwait(false);
            return checked((int)(nint)Marshal.ReadIntPtr(handle.ReadLengthSlot));
        }
        catch (NabtoException e) when (e.Error == NabtoErrorCode.Eof)
        {
            return 0;
        }
        finally
        {
            Volatile.Write(ref _reading, 0);
        }
    }

    /// <inheritdoc/>
    public async ValueTask ReadExactlyAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        var handle = Handle;
        Begin(ref _reading, "read");
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (buffer.IsEmpty)
            {
                return;
            }
            using var use = handle.Use();
            using var pin = buffer.Pin();
            await NativeAsync.RunAsync(_client, future => ReadAll(handle, future, pin, buffer.Length), Stop, cancellationToken).ConfigureAwait(false);
            // When the stream ends after some of the bytes, the SDK reports OK with fewer bytes.
            if ((nint)Marshal.ReadIntPtr(handle.ReadLengthSlot) != buffer.Length)
            {
                throw new EndOfStreamException("The stream ended before the buffer was filled.");
            }
        }
        catch (NabtoException e) when (e.Error == NabtoErrorCode.Eof)
        {
            throw new EndOfStreamException("The stream ended before the buffer was filled.", e);
        }
        finally
        {
            Volatile.Write(ref _reading, 0);
        }
    }

    /// <inheritdoc/>
    public async ValueTask WriteAsync(ReadOnlyMemory<byte> data, CancellationToken cancellationToken = default)
    {
        var handle = Handle;
        Begin(ref _writing, "write or close");
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (data.IsEmpty)
            {
                return;
            }
            using var pin = data.Pin();
            await NativeAsync.RunAsync(_client, future => Write(handle, future, pin, data.Length), Stop, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            Volatile.Write(ref _writing, 0);
        }
    }

    /// <inheritdoc/>
    public async Task CloseAsync(CancellationToken cancellationToken = default)
    {
        var handle = Handle;
        Begin(ref _writing, "write or close");
        try
        {
            await NativeAsync.RunAsync(_client, future => NativeMethods.nabto_client_stream_close(handle, future), Stop, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            Volatile.Write(ref _writing, 0);
        }
    }

    /// <inheritdoc/>
    public Stream AsStream()
    {
        return new NabtoStreamAdapter(this);
    }

    /// <summary>
    /// Stops and frees the stream. Safe to call more than once and from several threads at once:
    /// calls running on other threads keep the native object alive until they return.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;
        try
        {
            NativeMethods.nabto_client_stream_stop(_handle);
        }
        catch (ObjectDisposedException)
        {
            // Disposed on another thread at the same time.
        }
        _handle.Dispose();
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return ValueTask.CompletedTask;
        }
        return Teardown.CloseThenDisposeAsync(_client, "stream", ct => CloseAsync(ct), this);
    }
}

/// <summary>A <see cref="Stream"/> over an <see cref="INabtoStream"/>; see <see cref="INabtoStream.AsStream"/>.</summary>
internal sealed class NabtoStreamAdapter : Stream
{
    private readonly INabtoStream _stream;

    internal NabtoStreamAdapter(INabtoStream stream)
    {
        _stream = stream;
    }

    public override bool CanRead => true;
    public override bool CanWrite => true;
    public override bool CanSeek => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Flush()
    {
    }

    public override Task FlushAsync(CancellationToken cancellationToken) =>
        cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken) : Task.CompletedTask;

    public override int Read(byte[] buffer, int offset, int count) =>
        ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
        _stream.ReadAsync(buffer, cancellationToken);

    public override void Write(byte[] buffer, int offset, int count) =>
        WriteAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) =>
        _stream.WriteAsync(buffer, cancellationToken);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _stream.Dispose();
        }
        base.Dispose(disposing);
    }

    public override async ValueTask DisposeAsync()
    {
        await _stream.DisposeAsync().ConfigureAwait(false);
        await base.DisposeAsync().ConfigureAwait(false);
    }
}
