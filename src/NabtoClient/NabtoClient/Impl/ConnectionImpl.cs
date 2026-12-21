using System.Text.Json;
using System.Runtime.InteropServices;

namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <inheritdoc />
internal sealed class ConnectionImpl : INabtoConnection
{

    private readonly ConnectionHandle _handle;
    private Nabto.Edge.Client.Impl.NabtoClientImpl _client;
    private ConnectionEventsListenerImpl _connectionEventsListener;
    internal bool _disposed;

    /// <inheritdoc/>
    public event EventHandler<ConnectionEventArgs>? StateChanged;

    private static void AssertClientIsAlive(NabtoClientImpl client)
    {
        if (client._disposed)
        {
            throw new ObjectDisposedException("NabtoClient", "The NabtoClient instance associated with this Connection instance has been disposed.");
        }
    }

    private void AssertSelfIsAlive()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException("Connection", "This Connection instance has been disposed.");
        }
    }

    internal static ConnectionImpl Create(Nabto.Edge.Client.Impl.NabtoClientImpl client, ConnectionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        AssertClientIsAlive(client);
        var handle = NabtoHandle.Wrap<ConnectionHandle>(NativeMethods.nabto_client_connection_new(client.Handle), "Connection");
        var connection = new ConnectionImpl(client, handle);
        try
        {
            connection.UpdateOptions(options);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
        return connection;
    }

    private ConnectionImpl(Nabto.Edge.Client.Impl.NabtoClientImpl client, ConnectionHandle handle)
    {
        _client = client;
        _handle = handle;
        _connectionEventsListener = new ConnectionEventsListenerImpl(this, client);
    }

    internal void DispatchConnectionEvent(ConnectionEvent e)
    {
        StateChanged?.Invoke(this, new ConnectionEventArgs(e));
    }


    /// <inheritdoc />
    public void UpdateOptions(ConnectionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        UpdateOptions(JsonSerializer.Serialize(options, JsonContext.Default.ConnectionOptions));
    }

    /// <inheritdoc />
    public void UpdateOptions(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        int ec = NativeMethods.nabto_client_connection_set_options(Handle, json);
        if (ec != ErrorCodes.Ok)
        {
            throw NabtoExceptionFactory.Create(ec);
        }
    }

    /// <inheritdoc />
    public unsafe string GetOptionsAsJson()
    {
        int ec = NativeMethods.nabto_client_connection_get_options(Handle, out byte* options);
        if (ec != ErrorCodes.Ok)
        {
            throw NabtoExceptionFactory.Create(ec);
        }
        return Utf8.FromSdkAndFree(options);
    }

    /// <inheritdoc />
    public ConnectionOptions Options
    {
        get
        {
            string json = GetOptionsAsJson();
            try
            {
                return JsonSerializer.Deserialize(json, JsonContext.Default.ConnectionOptions) ?? throw NabtoExceptionFactory.Create(ErrorCodes.Parse);
            }
            catch (JsonException)
            {
                throw NabtoExceptionFactory.Create(ErrorCodes.Parse);
            }
        }
    }

    /// <inheritdoc />
    public unsafe string DeviceFingerprint
    {
        get
        {
            int ec = NativeMethods.nabto_client_connection_get_device_fingerprint(Handle, out byte* fingerprint);
            if (ec != ErrorCodes.Ok)
            {
                throw NabtoExceptionFactory.Create(ec);
            }
            return Utf8.FromSdkAndFree(fingerprint);
        }
    }

    /// <inheritdoc />
    public unsafe string ClientFingerprint
    {
        get
        {
            int ec = NativeMethods.nabto_client_connection_get_client_fingerprint(Handle, out byte* fingerprint);
            if (ec != ErrorCodes.Ok)
            {
                throw NabtoExceptionFactory.Create(ec);
            }
            return Utf8.FromSdkAndFree(fingerprint);
        }
    }

    // The SDK stops a pending connect, close or password authentication only by stopping the connection.
    private void StopConnection()
    {
        NativeMethods.nabto_client_connection_stop(Handle);
    }

    /// <inheritdoc />
    public Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        var handle = Handle;
        return NativeAsync.RunAsync(_client, future => NativeMethods.nabto_client_connection_connect(handle, future), StopConnection, cancellationToken);
    }

    /// <inheritdoc />
    public Task CloseAsync(CancellationToken cancellationToken = default)
    {
        var handle = Handle;
        return NativeAsync.RunAsync(_client, future => NativeMethods.nabto_client_connection_close(handle, future), StopConnection, cancellationToken);
    }

    /// <inheritdoc />
    public Task PasswordAuthenticateAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(username);
        ArgumentNullException.ThrowIfNull(password);
        var handle = Handle;
        return NativeAsync.RunAsync(_client, future => NativeMethods.nabto_client_connection_password_authenticate(handle, username, password, future), StopConnection, cancellationToken);
    }

    /// <inheritdoc />
    public ChannelErrors ChannelErrors
    {
        get
        {
            var handle = Handle;
            return new ChannelErrors(
                ErrorCodes.ToPublic(NativeMethods.nabto_client_connection_get_local_channel_error_code(handle)),
                ErrorCodes.ToPublic(NativeMethods.nabto_client_connection_get_remote_channel_error_code(handle)),
                ErrorCodes.ToPublic(NativeMethods.nabto_client_connection_get_direct_candidates_channel_error_code(handle)));
        }
    }

    /// <inheritdoc />
    public IAsyncEnumerable<ConnectionEvent> ReadEventsAsync(CancellationToken cancellationToken = default)
    {
        return ConnectionEventsListenerImpl.ReadEventsAsync(this, _client, cancellationToken);
    }

    /// <inheritdoc />
    public Task<CoapResponse> CoapAsync(CoapMethod method, string path, ReadOnlyMemory<byte> payload = default,
        CoapContentFormat? contentFormat = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(path);
        return CoapImpl.ExecuteAsync(_client, this, method, path, payload, contentFormat, cancellationToken);
    }

    /// <inheritdoc />
    public Task<INabtoStream> OpenStreamAsync(uint port, CancellationToken cancellationToken = default)
    {
        return StreamImpl.OpenAsync(_client, this, port, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ITcpTunnel> OpenTcpTunnelAsync(string service, ushort localPort = 0, CancellationToken cancellationToken = default)
    {
        return TcpTunnelImpl.OpenAsync(_client, this, service, localPort, cancellationToken);
    }

    /// <inheritdoc />
    public ConnectionType Type
    {
        get
        {
            int ec = NativeMethods.nabto_client_connection_get_type(Handle, out int connectionType);
            if (ec != ErrorCodes.Ok)
            {
                throw NabtoExceptionFactory.Create(ec);
            }
            switch ((NativeMethods.NabtoClientConnectionType)connectionType)
            {
                case NativeMethods.NabtoClientConnectionType.Direct: return ConnectionType.Direct;
                case NativeMethods.NabtoClientConnectionType.Relay: return ConnectionType.Relay;
                default: throw NabtoExceptionFactory.Create(ErrorCodes.Unknown);
            }
        }
    }

    internal ConnectionHandle Handle
    {
        get
        {
            AssertSelfIsAlive();
            return _handle;
        }
    }

    /// <summary>
    /// Stops and frees the connection. Safe to call more than once and from several threads at once:
    /// calls running on other threads keep the native connection alive until they return.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;
        _connectionEventsListener.Stop();
        _connectionEventsListener.Dispose();
        try
        {
            NativeMethods.nabto_client_connection_stop(_handle);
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
        return Teardown.CloseThenDisposeAsync(_client, "connection", ct => CloseAsync(ct), this);
    }

}
