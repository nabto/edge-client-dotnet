using Microsoft.Extensions.Logging;

namespace Nabto.Edge.Client;

/// <summary>Options for <see cref="NabtoClient.Create"/>.</summary>
public sealed record NabtoClientOptions
{
    /// <summary>
    /// Creates the loggers of the client. The Nabto Edge Client SDK logs with the category
    /// <c>Nabto.Edge.Client.Sdk</c>, and this wrapper with <c>Nabto.Edge.Client</c>. The SDK only
    /// produces the levels which the SDK logger has enabled. Without a factory nothing is logged.
    /// </summary>
    public ILoggerFactory? LoggerFactory { get; init; }
}

/// <summary>The entry point of the Nabto Edge Client SDK .NET wrapper.</summary>
public static class NabtoClient
{
    /// <summary>The logger category of the messages from the Nabto Edge Client SDK.</summary>
    public const string SdkLogCategory = "Nabto.Edge.Client.Sdk";

    /// <summary>The logger category of the messages from this wrapper.</summary>
    public const string LogCategory = "Nabto.Edge.Client";

    /// <summary>
    /// Create a Nabto Edge client. Connections and mDNS scans are created from it. Dispose it when it is
    /// no longer needed; objects created from it can be disposed before or after it.
    /// </summary>
    /// <param name="options">The options, or null for the defaults.</param>
    /// <returns>The client.</returns>
    /// <exception cref="AllocationException">The SDK could not create the client.</exception>
    public static INabtoClient Create(NabtoClientOptions? options = null)
    {
        return Impl.NabtoClientImpl.Create(options ?? new NabtoClientOptions());
    }
}
