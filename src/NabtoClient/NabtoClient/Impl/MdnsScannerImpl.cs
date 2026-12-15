using System.Runtime.InteropServices;
using System.Text.Json;

namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

internal class MdnsResultImpl : Nabto.Edge.Client.MdnsResult
{
    public static unsafe MdnsResultImpl Create(IntPtr result)
    {
        string serviceInstanceName = Utf8.FromSdk(NativeMethods.nabto_client_mdns_result_get_service_instance_name(result));
        string productId = Utf8.FromSdk(NativeMethods.nabto_client_mdns_result_get_product_id(result));
        string deviceId = Utf8.FromSdk(NativeMethods.nabto_client_mdns_result_get_device_id(result));
        int action = NativeMethods.nabto_client_mdns_result_get_action(result);
        string? txtItemsString = Utf8.FromSdkOrNull(NativeMethods.nabto_client_mdns_result_get_txt_items(result));
        Dictionary<string, string>? txtItems = null;
        try
        {
            if (txtItemsString != null)
            {
                txtItems = JsonSerializer.Deserialize<Dictionary<string, string>>(txtItemsString);
            }
        }
        catch
        {
            // txtItems is null
        }
        return new MdnsResultImpl
        {
            ServiceInstanceName = serviceInstanceName,
            ProductId = productId,
            DeviceId = deviceId,
            Action = (Client.MdnsResult.MdnsAction)action,
            TxtItems = txtItems
        };
    }
}

internal class MdnsScannerImpl : Nabto.Edge.Client.IMdnsScanner
{
    private Nabto.Edge.Client.Impl.NabtoClientImpl _client;
    private ListenerImpl _listener;
    private FutureImpl _future;
    private string _subtype;
    private bool _disposed;

    private bool _stopped;

    /// <inheritdoc/>
    public Nabto.Edge.Client.IMdnsScanner.ResultHandler? Handlers { get; set; }

    internal static Nabto.Edge.Client.IMdnsScanner Create(Nabto.Edge.Client.Impl.NabtoClientImpl client, string subtype)
    {
        var listener = ListenerImpl.Create(client);
        var future = FutureImpl.Create(client);
        return new MdnsScannerImpl(client, future, listener, subtype);
    }

    private MdnsScannerImpl(Nabto.Edge.Client.Impl.NabtoClientImpl client, FutureImpl future, ListenerImpl listener, string subtype)
    {
        _client = client;
        _future = future;
        _listener = listener;
        _subtype = subtype;
    }

    /// <inheritdoc/>
    public void Start()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException("MdnsScanner", "The MdnsScanner has been disposed.");
        }
        int ec = NativeMethods.nabto_client_mdns_resolver_init_listener(_client.GetHandle(), _listener.GetHandle(), _subtype);
        if (ec != 0)
        {
            throw NabtoExceptionFactory.Create(ec);
        }
        StartListen();
    }

    /// <inheritdoc/>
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
    private static unsafe void RequestResult(IntPtr listener, IntPtr future, IntPtr resultSlot)
    {
        NativeMethods.nabto_client_listener_new_mdns_result(listener, future, (IntPtr*)resultSlot);
    }

    private async void StartListen()
    {
        // The SDK writes each result pointer here after the call which asked for it has returned,
        // so it lives in native memory, which the garbage collector does not move.
        IntPtr resultSlot = Marshal.AllocHGlobal(IntPtr.Size);
        LiveNativeObjects.MemoryAllocated();

        while (true)
        {
            RequestResult(_listener.GetHandle(), _future.GetHandle(), resultSlot);
            var ec = await _future.WaitAsync();

            if (ec == 0)
            {
                LiveNativeObjects.HandleCreated();
                IntPtr mdnsResult = Marshal.ReadIntPtr(resultSlot);
                MdnsResultImpl r = MdnsResultImpl.Create(mdnsResult);
                Handlers?.Invoke(r);
                NativeMethods.nabto_client_mdns_result_free(mdnsResult);
                LiveNativeObjects.HandleFreed();
            }
            else if (ec == NabtoClientError.STOPPED)
            {
                _listener.Dispose();
                _future.Dispose();
                Marshal.FreeHGlobal(resultSlot);
                LiveNativeObjects.MemoryFreed();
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
    ~MdnsScannerImpl()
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
}
