namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

internal sealed class ListenerImpl
{

    private readonly ListenerHandle _handle;
    private Nabto.Edge.Client.Impl.NabtoClientImpl _client;

    internal bool _disposed;

    private static void AssertClientIsAlive(NabtoClientImpl client)
    {
        if (client._disposed)
        {
            throw new ObjectDisposedException("NabtoClient", "The NabtoClient instance associated with this Listener instance has been disposed.");
        }
    }

    private void AssertSelfIsAlive()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException("Listener", "This Listener has been disposed.");
        }
    }


    internal static ListenerImpl Create(Nabto.Edge.Client.Impl.NabtoClientImpl client)
    {
        AssertClientIsAlive(client);
        var handle = NabtoHandle.Wrap<ListenerHandle>(NativeMethods.nabto_client_listener_new(client.Handle), "Listener");
        return new ListenerImpl(client, handle);
    }

    private ListenerImpl(Nabto.Edge.Client.Impl.NabtoClientImpl client, ListenerHandle handle)
    {
        _client = client;
        _handle = handle;
    }

    // Called by the owner while the event loop may be freeing the listener after STOPPED (B24). The
    // handle keeps the listener alive during the stop call, and a stop of a disposed listener is a
    // no-op, as the owner may stop it from its own Dispose().
    internal void Stop()
    {
        try
        {
            NativeMethods.nabto_client_listener_stop(_handle);
        }
        catch (ObjectDisposedException)
        {
        }
    }

    internal ListenerHandle Handle
    {
        get
        {
            AssertSelfIsAlive();
            return _handle;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _disposed = true;
        _handle.Dispose();
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
