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

    /// <summary>
    /// Keeps the native object from being freed until the returned value is disposed, also across
    /// awaits, where a dispose on another thread would otherwise free it at once.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The handle is already freed.</exception>
    internal HandleUse Use()
    {
        bool added = false;
        DangerousAddRef(ref added);
        return new HandleUse(this);
    }

    internal readonly struct HandleUse : IDisposable
    {
        private readonly NabtoHandle _handle;

        internal HandleUse(NabtoHandle handle)
        {
            _handle = handle;
        }

        public void Dispose()
        {
            _handle.DangerousRelease();
        }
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

    protected override unsafe void Free(IntPtr h)
    {
        if (LogCallbackData != null)
        {
            // The header asks for the log callback to be removed before it becomes invalid. This
            // waits for log calls in progress, and only takes the SDK's logger lock, so it may be
            // called on any thread except in the log callback, where the client is never freed.
            NativeMethods.nabto_client_set_log_callback_raw(h, null, IntPtr.Zero);
        }
        int ec = NativeMethods.nabto_client_free2(h);
        if (ec == ErrorCodes.CouldBlock)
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
    /// <summary>
    /// The native memory the SDK writes the length of a completed read to. Only one read is in
    /// progress at a time, so one slot serves all reads. Freeing the stream aborts a pending read,
    /// but the SDK writes the length later, on its io thread; a read therefore holds a
    /// <see cref="NabtoHandle.Use"/> of the handle until its future resolves, so the slot is freed
    /// only after that write.
    /// </summary>
    internal IntPtr ReadLengthSlot { get; } = AllocateReadLengthSlot();

    private static IntPtr AllocateReadLengthSlot()
    {
        var slot = Marshal.AllocHGlobal(IntPtr.Size);
        LiveNativeObjects.MemoryAllocated();
        return slot;
    }

    protected override void Free(IntPtr h)
    {
        NativeMethods.nabto_client_stream_free(h);
        LiveNativeObjects.HandleFreed();
        Marshal.FreeHGlobal(ReadLengthSlot);
        LiveNativeObjects.MemoryFreed();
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
