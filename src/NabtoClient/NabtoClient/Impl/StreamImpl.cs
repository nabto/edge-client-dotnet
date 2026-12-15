using System.Runtime.InteropServices;

namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <summary>
/// Native memory for one stream operation: the data, and for reads the length which the SDK writes
/// when the read completes. The SDK uses it until the operation's future resolves; the async method
/// which awaits that future holds this object, and the finalizer frees the memory afterwards.
/// </summary>
internal sealed class NativeStreamBuffer
{
    internal IntPtr Buffer { get; }
    internal nuint Length { get; }
    internal IntPtr ReadLengthSlot { get; }

    internal NativeStreamBuffer(int length)
    {
        if (length < 0)
        {
            // A negative length would reach the SDK as a huge buffer size.
            throw new ArgumentOutOfRangeException(nameof(length), length, "The length must not be negative.");
        }
        Length = (nuint)length;
        Buffer = Marshal.AllocHGlobal(Math.Max(length, 1));
        ReadLengthSlot = Marshal.AllocHGlobal(IntPtr.Size);
        LiveNativeObjects.MemoryAllocated();
        LiveNativeObjects.MemoryAllocated();
    }

    internal NativeStreamBuffer(byte[] data) : this(data.Length)
    {
        Marshal.Copy(data, 0, Buffer, data.Length);
    }

    /// <summary>The bytes a completed read put in the buffer.</summary>
    internal byte[] ReadResult()
    {
        int length = checked((int)(nint)Marshal.ReadIntPtr(ReadLengthSlot));
        var result = new byte[length];
        Marshal.Copy(Buffer, result, 0, length);
        return result;
    }

    ~NativeStreamBuffer()
    {
        Marshal.FreeHGlobal(Buffer);
        Marshal.FreeHGlobal(ReadLengthSlot);
        LiveNativeObjects.MemoryFreed();
        LiveNativeObjects.MemoryFreed();
    }
}

/// <inheritdoc/>
public class StreamImpl : Nabto.Edge.Client.IStream
{

    private readonly StreamHandle _handle;
    private Nabto.Edge.Client.Impl.NabtoClientImpl _client;
    private Nabto.Edge.Client.Impl.ConnectionImpl _connection;
    private bool _disposed;

    internal static Nabto.Edge.Client.IStream Create(Nabto.Edge.Client.Impl.NabtoClientImpl client, Nabto.Edge.Client.Impl.ConnectionImpl connection)
    {
        var handle = NabtoHandle.Wrap<StreamHandle>(NativeMethods.nabto_client_stream_new(connection.Handle), "Stream");
        return new StreamImpl(client, connection, handle);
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

    /// <summary>Takes ownership of a native stream. Kept for compatibility; use <see cref="IConnection.CreateStream"/>.</summary>
    public StreamImpl(Nabto.Edge.Client.Impl.NabtoClientImpl client, Nabto.Edge.Client.Impl.ConnectionImpl connection, IntPtr handle)
        : this(client, connection, NabtoHandle.Wrap<StreamHandle>(handle, "Stream"))
    {
    }

    private StreamImpl(Nabto.Edge.Client.Impl.NabtoClientImpl client, Nabto.Edge.Client.Impl.ConnectionImpl connection, StreamHandle handle)
    {
        _client = client;
        _connection = connection;
        _handle = handle;
    }

    /// <inheritdoc/>
    public async Task OpenAsync(UInt32 port)
    {
        TaskCompletionSource openTask = new TaskCompletionSource();
        var task = openTask.Task;

        var future = FutureImpl.Create(_client);

        NativeMethods.nabto_client_stream_open(Handle, future.Handle, port);

        var ec = await future.WaitAsync();
        if (ec == NabtoClientError.OK)
        {
            return;
        }
        else
        {
            throw NabtoExceptionFactory.Create(ec);
        }
    }

    // Async methods can't use pointers, so the calls which pass the native buffers are made here.
    private static unsafe void ReadSome(StreamHandle stream, FutureHandle future, NativeStreamBuffer op)
    {
        NativeMethods.nabto_client_stream_read_some(stream, future, (byte*)op.Buffer, op.Length, (nuint*)op.ReadLengthSlot);
    }

    private static unsafe void ReadAll(StreamHandle stream, FutureHandle future, NativeStreamBuffer op)
    {
        NativeMethods.nabto_client_stream_read_all(stream, future, (byte*)op.Buffer, op.Length, (nuint*)op.ReadLengthSlot);
    }

    private static unsafe void Write(StreamHandle stream, FutureHandle future, NativeStreamBuffer op)
    {
        NativeMethods.nabto_client_stream_write(stream, future, (byte*)op.Buffer, op.Length);
    }

    /// <inheritdoc/>
    public async Task<byte[]> ReadSomeAsync(int max)
    {
        TaskCompletionSource<byte[]> readTask = new TaskCompletionSource<byte[]>();
        var task = readTask.Task;

        var future = FutureImpl.Create(_client);

        var op = new NativeStreamBuffer(max);

        ReadSome(Handle, future.Handle, op);

        var ec = await future.WaitAsync();
        // The SDK uses the native buffer until the future resolves. Without this, the buffer may be
        // finalized (and its memory freed) during the await in Release builds.
        GC.KeepAlive(op);

        if (ec == NabtoClientError.OK)
        {
            return op.ReadResult();
        }
        else
        {
            throw NabtoExceptionFactory.Create(ec);
        }
    }

    /// <inheritdoc/>
    public async Task<byte[]> ReadAllAsync(int bytes)
    {
        TaskCompletionSource<byte[]> readTask = new TaskCompletionSource<byte[]>();
        var task = readTask.Task;

        var future = FutureImpl.Create(_client);

        var op = new NativeStreamBuffer(bytes);

        ReadAll(Handle, future.Handle, op);

        var ec = await future.WaitAsync();
        // The SDK uses the native buffer until the future resolves. Without this, the buffer may be
        // finalized (and its memory freed) during the await in Release builds.
        GC.KeepAlive(op);
        if (ec == NabtoClientError.OK)
        {
            return op.ReadResult();
        }
        else
        {
            throw NabtoExceptionFactory.Create(ec);
        }
    }

    /// <inheritdoc/>
    public async Task WriteAsync(byte[] data)
    {
        TaskCompletionSource writeTask = new TaskCompletionSource();
        var task = writeTask.Task;

        var future = FutureImpl.Create(_client);

        var op = new NativeStreamBuffer(data);

        Write(Handle, future.Handle, op);

        var ec = await future.WaitAsync();
        // The SDK uses the native buffer until the future resolves. Without this, the buffer may be
        // finalized (and its memory freed) during the await in Release builds.
        GC.KeepAlive(op);

        if (ec == NabtoClientError.OK)
        {
            return;
        }
        else
        {
            throw NabtoExceptionFactory.Create(ec);
        }
    }

    /// <inheritdoc/>
    public async Task CloseAsync()
    {
        TaskCompletionSource closeTask = new TaskCompletionSource();
        var task = closeTask.Task;

        var future = FutureImpl.Create(_client);

        NativeMethods.nabto_client_stream_close(Handle, future.Handle);

        var ec = await future.WaitAsync();

        if (ec == NabtoClientError.OK)
        {
            return;
        }
        else
        {
            throw NabtoExceptionFactory.Create(ec);
        }
    }

    /// <inheritdoc/>
    public void Stop()
    {
        NativeMethods.nabto_client_stream_stop(Handle);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Dispose(true);
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        Dispose(true);
        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Stops and frees the stream. Safe to call more than once and from several threads at once:
    /// calls running on other threads keep the native object alive until they return.
    /// </summary>
    protected void Dispose(bool disposing)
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
}
