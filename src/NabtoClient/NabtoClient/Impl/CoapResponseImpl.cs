namespace Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Impl.Interop;

/// <inheritdoc />
internal sealed class CoapResponseImpl : Nabto.Edge.Client.ICoapResponse
{
    private CoapRequestImpl _request;

    internal CoapResponseImpl(CoapRequestImpl request)
    {
        _request = request;
    }

    private void AssertRequestIsAlive()
    {
        if (_request._disposed)
        {
            throw new ObjectDisposedException("CoapRequest", "The CoapRequest used for generating this CoapResponse has been disposed.");
        }
    }

    /// <inheritdoc/>
    public ushort GetResponseStatusCode()
    {
        AssertRequestIsAlive();
        ushort statusCode = 0;
        int ec;
        ec = NativeMethods.nabto_client_coap_get_response_status_code(_request.Handle, out statusCode);
        if (ec != 0)
        {
            throw NabtoExceptionFactory.Create(ec);
        }
        return statusCode;
    }

    /// <inheritdoc/>
    public ushort GetResponseContentFormat()
    {
        AssertRequestIsAlive();
        ushort contentFormat = 0;
        int ec = NativeMethods.nabto_client_coap_get_response_content_format(_request.Handle, out contentFormat);
        if (ec != 0)
        {
            throw NabtoExceptionFactory.Create(ec);
        }
        return contentFormat;
    }

    /// <inheritdoc/>
    public unsafe byte[] GetResponsePayload()
    {
        AssertRequestIsAlive();
        int ec = NativeMethods.nabto_client_coap_get_response_payload(_request.Handle, out byte* payload, out nuint length);
        if (ec != 0)
        {
            throw NabtoExceptionFactory.Create(ec);
        }
        return new ReadOnlySpan<byte>(payload, checked((int)length)).ToArray();
    }
}
