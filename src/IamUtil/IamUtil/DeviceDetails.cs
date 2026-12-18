namespace Nabto.Edge.ClientIam;

/// <summary>Pairing mode - see https://docs.nabto.com/developer/guides/iam/pairing.html#modes. Used when querying a device for details, specifically which pairing modes are enabled on the active connection.</summary>
public enum PairingMode
{
    /// <summary>Allows any client to pair that knows the common open pairing password.</summary>
    PasswordOpen,

    /// <summary>Allows any client to pair that is on the same local network as the device.</summary>
    LocalOpen,

    /// <summary>Allows an invited user to pair, ie a user that knows a username and the specific password for this user.</summary>
    PasswordInvite,

    /// <summary>The same as Local Open pairing - except that after the first user is paired, this pairing mode is disabled.</summary>
    LocalInitial
}

/// <summary>Describes a device: the CBOR object returned by the
/// <see href="https://docs.nabto.com/developer/api-reference/coap/iam/pairing.html">/iam/pairing</see> CoAP endpoint.</summary>
public sealed record DeviceDetails
{
    /// <summary>Pairing modes available on this connection. Modes this library does not know are left out.</summary>
    public IReadOnlySet<PairingMode> Modes { get; init; } = new HashSet<PairingMode>();

    /// <summary>Nabto Edge SDK version.</summary>
    public string? NabtoVersion { get; init; }

    /// <summary>Application version as defined by the device.</summary>
    public string? AppVersion { get; init; }

    /// <summary>Application name as defined by the device.</summary>
    public string? AppName { get; init; }

    /// <summary>Nabto Edge device Product ID.</summary>
    public string? ProductId { get; init; }

    /// <summary>Nabto Edge device Device ID.</summary>
    public string? DeviceId { get; init; }

    /// <summary>Friendly (readable) name of the device.</summary>
    public string? FriendlyName { get; init; }
}
