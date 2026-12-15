namespace Nabto.Edge.Client.Impl;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Nabto.Edge.Client.Impl.Interop;

class FutureImpl : IDisposable, IAsyncDisposable
{

    private readonly FutureHandle _handle;
    private Nabto.Edge.Client.Impl.NabtoClientImpl _client;
    private GCHandle? _gcHandle;

    TaskCompletionSource<int>? _waitTask;

    private static void AssertClientIsAlive(NabtoClientImpl client)
    {
        if (client._disposed)
        {
            throw new ObjectDisposedException("NabtoClient", "The NabtoClient instance associated with this Future instance has been disposed.");
        }
    }

    private void AssertClientIsAlive()
    {
        AssertClientIsAlive(_client);
    }

    public static FutureImpl Create(Nabto.Edge.Client.Impl.NabtoClientImpl client)
    {
        AssertClientIsAlive(client);
        var handle = NabtoHandle.Wrap<FutureHandle>(NativeMethods.nabto_client_future_new(client.Handle), "Future");
        return new FutureImpl(client, handle);
    }

    private FutureImpl(Nabto.Edge.Client.Impl.NabtoClientImpl client, FutureHandle handle)
    {
        _client = client;
        _handle = handle;
    }

    internal FutureHandle Handle
    {
        get
        {
            AssertClientIsAlive();
            return _handle;
        }
    }

    // Called by the SDK on its callback thread. An exception must not escape into native code.
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void CallbackHandler(IntPtr ptr, int ec, IntPtr userData)
    {
        try
        {
            GCHandle gch = GCHandle.FromIntPtr(userData);
            FutureImpl? future = (FutureImpl?)gch.Target;
            future?.HandleCallback(ec);
        }
        catch (Exception e)
        {
            Environment.FailFast("Unexpected exception in the future callback", e);
        }
    }

    private void HandleCallback(int ec)
    {
        var waitTask = _waitTask;
        _waitTask = null;
        _gcHandle?.Free();
        waitTask?.TrySetResult(ec);
    }

    public unsafe Task<int> WaitAsync()
    {
        if (_waitTask != null)
        {
            throw new InvalidOperationException("Already waiting for a callback on the future.");
        }
        AssertClientIsAlive();
        _waitTask = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var task = _waitTask.Task;

        GCHandle handle = GCHandle.Alloc(this);
        _gcHandle = handle;

        int ec = NativeMethods.nabto_client_future_set_callback2(_handle, &CallbackHandler, GCHandle.ToIntPtr(handle));
        if (ec != NabtoClientError.OK)
        {
            // The callback is never called, e.g. STOPPED if the client is stopped.
            HandleCallback(ec);
        }

        return task;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _handle.Dispose();
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        _handle.Dispose();
        return ValueTask.CompletedTask;
    }
}
