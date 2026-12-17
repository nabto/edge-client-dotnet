namespace Nabto.Edge.Client;

/// <summary>How an mDNS result changes the set of services the client knows.</summary>
public enum MdnsAction
{
    /// <summary>A service was found.</summary>
    Add,
    /// <summary>A known service changed, e.g. its TXT items.</summary>
    Update,
    /// <summary>A known service is gone.</summary>
    Remove,
}

/// <summary>A result of <see cref="INabtoClient.ScanMdnsAsync"/>.</summary>
/// <param name="ServiceInstanceName">The name of the service instance. It identifies the service:
/// use it as the key when keeping a set of services up to date with <paramref name="Action"/>.</param>
/// <param name="ProductId">The product id of the device, or null if the device does not announce one.</param>
/// <param name="DeviceId">The device id of the device, or null if the device does not announce one.</param>
/// <param name="Action">How the result changes the set of services.</param>
/// <param name="TxtItems">The TXT items of the service, e.g. <c>fn</c> for the device's friendly name;
/// empty if it has none.</param>
public sealed record MdnsResult(string ServiceInstanceName, string? ProductId, string? DeviceId,
    MdnsAction Action, IReadOnlyDictionary<string, string> TxtItems);
