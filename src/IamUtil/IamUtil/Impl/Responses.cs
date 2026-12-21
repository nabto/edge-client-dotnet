namespace Nabto.Edge.ClientIam.Impl;

using Nabto.Edge.Client;
using System.Formats.Cbor;
using System.Text;

// Maps CoAP responses to results or IamExceptions.
internal static class Responses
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

    public static IamException Error(IamError e, CoapResponse r)
    {
        return new IamException(GetMessage(e, r), e);
    }

    private static IamException Unhandled(CoapResponse r)
    {
        return new IamException($"StatusCode {r.StatusCode} is unhandled by the code. " + GetMessage(IamError.Failed, r), IamError.Failed);
    }

    /// <summary>Throws for a status code which is not 2xx.</summary>
    public static void CheckStatus(CoapResponse r)
    {
        ushort statusCode = r.StatusCode;
        if (statusCode >= 200 && statusCode < 300)
        {
            return;
        }
        switch (statusCode)
        {
            case 400: throw Error(IamError.InvalidInput, r);
            case 401: throw Error(IamError.AuthenticationError, r);
            case 403: throw Error(IamError.Forbidden, r);
            case 404: throw Error(IamError.IamNotSupported, r); // more specific interpretations of 404 are handled before this
            default: throw Unhandled(r);
        }
    }

    /// <summary>Throws for the status codes of a pairing endpoint.</summary>
    public static void CheckPairingStatus(CoapResponse r)
    {
        switch (r.StatusCode)
        {
            case 201: break;
            case 400: throw Error(IamError.InvalidInput, r);
            case 403: throw Error(IamError.BlockedByDeviceConfiguration, r);
            case 404: throw Error(IamError.PairingModeDisabled, r);
            case 409: throw Error(IamError.UsernameExists, r);
            default: throw Unhandled(r);
        }
    }

    /// <summary>
    /// Checks the status and decodes the CBOR payload with <paramref name="decode"/>. Malformed CBOR,
    /// a missing required value or a value of the wrong type is <see cref="IamError.CannotParseResponse"/>.
    /// </summary>
    public static T Decode<T>(CoapResponse r, Func<CborReader, T> decode)
    {
        CheckStatus(r);
        if (r.ContentFormat is null)
        {
            throw new IamException("The coap response does not contain a content format", IamError.CannotParseResponse);
        }
        if (r.ContentFormat != CoapContentFormat.ApplicationCbor)
        {
            throw new IamException("The content format is not application/cbor", IamError.CannotParseResponse);
        }
        if (r.Payload.IsEmpty)
        {
            throw new IamException("The coap response is missing expected response data", IamError.CannotParseResponse);
        }
        try
        {
            // Lax: accept any well-formed CBOR the device may send, e.g. indefinite lengths.
            var reader = new CborReader(r.Payload, CborConformanceMode.Lax);
            var result = decode(reader);
            if (reader.BytesRemaining != 0)
            {
                throw new IamException("The response has data after the CBOR value", IamError.CannotParseResponse);
            }
            return result;
        }
        catch (Exception e) when (e is not IamException)
        {
            throw new IamException("The response could not be decoded: " + e.Message, IamError.CannotParseResponse, e);
        }
    }
}
