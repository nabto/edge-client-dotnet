namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <inheritdoc />
public class CoapRequestImpl : Nabto.Edge.Client.ICoapRequest
{

    private readonly CoapHandle _handle;
    private NabtoClientImpl _client;
    // Keeps the connection from being collected, and its finalizer stopping it, while the request
    // is in use (B5).
    private readonly ConnectionImpl _connection;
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
        var handle = NabtoHandle.Wrap<CoapHandle>(NativeMethods.nabto_client_coap_new(connection.Handle, method, path), "CoapRequest");
        return new CoapRequestImpl(client, connection, handle);
    }

    private CoapRequestImpl(NabtoClientImpl client, ConnectionImpl connection, CoapHandle handle)
    {
        _handle = handle;
        _client = client;
        _connection = connection;
    }

    internal CoapHandle Handle
    {
        get
        {
            AssertSelfIsAlive();
            return _handle;
        }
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
        await NativeAsync.RunAsync(_client, future => NativeMethods.nabto_client_coap_execute(_handle, future));
        return new CoapResponseImpl(this);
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

    /// <inheritdoc/>
    public void Stop()
    {
        AssertSelfIsAlive();
        NativeMethods.nabto_client_coap_stop(_handle);
    }

    /// <summary>Frees the request; freeing stops it. Calls on other threads keep it alive until they return.</summary>
    protected virtual void Dispose(bool disposing)
    {
        _disposed = true;
        _handle.Dispose();
    }

}
