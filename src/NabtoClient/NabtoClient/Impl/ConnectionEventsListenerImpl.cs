using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;

namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;


internal class ConnectionEventsListenerImpl : IDisposable, IAsyncDisposable
{
    private System.WeakReference<ConnectionImpl> _connection;

    private ListenerImpl _listener;

    private FutureImpl _connectionEventsFuture;

    private NabtoClientImpl _client;

    private Task _eventsListenerTask;

    private bool _disposed;
    private bool _stopped = false;

    private void AssertConnectionIsAlive(ConnectionImpl connection)
    {
        if (connection._disposed)
        {
            throw new ObjectDisposedException("Connection", "The Connection instance associated with this ConnectionEventsListener instance has been disposed.");
        }
    }

    private void AssertListenerIsAlive()
    {
        if (_listener._disposed)
        {
            throw new ObjectDisposedException("ConnectionEventsListener", "The Listener instance associated with this ConnectionEventsListener instance has been disposed.");
        }
    }


    /// <inheritdoc />
    public ConnectionEventsListenerImpl(ConnectionImpl connection, Nabto.Edge.Client.Impl.NabtoClientImpl client)
    {
        _connection = new System.WeakReference<ConnectionImpl>(connection);
        _client = client;

        _listener = ListenerImpl.Create(client);
        _connectionEventsFuture = FutureImpl.Create(client);

        AssertConnectionIsAlive(connection);
        AssertListenerIsAlive();

        NativeMethods.nabto_client_connection_events_init_listener(connection.GetHandle(), _listener.GetHandle());
        _eventsListenerTask = Task.Run(startListenEvents);
    }

    /// <inheritdoc />
    public void Stop()
    {
        if (_stopped)
        {
            return;
        }
        _stopped = true;
        _listener.Stop();
    }

    // An async method can't use pointers, so the call with the pointer to the slot is made here.
    private static unsafe void RequestEvent(IntPtr listener, IntPtr future, IntPtr eventSlot)
    {
        NativeMethods.nabto_client_listener_connection_event(listener, future, (int*)eventSlot);
    }

    /// <inheritdoc />
    public async Task startListenEvents()
    {
        // The SDK writes each event here when the future resolves, after the call which asked for it
        // has returned, so it lives in native memory, which the garbage collector does not move.
        IntPtr eventSlot = Marshal.AllocHGlobal(sizeof(int));
        LiveNativeObjects.MemoryAllocated();
        try
        {
            await ListenEventsAsync(eventSlot);
        }
        finally
        {
            // Every way out of the loop is after the future resolved, so the SDK no longer writes here.
            Marshal.FreeHGlobal(eventSlot);
            LiveNativeObjects.MemoryFreed();
        }
    }

    private async Task ListenEventsAsync(IntPtr eventSlot)
    {
        while (true)
        {
            AssertListenerIsAlive();
            RequestEvent(_listener.GetHandle(), _connectionEventsFuture.GetHandle(), eventSlot);
            var ec = await _connectionEventsFuture.WaitAsync();
            if (ec == 0)
            {
                var connectionEvent = Marshal.ReadInt32(eventSlot);
                ConnectionImpl? connection;
                if (!_connection.TryGetTarget(out connection))
                {
                    return;
                }
                if (connectionEvent == NativeMethods.NABTO_CLIENT_CONNECTION_EVENT_CONNECTED_value())
                {
                    connection?.DispatchConnectionEvent(Nabto.Edge.Client.IConnection.ConnectionEvent.Connected);
                }
                else if (connectionEvent == NativeMethods.NABTO_CLIENT_CONNECTION_EVENT_CLOSED_value())
                {
                    connection?.DispatchConnectionEvent(Nabto.Edge.Client.IConnection.ConnectionEvent.Closed);
                }
                else if (connectionEvent == NativeMethods.NABTO_CLIENT_CONNECTION_EVENT_CHANNEL_CHANGED_value())
                {
                    connection?.DispatchConnectionEvent(Nabto.Edge.Client.IConnection.ConnectionEvent.ChannelChanged);
                }
                else if (connectionEvent == NativeMethods.NABTO_CLIENT_CONNECTION_EVENT_WAITING_FOR_ATTACH_value())
                {
                    connection?.DispatchConnectionEvent(Nabto.Edge.Client.IConnection.ConnectionEvent.WaitingForAttach);
                }
                else
                {
                    _client.Logger?.LogWarning("Ignoring unknown connection event {ConnectionEvent}", connectionEvent);
                }
            }
            else if (ec == Nabto.Edge.Client.NabtoClientError.STOPPED)
            {
                _listener.Dispose();
                _connectionEventsFuture.Dispose();
                return;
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
    ~ConnectionEventsListenerImpl()
    {
        Dispose(false);
    }

    /// <summary>Do the actual resource disposal here</summary>
    protected void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                Stop();
            }
            _disposed = true;
        }
    }


};
