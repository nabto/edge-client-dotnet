using Nabto.Edge.Client;
using System;
using Microsoft.Extensions.Logging;

namespace Nabto.Edge.Client;


/**
 * <summary>
 *
 * <para>This interface is the main entry point for the Nabto Edge Client SDK .Net wrapper.</para>
 *
 * <para>It enables you to create a connection object, used to connect to a Nabto Edge Embedded device. And it provides misc
 * support functions: Create a private key (mandatory to later connect to a device), get the SDK version.
 * Create it with <see cref="NabtoClient.Create"/>.</para>
 *
 * </summary>
 */
public interface INabtoClient : IDisposable, IAsyncDisposable
{
    /**
     * <summary>
     * The version of the Nabto Edge Client SDK, e.g. 5.16.1.
     * </summary>
     */
    public string SdkVersion { get; }

    /**
     * <summary>
     *
     * <para>Create a private key and return the private key as a pem encoded string.</para>
     *
     * <para>The result is normally stored in a device specific secure location and retrieved whenever a new connection
     * is established, passed on to a Connection object using `setPrivateKey()`.</para>
     *
     * </summary>
     * <exception cref="NabtoException">FAILED if key could not be created</exception>
     * <returns>
     *     the private key as a pem encoded string.
     * </returns>
     */
    public string CreatePrivateKey();

    /// <summary>
    /// Create a connection with the given options. Connect it with <see cref="INabtoConnection.ConnectAsync"/>.
    /// </summary>
    /// <param name="options">The options, e.g. product id, device id, private key and server connect token.</param>
    /// <returns>The connection.</returns>
    /// <exception cref="ArgumentException">An option is invalid.</exception>
    /// <exception cref="AllocationException">The SDK could not create the connection.</exception>
    public INabtoConnection CreateConnection(ConnectionOptions options);

    /**
     * <summary>
     * Create an mDNS scanner to discover local devices. Returned object must be kept alive while in use.
     * </summary>
     * <param name="subtype"> the mDNS subtype to scan for: If the empty string, the mDNS subtype
     * `_nabto._udp.local` is located; if subtype is specified, `[subtype]._sub._nabto._udp.local` is located.</param>
     *     
     * <exception cref="AllocationException"> if the underlying SDK fails allocating resources needed.</exception>
     * <returns>
     *     The MdnsScanner
     * </returns>
     */
    public IMdnsScanner CreateMdnsScanner(string subtype = "");

    /**
     * <summary>
     * Set a logger for getting log information from the SDK. It replaces the loggers created from
     * <see cref="NabtoClientOptions.LoggerFactory"/>, for the SDK's messages and the wrapper's own.
     *
     * The logger is called on SDK threads and must not call methods on the client or objects created
     * from it: depending on the thread, <c>Stop()</c> then fails with <see cref="NabtoErrorCode.CouldBlock"/>
     * or deadlocks.
     * </summary>
     * <param name="logger"> The logger to set.</param>
     */
    [Obsolete("Use NabtoClientOptions.LoggerFactory with NabtoClient.Create. SetLogger will be removed in a later version.")]
    public void SetLogger(ILogger logger);

    /**
     * <summary>
     * Stop the client. All pending operations (connects, CoAP requests, stream and tunnel operations,
     * mDNS scans) complete with a <c>NabtoException</c> with error code <see cref="NabtoErrorCode.Stopped"/>. Operations started
     * after the client is stopped, and methods which need the running client (e.g. <c>INabtoConnection.SetOptions</c>),
     * fail the same way. This blocks until all pending callbacks are
     * handled. The client is still disposed with <c>Dispose()</c>, which also stops it.
     * </summary>
     * <exception cref="NabtoException">Thrown with error code <see cref="NabtoErrorCode.CouldBlock"/> if called from an SDK future callback thread.</exception>
     */
    public void Stop();
}
