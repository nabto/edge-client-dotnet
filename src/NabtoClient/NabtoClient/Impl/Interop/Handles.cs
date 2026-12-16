using System.Runtime.InteropServices;

namespace Nabto.Edge.Client.Impl.Interop;

/// <summary>
/// A native SDK object. Passing it to a <see cref="NativeMethods"/> function keeps it alive for the
/// length of that call, so a Dispose() on another thread can't free the object while the SDK uses
/// it; the free happens when the last call returns.
///
/// Handles don't reference their parent objects: the SDK reference-counts its objects, so they may
/// be freed in any order (a connection after its client, a request after its connection).
/// </summary>
internal abstract class NabtoHandle : SafeHandle
{
    protected NabtoHandle() : base(IntPtr.Zero, ownsHandle: true)
    {
    }

    public override bool IsInvalid => handle == IntPtr.Zero;

    /// <summary>Takes ownership of a pointer returned by a nabto_client_*_new function.</summary>
    internal static T Wrap<T>(IntPtr raw, string what) where T : NabtoHandle, new()
    {
        if (raw == IntPtr.Zero)
        {
            throw new AllocationException($"Could not allocate {what}");
        }
        var h = new T();
        h.SetHandle(raw);
        LiveNativeObjects.HandleCreated();
        return h;
    }

    protected abstract void Free(IntPtr h);

    protected override bool ReleaseHandle()
    {
        Free(handle);
        return true;
    }
}

internal sealed class ClientHandle : NabtoHandle
{
    /// <summary>
    /// The userData of the log callback. Freed after the client, so the SDK never calls back with
    /// a freed handle.
    /// </summary>
    internal GCHandle? LogCallbackData { get; set; }

    protected override void Free(IntPtr h)
    {
        int ec = NativeMethods.nabto_client_free2(h);
        if (ec == NabtoClientError.COULD_BLOCK)
        {
            // Released on an SDK callback thread, where the SDK can't free the client. Free it from
            // the thread pool instead of leaking it.
            ThreadPool.UnsafeQueueUserWorkItem(static state => state.Self.FreeLater(state.Raw), (Self: this, Raw: h), preferLocal: false);
            return;
        }
        Freed();
    }

    private void FreeLater(IntPtr h)
    {
        NativeMethods.nabto_client_free2(h);
        Freed();
    }

    private void Freed()
    {
        LogCallbackData?.Free();
        LogCallbackData = null;
        LiveNativeObjects.HandleFreed();
    }
}

internal sealed class ConnectionHandle : NabtoHandle
{
    protected override void Free(IntPtr h)
    {
        NativeMethods.nabto_client_connection_free(h);
        LiveNativeObjects.HandleFreed();
    }
}

internal sealed class CoapHandle : NabtoHandle
{
    protected override void Free(IntPtr h)
    {
        NativeMethods.nabto_client_coap_free(h);
        LiveNativeObjects.HandleFreed();
    }
}

internal sealed class StreamHandle : NabtoHandle
{
    protected override void Free(IntPtr h)
    {
        NativeMethods.nabto_client_stream_free(h);
        LiveNativeObjects.HandleFreed();
    }
}

internal sealed class TcpTunnelHandle : NabtoHandle
{
    protected override void Free(IntPtr h)
    {
        NativeMethods.nabto_client_tcp_tunnel_free(h);
        LiveNativeObjects.HandleFreed();
    }
}

internal sealed class FutureHandle : NabtoHandle
{
    protected override void Free(IntPtr h)
    {
        NativeMethods.nabto_client_future_free(h);
        LiveNativeObjects.HandleFreed();
    }
}

internal sealed class ListenerHandle : NabtoHandle
{
    private IntPtr _slot;

    /// <summary>
    /// Allocates the native memory the SDK writes the listener's values to. It is freed only after
    /// the listener is: freeing the listener stops it on the SDK's io thread, which ends any
    /// outstanding request, so the SDK can't write to the memory afterwards (B27). Freeing it earlier
    /// is not safe even after the request's future reported STOPPED: when the client is being
    /// stopped, the future can report STOPPED before the request has ended, and the SDK then
    /// still delivers queued events into the memory.
    /// </summary>
    internal IntPtr AllocateSlot(int size)
    {
        if (_slot != IntPtr.Zero)
        {
            throw new InvalidOperationException("The listener already has a slot.");
        }
        _slot = Marshal.AllocHGlobal(size);
        LiveNativeObjects.MemoryAllocated();
        return _slot;
    }

    protected override void Free(IntPtr h)
    {
        NativeMethods.nabto_client_listener_free(h);
        LiveNativeObjects.HandleFreed();
        if (_slot != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(_slot);
            _slot = IntPtr.Zero;
            LiveNativeObjects.MemoryFreed();
        }
    }
}
