using Microsoft.Extensions.Logging;

namespace Nabto.Edge.Client;

/// <summary>Options for <see cref="NabtoClient.Create"/>.</summary>
public sealed record NabtoClientOptions
{
    /// <summary>
    /// <para>Creates the loggers of the client. The Nabto Edge Client SDK logs with the category
    /// <c>Nabto.Edge.Client.Sdk</c>, and this wrapper with <c>Nabto.Edge.Client</c>. Without a factory
    /// nothing is logged.</para>
    ///
    /// <para>The SDK logger is called on the SDK's own threads, synchronously. It must not block for
    /// long, and must not call the client or objects created from it: the SDK would deadlock. To react
    /// to a log message, queue it and act on it from another thread.</para>
    ///
    /// <para>The SDK only produces the levels which the SDK logger has enabled when the client is
    /// created. Making the logger more verbose later (e.g. by reloading the logging configuration)
    /// does not reach the SDK; making it less verbose does, because each message is checked with
    /// <see cref="ILogger.IsEnabled"/>.</para>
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
