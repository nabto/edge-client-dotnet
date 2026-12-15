using System.Runtime.InteropServices;

namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <inheritdoc/>
public class TcpTunnelImpl : Nabto.Edge.Client.ITcpTunnel
{

    private readonly TcpTunnelHandle _handle;
    private Nabto.Edge.Client.Impl.NabtoClientImpl _client;
    private Nabto.Edge.Client.Impl.ConnectionImpl _connection;
    private bool _disposed;

    internal static Nabto.Edge.Client.ITcpTunnel Create(Nabto.Edge.Client.Impl.NabtoClientImpl client, Nabto.Edge.Client.Impl.ConnectionImpl connection)
    {
        var handle = NabtoHandle.Wrap<TcpTunnelHandle>(NativeMethods.nabto_client_tcp_tunnel_new(connection.Handle), "TcpTunnel");
        return new TcpTunnelImpl(client, connection, handle);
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

    private TcpTunnelImpl(Nabto.Edge.Client.Impl.NabtoClientImpl client, Nabto.Edge.Client.Impl.ConnectionImpl connection, TcpTunnelHandle handle)
    {
        _client = client;
        _connection = connection;
        _handle = handle;
    }

    /// <inheritdoc/>
    public async Task OpenAsync(string service, ushort localPort)
    {
        TaskCompletionSource openTask = new TaskCompletionSource();
        var task = openTask.Task;

        var future = FutureImpl.Create(_client);

        NativeMethods.nabto_client_tcp_tunnel_open(Handle, future.Handle, service, localPort);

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
    public async Task CloseAsync()
    {
        TaskCompletionSource closeTask = new TaskCompletionSource();
        var task = closeTask.Task;

        var future = FutureImpl.Create(_client);

        NativeMethods.nabto_client_tcp_tunnel_close(Handle, future.Handle);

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
    public ushort GetLocalPort()
    {
        ushort localPort = 0;
        int ec = NativeMethods.nabto_client_tcp_tunnel_get_local_port(Handle, out localPort);
        if (ec != NabtoClientError.OK)
        {
            throw NabtoExceptionFactory.Create(ec);
        }
        return localPort;
    }

    /// <inheritdoc/>
    public void Stop()
    {
        NativeMethods.nabto_client_tcp_tunnel_stop(Handle);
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
    /// Stops and frees the tunnel. Safe to call more than once and from several threads at once:
    /// calls running on other threads keep the native object alive until they return.
    /// </summary>
    private void Dispose(bool disposing)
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
}
