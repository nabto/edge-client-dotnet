namespace Nabto.Edge.Client;

/// <summary>The method of a CoAP request.</summary>
public enum CoapMethod
{
    /// <summary>GET</summary>
    Get,

    /// <summary>POST</summary>
    Post,

    /// <summary>PUT</summary>
    Put,

    /// <summary>DELETE</summary>
    Delete,
}

/// <summary>
/// Often used CoAP content formats. Any other format from
/// https://www.iana.org/assignments/core-parameters/core-parameters.xhtml can be used by casting its
/// number, e.g. <c>(CoapContentFormat)11542</c>.
/// </summary>
public enum CoapContentFormat : ushort
{
    /// <summary>text/plain; charset=utf-8</summary>
    TextPlain = 0,

    /// <summary>application/xml</summary>
    ApplicationXml = 41,

    /// <summary>application/octet-stream</summary>
    ApplicationOctetStream = 42,

    /// <summary>application/json</summary>
    ApplicationJson = 50,

    /// <summary>application/cbor</summary>
    ApplicationCbor = 60,
}

/// <summary>
/// The response to a CoAP request, copied from the SDK when the request completed.
/// </summary>
/// <param name="StatusCode">The CoAP status code, e.g. 205 for "Content".</param>
/// <param name="ContentFormat">The content format of the payload, or null if the response has none.</param>
/// <param name="Payload">The payload, empty if the response has none.</param>
public sealed record CoapResponse(ushort StatusCode, CoapContentFormat? ContentFormat, ReadOnlyMemory<byte> Payload);
