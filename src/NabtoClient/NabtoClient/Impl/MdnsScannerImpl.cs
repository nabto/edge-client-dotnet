using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

internal sealed class MdnsResultImpl : Nabto.Edge.Client.MdnsResult
{
    internal static unsafe MdnsResultImpl Create(IntPtr result)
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

internal sealed class MdnsScannerImpl : Nabto.Edge.Client.IMdnsScanner
{
    private readonly Nabto.Edge.Client.Impl.NabtoClientImpl _client;
    private readonly string _subtype;
    private NativeListener<MdnsResultImpl>? _listener;
    private bool _disposed;

    /// <inheritdoc/>
    public Nabto.Edge.Client.IMdnsScanner.ResultHandler? Handlers { get; set; }

    internal static Nabto.Edge.Client.IMdnsScanner Create(Nabto.Edge.Client.Impl.NabtoClientImpl client, string subtype)
    {
        return new MdnsScannerImpl(client, subtype);
    }

    private MdnsScannerImpl(Nabto.Edge.Client.Impl.NabtoClientImpl client, string subtype)
    {
        _client = client;
        _subtype = subtype;
    }

    /// <inheritdoc/>
    public void Start()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException("MdnsScanner", "The MdnsScanner has been disposed.");
        }
        if (_listener != null)
        {
            throw new InvalidOperationException("The MdnsScanner has already been started. Create a new scanner to scan again.");
        }
        var listener = new NativeListener<MdnsResultImpl>(_client, IntPtr.Size, RequestResult, ReadResult);
        int ec = NativeMethods.nabto_client_mdns_resolver_init_listener(_client.Handle, listener.Handle, _subtype);
        if (ec != ErrorCodes.Ok)
        {
            listener.Dispose();
            throw NabtoExceptionFactory.Create(ec);
        }
        _listener = listener;
        _ = Task.Run(() => ListenAsync(listener));
    }

    // Runs until the scanner is stopped. Nothing may escape from here: an exception from a result
    // handler is logged and the scan goes on.
    private async Task ListenAsync(NativeListener<MdnsResultImpl> listener)
    {
        try
        {
            await foreach (var result in listener.ReadAllAsync())
            {
                try
                {
                    Handlers?.Invoke(result);
                }
                catch (Exception e)
                {
                    _client.Logger?.LogError(e, "An mDNS result handler threw an exception");
                }
            }
        }
        catch (Exception e)
        {
            _client.Logger?.LogError(e, "The mDNS scan ended with an error");
        }
    }

    // The SDK writes the result pointer to the slot when the future resolves.
    private static unsafe void RequestResult(ListenerHandle listener, FutureHandle future, IntPtr slot)
    {
        NativeMethods.nabto_client_listener_new_mdns_result(listener, future, (IntPtr*)slot);
    }

    // Copies the result out of the native result, which is freed right away.
    private static MdnsResultImpl ReadResult(IntPtr slot)
    {
        IntPtr result = Marshal.ReadIntPtr(slot);
        LiveNativeObjects.HandleCreated();
        try
        {
            return MdnsResultImpl.Create(result);
        }
        finally
        {
            NativeMethods.nabto_client_mdns_result_free(result);
            LiveNativeObjects.HandleFreed();
        }
    }

    /// <inheritdoc/>
    public void Stop()
    {
        _listener?.Stop();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;
        Stop();
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
