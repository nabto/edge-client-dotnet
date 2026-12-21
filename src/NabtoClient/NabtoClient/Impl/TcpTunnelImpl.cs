namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <inheritdoc/>
internal sealed class TcpTunnelImpl : ITcpTunnel
{
    private readonly TcpTunnelHandle _handle;
    private readonly NabtoClientImpl _client;
    // Keeps the connection from being finalized, and stopped, while the tunnel is in use.
    private readonly ConnectionImpl _connection;
    private bool _disposed;

    /// <inheritdoc/>
    public ushort LocalPort { get; private set; }

    internal static async Task<ITcpTunnel> OpenAsync(NabtoClientImpl client, ConnectionImpl connection, string service, ushort localPort, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(service);
        cancellationToken.ThrowIfCancellationRequested();
        var handle = NabtoHandle.Wrap<TcpTunnelHandle>(NativeMethods.nabto_client_tcp_tunnel_new(connection.Handle), "TcpTunnel");
        var tunnel = new TcpTunnelImpl(client, connection, handle);
        try
        {
            await NativeAsync.RunAsync(client, future => NativeMethods.nabto_client_tcp_tunnel_open(handle, future, service, localPort), tunnel.Stop, cancellationToken).ConfigureAwait(false);
            int ec = NativeMethods.nabto_client_tcp_tunnel_get_local_port(handle, out ushort boundPort);
            if (ec != ErrorCodes.Ok)
            {
                throw NabtoExceptionFactory.Create(ec);
            }
            tunnel.LocalPort = boundPort;
        }
        catch
        {
            tunnel.Dispose();
            throw;
        }
        return tunnel;
    }

    private TcpTunnelImpl(NabtoClientImpl client, ConnectionImpl connection, TcpTunnelHandle handle)
    {
        _client = client;
        _connection = connection;
        _handle = handle;
    }

    private TcpTunnelHandle Handle
    {
        get
        {
            if (_disposed)
            {
                throw new ObjectDisposedException("TcpTunnel", "The TcpTunnel instance has been disposed.");
            }
            return _handle;
        }
    }

    // The SDK stops a pending open or close only by stopping the tunnel.
    private void Stop()
    {
        NativeMethods.nabto_client_tcp_tunnel_stop(Handle);
    }

    /// <inheritdoc/>
    public Task CloseAsync(CancellationToken cancellationToken = default)
    {
        var handle = Handle;
        return NativeAsync.RunAsync(_client, future => NativeMethods.nabto_client_tcp_tunnel_close(handle, future), Stop, cancellationToken);
    }

    /// <summary>
    /// Stops and frees the tunnel. Safe to call more than once and from several threads at once:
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
            NativeMethods.nabto_client_tcp_tunnel_stop(_handle);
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
        return Teardown.CloseThenDisposeAsync(_client, "TCP tunnel", ct => CloseAsync(ct), this);
    }
}
