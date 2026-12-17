using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;

namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <summary>
/// Reads a connection's events and passes them to its ConnectionEventHandlers. Holds the connection
/// weakly, so it does not keep an unused connection alive.
/// </summary>
internal sealed class ConnectionEventsListenerImpl : IDisposable, IAsyncDisposable
{
    private static readonly int s_connected = NativeMethods.NABTO_CLIENT_CONNECTION_EVENT_CONNECTED_value();
    private static readonly int s_closed = NativeMethods.NABTO_CLIENT_CONNECTION_EVENT_CLOSED_value();
    private static readonly int s_channelChanged = NativeMethods.NABTO_CLIENT_CONNECTION_EVENT_CHANNEL_CHANGED_value();
    private static readonly int s_waitingForAttach = NativeMethods.NABTO_CLIENT_CONNECTION_EVENT_WAITING_FOR_ATTACH_value();

    private readonly WeakReference<ConnectionImpl> _connection;
    private readonly NabtoClientImpl _client;
    private readonly NativeListener<int>? _listener;

    public ConnectionEventsListenerImpl(ConnectionImpl connection, Nabto.Edge.Client.Impl.NabtoClientImpl client)
    {
        _connection = new WeakReference<ConnectionImpl>(connection);
        _client = client;

        NativeListener<int> listener;
        try
        {
            listener = CreateListener(connection, client);
        }
        catch (NabtoException e)
        {
            // For example STOPPED when the client is stopped. The connection then gets no events.
            client.Logger?.LogWarning("Connection events are not available: {Error}", e.Message);
            return;
        }
        _listener = listener;
        _ = Task.Run(() => ListenAsync(listener));
    }

    private static NativeListener<int> CreateListener(ConnectionImpl connection, NabtoClientImpl client)
    {
        var listener = new NativeListener<int>(client, sizeof(int), RequestEvent, slot => Marshal.ReadInt32(slot));
        int ec = NativeMethods.nabto_client_connection_events_init_listener(connection.Handle, listener.Handle);
        if (ec != ErrorCodes.Ok)
        {
            listener.Dispose();
            throw NabtoExceptionFactory.Create(ec);
        }
        return listener;
    }

    /// <summary>
    /// The events of a connection from now on, through a listener of its own. Unknown events are
    /// skipped. The listener is created when the enumeration starts.
    /// </summary>
    internal static async IAsyncEnumerable<ConnectionEvent> ReadEventsAsync(ConnectionImpl connection, NabtoClientImpl client,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var listener = CreateListener(connection, client);
        await foreach (int connectionEvent in listener.ReadAllAsync(cancellationToken).ConfigureAwait(false))
        {
            if (ToPublic(connectionEvent) is { } e)
            {
                yield return e;
            }
        }
        // The connection must not be collected, and its finalizer stop it, while it is read.
        GC.KeepAlive(connection);
    }

    private static ConnectionEvent? ToPublic(int connectionEvent)
    {
        if (connectionEvent == s_connected) return ConnectionEvent.Connected;
        if (connectionEvent == s_closed) return ConnectionEvent.Closed;
        if (connectionEvent == s_channelChanged) return ConnectionEvent.ChannelChanged;
        if (connectionEvent == s_waitingForAttach) return ConnectionEvent.WaitingForAttach;
        return null;
    }

    // The SDK writes the event to the slot when the future resolves.
    private static unsafe void RequestEvent(ListenerHandle listener, FutureHandle future, IntPtr slot)
    {
        NativeMethods.nabto_client_listener_connection_event(listener, future, (int*)slot);
    }

    // Runs until the connection is stopped or collected. Nothing may escape from here: an exception
    // from an event handler is logged, and the following events are still delivered.
    private async Task ListenAsync(NativeListener<int> listener)
    {
        try
        {
            await foreach (int connectionEvent in listener.ReadAllAsync())
            {
                if (!_connection.TryGetTarget(out var connection))
                {
                    // Nobody can receive the events any more. Leaving the loop frees the listener.
                    break;
                }
                Dispatch(connection, connectionEvent);
            }
        }
        catch (Exception e)
        {
            _client.Logger?.LogError(e, "Reading the connection events ended with an error");
        }
    }

    private void Dispatch(ConnectionImpl connection, int connectionEvent)
    {
        if (ToPublic(connectionEvent) is not { } e)
        {
            _client.Logger?.LogWarning("Ignoring unknown connection event {ConnectionEvent}", connectionEvent);
            return;
        }

        try
        {
            connection.DispatchConnectionEvent(e);
        }
        catch (Exception ex)
        {
            _client.Logger?.LogError(ex, "A connection event handler threw an exception on {ConnectionEvent}", e);
        }
    }

    /// <summary>Stops reading events; the loop ends and frees the listener.</summary>
    public void Stop()
    {
        _listener?.Stop();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Stop();
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        Stop();
        return ValueTask.CompletedTask;
    }
}
