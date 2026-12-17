namespace Nabto.Edge.ClientIam.Impl;

using Nabto.Edge.Client;
using System.Text;

internal class IamExceptionImpl
{
    private static string GetMessage(IamError e, CoapResponse r)
    {
        // Without a content format there may still be a UTF-8 text error message in the response.
        if (r.ContentFormat is null or CoapContentFormat.TextPlain && !r.Payload.IsEmpty)
        {
            try
            {
                var s = Encoding.UTF8.GetString(r.Payload.Span);
                return e.ToString() + ". Details: " + s + ".";
            }
            catch
            {
            }
        }
        return e.ToString();
    }

    public static IamException Create(IamError e)
    {
        return new IamException(e.ToString(), e);
    }

    public static IamException Create(IamError e, CoapResponse r)
    {
        return new IamException(GetMessage(e, r), e);
    }

    public static IamException Create(IamError e, CoapResponse r, ushort statusCode)
    {
        return new IamException($"StatusCode {statusCode} is unhandled by the code. " + GetMessage(e, r), e);
    }

    public static void HandleDefaultCoap(CoapResponse r)
    {
        ushort statusCode = r.StatusCode;
        if (statusCode >= 200 && statusCode < 300)
        {
            return;
        }
        switch (statusCode)
        {
            case 400: throw Create(IamError.INVALID_INPUT, r);
            case 401: throw Create(IamError.AUTHENTICATION_ERROR, r);
            case 403: throw Create(IamError.FORBIDDEN, r);
            case 404: throw Create(IamError.IAM_NOT_SUPPORTED, r); // more specific interpretations of 404 are handled before invoking this default handler
            default: throw Create(IamError.FAILED, r, statusCode);
        }
    }

    public static byte[] HandleDefaultCoapCborPayload(CoapResponse r)
    {
        HandleDefaultCoap(r);
        if (r.ContentFormat is null)
        {
            throw new IamException("The coap response does not contain a content format", IamError.CANNOT_PARSE_RESPONSE);
        }
        if (r.ContentFormat != CoapContentFormat.ApplicationCbor)
        {
            throw new IamException("The content format is not application/cbor", IamError.CANNOT_PARSE_RESPONSE);
        }
        if (r.Payload.IsEmpty)
        {
            throw new IamException("The coap response is missing expected response data", IamError.CANNOT_PARSE_RESPONSE);
        }
        return r.Payload.ToArray();
    }
};
