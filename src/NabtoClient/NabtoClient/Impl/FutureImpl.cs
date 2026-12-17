namespace Nabto.Edge.Client.Impl;
using Microsoft.Extensions.Logging;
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
            // No callback will come: STOPPED, because the client is stopped or being stopped. The
            // operation may still be running in the SDK, though, and write to its output memory
            // (B27). Wait for the SDK to resolve the future, so callers only free that memory
            // afterwards; stopping the client resolves the futures of its operations. The wait is
            // bounded, so an operation which is never resolved can't hang the caller.
            var started = System.Diagnostics.Stopwatch.StartNew();
            int resolved = NativeMethods.nabto_client_future_timed_wait(_handle, 10000);
            HandleCallback(resolved == NabtoClientError.FUTURE_NOT_RESOLVED ? ec : resolved);
            // Only after the future is completed: a throwing logger must not skip that.
            try
            {
                _client.Logger?.LogDebug("set_callback2 returned {Error}; the future resolved with {Resolved} after {Milliseconds} ms",
                    NabtoClientError.GetErrorString(ec), NabtoClientError.GetErrorString(resolved), started.ElapsedMilliseconds);
            }
            catch
            {
            }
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
