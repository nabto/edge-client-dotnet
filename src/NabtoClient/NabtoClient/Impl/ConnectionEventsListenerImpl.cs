using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;

namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <summary>
/// Reads a connection's events and passes them to its ConnectionEventHandlers. Holds the connection
/// weakly, so it does not keep an unused connection alive.
/// </summary>
internal class ConnectionEventsListenerImpl : IDisposable, IAsyncDisposable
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

        var listener = new NativeListener<int>(client, sizeof(int), RequestEvent, slot => Marshal.ReadInt32(slot));
        int ec = NativeMethods.nabto_client_connection_events_init_listener(connection.Handle, listener.Handle);
        if (ec != NabtoClientError.OK)
        {
            // For example STOPPED when the client is stopped. The connection then gets no events.
            listener.Dispose();
            client.Logger?.LogWarning("Connection events are not available: {Error}", NabtoClientError.GetErrorString(ec));
            return;
        }
        _listener = listener;
        _ = Task.Run(() => ListenAsync(listener));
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
        IConnection.ConnectionEvent e;
        if (connectionEvent == s_connected)
        {
            e = IConnection.ConnectionEvent.Connected;
        }
        else if (connectionEvent == s_closed)
        {
            e = IConnection.ConnectionEvent.Closed;
        }
        else if (connectionEvent == s_channelChanged)
        {
            e = IConnection.ConnectionEvent.ChannelChanged;
        }
        else if (connectionEvent == s_waitingForAttach)
        {
            e = IConnection.ConnectionEvent.WaitingForAttach;
        }
        else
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
