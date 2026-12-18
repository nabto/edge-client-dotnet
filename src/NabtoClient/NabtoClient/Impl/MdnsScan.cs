using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <summary>An mDNS scan, read through an SDK listener.</summary>
internal static class MdnsScan
{
    private static readonly IReadOnlyDictionary<string, string> s_noTxtItems = new Dictionary<string, string>();

    /// <summary>
    /// The results of a scan of its own; the listener is created when the enumeration starts.
    /// Results with an unknown action are skipped.
    /// </summary>
    internal static async IAsyncEnumerable<MdnsResult> ScanAsync(NabtoClientImpl client, string subtype,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var listener = new NativeListener<MdnsResult?>(client, IntPtr.Size, RequestResult, ReadResult);
        int ec = NativeMethods.nabto_client_mdns_resolver_init_listener(client.Handle, listener.Handle, subtype);
        if (ec != ErrorCodes.Ok)
        {
            listener.Dispose();
            throw NabtoExceptionFactory.Create(ec);
        }
        await foreach (var result in listener.ReadAllAsync(cancellationToken).ConfigureAwait(false))
        {
            if (result != null)
            {
                yield return result;
            }
        }
    }

    // The SDK writes the result pointer to the slot when the future resolves.
    private static unsafe void RequestResult(ListenerHandle listener, FutureHandle future, IntPtr slot)
    {
        NativeMethods.nabto_client_listener_new_mdns_result(listener, future, (IntPtr*)slot);
    }

    // Copies the result out of the native result, which is freed right away.
    private static MdnsResult? ReadResult(IntPtr slot)
    {
        IntPtr result = Marshal.ReadIntPtr(slot);
        LiveNativeObjects.HandleCreated();
        try
        {
            return Copy(result);
        }
        finally
        {
            NativeMethods.nabto_client_mdns_result_free(result);
            LiveNativeObjects.HandleFreed();
        }
    }

    private static unsafe MdnsResult? Copy(IntPtr result)
    {
        if (ToAction(NativeMethods.nabto_client_mdns_result_get_action(result)) is not { } action)
        {
            return null;
        }
        return new MdnsResult(
            Utf8.FromSdk(NativeMethods.nabto_client_mdns_result_get_service_instance_name(result)),
            NullIfEmpty(Utf8.FromSdk(NativeMethods.nabto_client_mdns_result_get_product_id(result))),
            NullIfEmpty(Utf8.FromSdk(NativeMethods.nabto_client_mdns_result_get_device_id(result))),
            action,
            ParseTxtItems(Utf8.FromSdkOrNull(NativeMethods.nabto_client_mdns_result_get_txt_items(result))));
    }

    // The SDK returns "" when the device doesn't announce the id (Q2).
    private static string? NullIfEmpty(string s) => s.Length == 0 ? null : s;

    // The values of NabtoClientMdnsAction in nabto_client.h.
    private static MdnsAction? ToAction(int action) => action switch
    {
        0 => MdnsAction.Add,
        1 => MdnsAction.Update,
        2 => MdnsAction.Remove,
        _ => null,
    };

    // The SDK gives the TXT items as a JSON object of strings.
    private static IReadOnlyDictionary<string, string> ParseTxtItems(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return s_noTxtItems;
        }
        try
        {
            return JsonSerializer.Deserialize(json, JsonContext.Default.DictionaryStringString) ?? s_noTxtItems;
        }
        catch (JsonException)
        {
            return s_noTxtItems;
        }
    }
}
