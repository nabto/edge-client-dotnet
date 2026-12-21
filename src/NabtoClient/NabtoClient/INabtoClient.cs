using Microsoft.Extensions.Logging;

namespace Nabto.Edge.Client;


/// <summary>
/// A Nabto Edge client: the entry point for connecting to Nabto Edge devices. Create it with
/// <see cref="NabtoClient.Create"/>; it creates connections and private keys, and scans for local
/// devices.
///
/// <see cref="IDisposable.Dispose"/> stops the client and frees it. Objects created from the client
/// may be disposed before or after it; their pending operations fail with
/// <see cref="NabtoErrorCode.Stopped"/>. After the client is disposed, its members, and those of its
/// connections, throw <see cref="ObjectDisposedException"/>, except <c>Dispose</c> and <c>DisposeAsync</c>.
/// </summary>
public interface INabtoClient : IDisposable, IAsyncDisposable
{
    /// <summary>The version of the Nabto Edge Client SDK, e.g. 5.16.1.</summary>
    public string SdkVersion { get; }

    /// <summary>
    /// Create a private key for connections, PEM encoded. The key identifies the client to devices,
    /// so it is normally created once, stored securely, and then given to each connection as
    /// <see cref="ConnectionOptions.PrivateKey"/>.
    /// </summary>
    /// <returns>The private key in PEM format.</returns>
    /// <exception cref="NabtoException">The key could not be created.</exception>
    public string CreatePrivateKey();

    /// <summary>
    /// Create a connection with the given options. Connect it with <see cref="INabtoConnection.ConnectAsync"/>.
    /// </summary>
    /// <param name="options">The options, e.g. product id, device id, private key and server connect token.</param>
    /// <returns>The connection.</returns>
    /// <exception cref="ArgumentException">An option is invalid.</exception>
    /// <exception cref="AllocationException">The SDK could not create the connection.</exception>
    public INabtoConnection CreateConnection(ConnectionOptions options);

    /// <summary>
    /// Scan for devices on the local network with mDNS. The scan starts when the enumeration starts
    /// and runs until the enumeration is stopped, e.g. by leaving the <c>await foreach</c>, or the token
    /// is cancelled. Each enumeration is a scan of its own. Results already cached by the SDK come first.
    /// </summary>
    /// <param name="subtype">The mDNS subtype to scan for. If empty, <c>_nabto._udp.local</c> is
    /// scanned; otherwise <c>[subtype]._sub._nabto._udp.local</c>.</param>
    /// <param name="cancellationToken">Stops the scan. The enumeration then throws
    /// <see cref="OperationCanceledException"/>.</param>
    /// <returns>The results, as they arrive.</returns>
    /// <exception cref="NabtoException">The scan could not start, e.g. with <see cref="NabtoErrorCode.Stopped"/>.
    /// If the client is stopped or disposed during the scan, the enumeration ends.</exception>
    /// <exception cref="AllocationException">The SDK could not create the scan.</exception>
    public IAsyncEnumerable<MdnsResult> ScanMdnsAsync(string subtype = "", CancellationToken cancellationToken = default);

    /// <summary>
    /// Set a logger for getting log information from the SDK. It replaces the loggers created from
    /// <see cref="NabtoClientOptions.LoggerFactory"/>, for the SDK's messages and the wrapper's own.
    ///
    /// The logger is called on SDK threads and must not call methods on the client or objects created
    /// from it: depending on the thread, <see cref="Stop"/> then fails with <see cref="NabtoErrorCode.CouldBlock"/>
    /// or deadlocks.
    /// </summary>
    /// <param name="logger">The logger to set.</param>
    [Obsolete("Use NabtoClientOptions.LoggerFactory with NabtoClient.Create. SetLogger will be removed in a later version.")]
    public void SetLogger(ILogger logger);

    /// <summary>
    /// Stop the client. Pending operations (connects, CoAP requests, stream and tunnel operations) fail
    /// with <see cref="NabtoException"/> with <see cref="NabtoErrorCode.Stopped"/>, and mDNS scans and
    /// connection event sequences end. Operations started after the client is stopped, and methods
    /// which need the running client (e.g. <see cref="INabtoConnection.UpdateOptions(ConnectionOptions)"/>),
    /// fail the same way. This blocks until all pending callbacks are handled. The client must still be
    /// disposed; <see cref="IDisposable.Dispose"/> also stops it.
    /// </summary>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.CouldBlock"/> if called from
    /// an SDK future callback thread.</exception>
    public void Stop();
}
