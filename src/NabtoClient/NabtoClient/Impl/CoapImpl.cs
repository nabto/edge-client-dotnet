namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <summary>One CoAP request: create it, execute it, copy the response out and free it.</summary>
internal static class CoapImpl
{
    internal static async Task<CoapResponse> ExecuteAsync(NabtoClientImpl client, ConnectionImpl connection,
        CoapMethod method, string path, ReadOnlyMemory<byte> payload, CoapContentFormat? contentFormat,
        CancellationToken cancellationToken)
    {
        if (contentFormat is null && !payload.IsEmpty)
        {
            throw new ArgumentException("A payload needs a content format.", nameof(contentFormat));
        }
        if (client._disposed)
        {
            throw new ObjectDisposedException("NabtoClient", "The NabtoClient instance associated with this Connection has been disposed.");
        }
        cancellationToken.ThrowIfCancellationRequested();

        using var handle = NabtoHandle.Wrap<CoapHandle>(NativeMethods.nabto_client_coap_new(connection.Handle, MethodName(method), path), "CoapRequest");
        if (contentFormat is { } format)
        {
            SetPayload(handle, format, payload.Span);
        }
        await NativeAsync.RunAsync(client,
            future => NativeMethods.nabto_client_coap_execute(handle, future),
            () => NativeMethods.nabto_client_coap_stop(handle),
            cancellationToken).ConfigureAwait(false);
        // The connection must not be collected, and its finalizer stop it, while the request runs (B5).
        GC.KeepAlive(connection);
        return ReadResponse(handle);
    }

    private static string MethodName(CoapMethod method)
    {
        return method switch
        {
            CoapMethod.Get => "GET",
            CoapMethod.Post => "POST",
            CoapMethod.Put => "PUT",
            CoapMethod.Delete => "DELETE",
            _ => throw new ArgumentOutOfRangeException(nameof(method), method, "Unknown CoAP method"),
        };
    }

    // The SDK copies the payload. An empty payload gives a null pointer with length 0 (B10).
    private static unsafe void SetPayload(CoapHandle handle, CoapContentFormat format, ReadOnlySpan<byte> payload)
    {
        int ec;
        fixed (byte* data = payload)
        {
            ec = NativeMethods.nabto_client_coap_set_request_payload(handle, (ushort)format, data, (nuint)payload.Length);
        }
        if (ec != ErrorCodes.Ok)
        {
            throw NabtoExceptionFactory.Create(ec);
        }
    }

    // The SDK reports a missing content format or payload as NO_DATA.
    private static unsafe CoapResponse ReadResponse(CoapHandle handle)
    {
        int ec = NativeMethods.nabto_client_coap_get_response_status_code(handle, out ushort statusCode);
        if (ec != ErrorCodes.Ok)
        {
            throw NabtoExceptionFactory.Create(ec);
        }

        CoapContentFormat? contentFormat = null;
        ec = NativeMethods.nabto_client_coap_get_response_content_format(handle, out ushort format);
        if (ec == ErrorCodes.Ok)
        {
            contentFormat = (CoapContentFormat)format;
        }
        else if (ec != ErrorCodes.NoData)
        {
            throw NabtoExceptionFactory.Create(ec);
        }

        byte[] payload = Array.Empty<byte>();
        ec = NativeMethods.nabto_client_coap_get_response_payload(handle, out byte* data, out nuint length);
        if (ec == ErrorCodes.Ok)
        {
            payload = new ReadOnlySpan<byte>(data, checked((int)length)).ToArray();
        }
        else if (ec != ErrorCodes.NoData)
        {
            throw NabtoExceptionFactory.Create(ec);
        }

        return new CoapResponse(statusCode, contentFormat, payload);
    }
}
