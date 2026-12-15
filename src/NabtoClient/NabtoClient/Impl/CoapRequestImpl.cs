namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <inheritdoc />
public class CoapRequestImpl : Nabto.Edge.Client.ICoapRequest
{

    private IntPtr _handle;
    private NabtoClientImpl _client;
    internal bool _disposed;

    private void AssertClientIsAlive()
    {
        if (_client._disposed)
        {
            throw new ObjectDisposedException("NabtoClient", "The NabtoClient instance associated with this CoapRequest instance has been disposed.");
        }
    }

    private static void AssertConnectionIsAlive(ConnectionImpl connection)
    {
        if (connection._disposed)
        {
            throw new ObjectDisposedException("Connection", "The Connection instance associated with this CoapRequest instance has been disposed.");
        }
    }

    private void AssertSelfIsAlive()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException("CoapRequest", "This CoapRequest has been disposed.");
        }
    }

    internal static CoapRequestImpl Create(Nabto.Edge.Client.Impl.NabtoClientImpl client, Nabto.Edge.Client.Impl.ConnectionImpl connection, string method, string path)
    {
        AssertConnectionIsAlive(connection);
        IntPtr handle = NativeMethods.nabto_client_coap_new(connection.GetHandle(), method, path);
        if (handle == IntPtr.Zero)
        {
            throw new AllocationException("Could not allocate CoapRequest");
        }
        LiveNativeObjects.HandleCreated();
        return new CoapRequestImpl(client, handle);
    }

    internal CoapRequestImpl(NabtoClientImpl client, IntPtr handle)
    {
        _handle = handle;
        _client = client;
    }

    internal IntPtr GetHandle()
    {
        return _handle;
    }

    /// <inheritdoc />
    public unsafe void SetRequestPayload(ushort contentFormat, byte[] data)
    {
        AssertSelfIsAlive();
        int ec;
        // The SDK copies the payload. An empty array gives a null pointer with length 0.
        fixed (byte* payload = data)
        {
            ec = NativeMethods.nabto_client_coap_set_request_payload(_handle, contentFormat, payload, (nuint)data.Length);
        }
        if (ec != NabtoClientError.OK)
        {
            throw NabtoExceptionFactory.Create(ec);
        }
    }

    /// <inheritdoc />
    public async Task<Nabto.Edge.Client.ICoapResponse> ExecuteAsync()
    {
        AssertClientIsAlive();
        AssertSelfIsAlive();

        TaskCompletionSource<Nabto.Edge.Client.ICoapResponse> executeTask = new TaskCompletionSource<Nabto.Edge.Client.ICoapResponse>();
        var task = executeTask.Task;
        await using (FutureImpl future = FutureImpl.Create(_client))
        {

            NativeMethods.nabto_client_coap_execute(_handle, future.GetHandle());

            var ec = await future.WaitAsync();

            if (ec == NabtoClientError.OK)
            {
                return new CoapResponseImpl(this);
            }
            else
            {
                throw NabtoExceptionFactory.Create(ec);
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public void Stop()
    {
        AssertSelfIsAlive();
        NativeMethods.nabto_client_coap_stop(_handle);
    }

    /// <inheritdoc/>
    ~CoapRequestImpl()
    {
        Dispose(false);
    }

    /// <summary>Do the actual resource disposal here</summary>
    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            Stop();
            NativeMethods.nabto_client_coap_free(_handle);
            LiveNativeObjects.HandleFreed();
            _disposed = true;
        }
    }

}
