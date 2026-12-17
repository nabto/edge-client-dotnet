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
 * support functions: Create a private key (mandatory to later connect to a device), control logging, get SDK version.
 * The Client object must be kept alive for the duration of all connections created from it.</para>
 *
 * </summary>
 */
public interface INabtoClient : IDisposable, IAsyncDisposable
{

    /**
     * <summary>
     * Create a new instance of the Nabto Edge client.
     * </summary>
     * <exception cref="AllocationException"> if the underlying SDK failed to create the client</exception>     
     */
    public static INabtoClient Create()
    {
        return Impl.NabtoClientImpl.Create();
    }

    /**
     * <summary>
     * Get the underlying SDK version.
     * </summary>
     * <returns>
     *     the SDK version, e.g. 5.2.0
     * </returns>
     */
    public string GetVersion();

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

    /**
     * <summary>
     *
     * <para>Create a connection object.</para>
     *
     * <para>The created connection can then be configured and opened. Returned object must be kept alive while in use.</para>
     *
     * </summary>
     * <exception cref="AllocationException"> if the underlying SDK fails creating a connection object</exception>
     */
    public IConnection CreateConnection();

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
     * Set a logger for getting log information from the SDK.
     *
     * The logger is called from an SDK thread and must not call any methods on the client or objects
     * created from it. E.g. calling <c>Stop()</c> or <c>Dispose()</c> from the logger deadlocks.
      * </summary>
     * <param name="logger"> The logger to set.</param>
     */
    public void SetLogger(ILogger logger);

    /**
     * <summary>
     * Stop the client. All pending operations (connects, CoAP requests, stream and tunnel operations,
     * mDNS scans) complete with a <c>NabtoException</c> with error code <see cref="NabtoErrorCode.Stopped"/>. Operations started
     * after the client is stopped, and methods which need the running client (e.g. <c>IConnection.SetOptions</c>),
     * fail the same way. This blocks until all pending callbacks are
     * handled. The client is still disposed with <c>Dispose()</c>, which also stops it.
     * </summary>
     * <exception cref="NabtoException">Thrown with error code <see cref="NabtoErrorCode.CouldBlock"/> if called from an SDK future callback thread.</exception>
     */
    public void Stop();
}
