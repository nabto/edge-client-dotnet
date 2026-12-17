namespace Nabto.Edge.Client;

/**
 * <summary>Options that can be set on a connection. Alternative to passing a JSON string.</summary>
 */
public class ConnectionOptions
{

    /**
     * <summary>PEM encoded EC private key.</summary>
     */
    public string? PrivateKey { get; set; }

    /**
     * <summary>Product id of the device to connect to.</summary>
     */
    public string? ProductId { get; set; }

    /**
     * <summary>Device id of the device to connect to.</summary>
     */
    public string? DeviceId { get; set; }
    /**
     * <summary>Override the default relay dispatcher endpoint. This is the initial server the client connects to find and make a remote connection to the remote peer. The default endpoint is https://productid.clients.nabto.com. This is only needed if the solution is deployed as a standalone solution with selfmanaged dns.</summary>
     */
    public string? ServerUrl { get; set; }

    /**
     * <summary>Set server key for legacy solutions not using Server Connect Tokens or JWT.</summary>
     */
    public string? ServerKey { get; set; }

    /**
     * <summary>Set a JWT to use when connecting to the Nabto basestation.</summary>
     */
    public string? ServerJwtToken { get; set; }

    /**
     * <summary>Set a Server Connect Token to use when connecting to the Nabto basestation.</summary>
     */
    public string? ServerConnectToken { get; set; }

    /**
     * <summary>Set application name (to simplify diagnostics).</summary>
     */
    public string? AppName { get; set; }

    /**
     * <summary>Set application version (to simplify diagnostics).</summary>
     */
    public string? AppVersion { get; set; }


    /**
     * <summary>Keep alive interval between client and device in milliseconds (default 30000).</summary>
     */
    public int? KeepAliveInterval { get; set; }


    /**
     * <summary>Keep alive retry interval between client and device in milliseconds (default 2000).</summary>
     */
    public int? KeepAliveRetryInterval { get; set; }


    /**
     * <summary>Keep alive max number of retries (default 15).</summary>
     */
    public int? KeepAliveMaxRetries { get; set; }

    /**
     * <summary>Set the timeout for getting the first DTLS packet back from the device. This is used to make a connection attempt fail faster if a route to the device is believed to be open, when in fact it is not. Eg. if the device lost its connection to the Nabto Server, but the server has yet to detect the disconnect. Value in milliseconds, default 10000.</summary>
     */
    public int? DtlsHelloTimeout { get; set; }

    /**
     * <summary>Enable/disable local connections (default enabled).</summary>
     */
    public bool? Local { get; set; }

    /**
     * <summary>Enable/disable remote connections mediated by the basestation, resulting in relay or P2P (default enabled).</summary>
     */
    public bool? Remote { get; set; }

    /**
     * <summary>Enable/disable P2P connections (default enabled).</summary>
     */
    public bool? Rendezvous { get; set; }

    /**
     * <summary>Use the legacy (pre Nabto Edge 5.2) protocol for local discovery.</summary>
     */
    public bool? ScanLocalConnect { get; set; }

    /**
     * <summary>If the device is not attached to the basestation, keep waiting for it to attach instead of failing the connect with <see cref="NabtoErrorCode.NotAttached"/>. While waiting, the connection emits the <c>WaitingForAttach</c> event. Use <c>ConnectTimeout</c> to bound the wait.</summary>
     */
    public bool? IgnoreDeviceNotAttached { get; set; }

    /**
     * <summary>Timeout for the whole connect operation in milliseconds.</summary>
     */
    public int? ConnectTimeout { get; set; }

    /**
     * <summary>Timeout for discovering the device using mDNS in milliseconds.</summary>
     */
    public int? MdnsTimeout { get; set; }
}

/**
 * <summary>
 *
 * <para>This interface represents a connection to a specific Nabto Edge device. The Connection object must
 * be kept alive for the duration of all streams, tunnels, and CoAP sessions created from it.</para>
 *
 * <para>Instances are created using <c>NabtoClient.createConnection()</c></para>.
 *
 * </summary>
 */
public interface IConnection : IDisposable, IAsyncDisposable
{
    /**
     * <summary>Connection life cycle events.</summary>
     */
    public enum ConnectionEvent
    {
        /**
         * <summary>Connection is established.</summary>
         */
        Connected,

        /**
         * <summary>Connection is closed.</summary>
         */
        Closed,

        /**
         * <summary>The underlying channel has changed, e.g. from relay to P2P.</summary>
         */
        ChannelChanged,

        /**
         * <summary>The device is not attached to the basestation and the connect is waiting for it to attach. Only emitted when the <c>IgnoreDeviceNotAttached</c> option is enabled.</summary>
         */
        WaitingForAttach
    }

    /**
     * <summary>
     * ConnectionEvent delegate to receive connection events.
     *
     * Possible events are:
     *
     * <list type="bullet">
     *   <item>
     *     <description>
     *       `Connected`: a connection is established
     *     </description>
     *   </item>
     *   <item>
     *     <description>
     *     `Closed`: a connection is closed
     *     </description>
     *   </item>
     *   <item>
     *     <description>
     *     `ChannelChanged`: the underlying channel has changed, e.g. from relay to P2P
     *     </description>
     *   </item>
     * </list>
     * </summary>
     * <param name="e">resulting ConnectionEvent</param>
     */
    public delegate void ConnectionEventHandler(ConnectionEvent e);

    /**
     * <summary>
     * Set a ConnectionEventHandler to receive connection events.
     * </summary>
     */
    public ConnectionEventHandler? ConnectionEventHandlers { get; set; }

    /**
     * <summary>The type of this connection - relay or direct (local or p2p).</summary>
     */
    public enum ConnectionType
    {
        /// <summary>local or p2p connection</summary>
        Direct,
        /// <summary>relay through basestation</summary>
        Relay
    }

    /**
     * <summary>Get the type of this connection.</summary>
     * <exception cref="NabtoException">Thrown with error code `NABTO_CLIENT_EC_NOT_CONNECTED` if the connection is not established.</exception>
     * <exception cref="NabtoException">Thrown with error code <see cref="NabtoErrorCode.Stopped"/> if the connection or client is stopped or closed.</exception>
     * <returns>The type of this connection.</returns>
     */
    public ConnectionType GetConnectionType();

    /**
     * <summary>
     * Set connection options. Options must be set prior to invoking <c>connect()</c>.
     * </summary>
     *
     * <param name="json"> The options to set as a JSON-string</param>
     * <exception cref="ArgumentException">If input is invalid</exception>
     */
    public void SetOptions(string json);

    /**
     * <summary>
     * Set connection options. Options must be set prior to invoking <c>connect()</c>.
     * </summary>
     *
     * <param name="options"> The options to set as ConnectionOptions object</param>
     * <exception cref="ArgumentException">If input is invalid</exception>
     */
    public void SetOptions(ConnectionOptions options);

    /**
     * <summary>
     * Get options currently set on a connection, represented as a JSON string.
     * </summary>
     * <returns type="string">The connection options as a JSON string.</returns>
     */
    public string GetOptionsAsJson();

    /**
     * <summary>
     * Get options currently set on a connection.
     * </summary>
     * <returns type="ConnectionOptions">The connection options.</returns>
     */
    public ConnectionOptions GetOptions();

    /**
     * <summary>
     * Get the full fingerprint of the remote device public key. The fingerprint is used to validate
     * the identity of the remote device.
     * </summary>
     *
     * <exception cref="NabtoException">Thrown with error code <see cref="NabtoErrorCode.InvalidState"/> if the connection is not established.</exception>     
     * <exception cref="NabtoException">Thrown with error code <see cref="NabtoErrorCode.Stopped"/> if the connection or the parent client instance are stopped.</exception>     
     * <exception cref="NabtoException">Thrown with error code <see cref="NabtoErrorCode.None"/> if no fingerprint is available.</exception>     
     * <returns type="string">The fingerprint encoded as hex.</returns>     
     */
    public string GetDeviceFingerprint();

    /**
     * <summary>
     * Get the fingerprint of the client public key used for this connection.
     * </summary>
     * <returns>The fingerprint encoded as hex.</returns>
     * <exception cref="NabtoException">Thrown with error code <see cref="NabtoErrorCode.InvalidState"/> if no private key set on connection.</exception>
     */
    public string GetClientFingerprint();

    /**
     * <summary>Establish this connection asynchronously.</summary>
     * <exception cref="NabtoException">Thrown with error code <see cref="NabtoErrorCode.InvalidState"/> if the connection is missing required options, for instance a valid private key.</exception>
     * <exception cref="NabtoException">Thrown with error code <see cref="NabtoErrorCode.Timeout"/> if the channel to the device was created but the dtls connection to the device timed out.</exception>
     * <exception cref="NabtoException">Thrown with error code <see cref="NabtoErrorCode.Stopped"/> if the client instance was stopped.</exception>
     * <exception cref="NabtoException">Thrown with error code <see cref="NabtoErrorCode.DeviceInternalError"/> the device encountered an internal error during the dtls connect attempt. This is most likely due to no more connection resources available in the device.</exception>
     * <exception cref="NabtoException">Thrown with error code <see cref="NabtoErrorCode.NoChannels"/> if all parameters input were accepted but a connection could not be established for some reason. The specific reason can be retrieved using `GetLocalChannelErrorCode()` and `GetRemoteChannelErrorCode()`.</exception>
     * <returns>Task completed when the connect attempt succeeds or fails.</returns>
     */
    public Task ConnectAsync();

    /**
     * <summary>Close this connection asynchronously.</summary>
     * <exception cref="NabtoException">Thrown with error code <see cref="NabtoErrorCode.OperationInProgress"/> if another close is in progreess.</exception>
     * <exception cref="NabtoException">Thrown with error code <see cref="NabtoErrorCode.Stopped"/> if the client instance was stopped.</exception>
     * <exception cref="NabtoException">Thrown with error code <see cref="NabtoErrorCode.NotConnected"/> if the connection is not established.</exception>
     * <returns>Task completed when the close succeeds or fails.</returns>
     */
    public Task CloseAsync();

    /**
     * <summary>Stop pending connect or close on a connection. After stop has been called the connection should not be used any more. Stop can be used if the user cancels a connect/close request.</summary>
     */
    public void Stop();

    /**
     * <summary>
     * <para>Do a password authentication exchange with a device. Blocks until authentication attempt is complete.</para>
     *
     * <para>Password authenticate the client and the device. The password authentication is bidirectional and based on PAKE, such that both the client and the device learns that the other end knows the password, without revealing the password to the other end.</para>
     *
     * <para>A specific use case for the password authentication is to prove the identity of a device which identity is not already known, e.g. in a pairing scenario.</para>
     * </summary>
     * <exception cref="NabtoException">Thrown with error code `NABTO_CLIENT_EC_UNAUTHORIZED` if the username and/or password is invalid.</exception>
     * <exception cref="NabtoException">Thrown with error code `NABTO_CLIENT_EC_NOT_FOUND` if the password authentication feature is not available on the device.</exception>
     * <exception cref="NabtoException">Thrown with error code `NABTO_CLIENT_EC_NOT_CONNECTED` if the connection is not established.</exception>
     * <exception cref="NabtoException">Thrown with error code `NABTO_CLIENT_EC_OPERATION_IN_PROGRESS` if a password authentication request is already in progress on the connection.</exception>
     * <exception cref="NabtoException">Thrown with error code `NABTO_CLIENT_EC_TOO_MANY_REQUESTS` if too many password attempts has been made.</exception>
     * <exception cref="NabtoException">Thrown with error code <see cref="NabtoErrorCode.Stopped"/> if the client or connection is stopped.</exception>
     * <returns>Task completed when the close succeeds or fails.</returns>
     */
    public Task PasswordAuthenticateAsync(string username, string password);

    /**
     * <summary>
     * Get underlying error code on local channel.     *
     *
     * Possible local channel error code are:
     *
     * <list type="bullet">
     *   <item>
     *     <description>
     *       <see cref="NabtoErrorCode.None"/>: if mDNS discovery was not enabled for the connection.
     *     </description>
     *   </item>
     *   <item>
     *     <description>
     *       <see cref="NabtoErrorCode.NotFound"/>: if mDNS was enabled but the device was not found.
     *     </description>
     *   </item>
     *   <item>
     *     <description>
     *       <see cref="NabtoErrorCode.OperationInProgress"/>: if scanning is still in progress.
     *     </description>
     *   </item>
     * </list>
     * </summary>
     * <returns>the local channel error code</returns>
     */
    public NabtoErrorCode GetLocalChannelErrorCode();

    /**
     * <summary>
     * Get underlying error code on remote channel.
     *
     * Possible remote channel error code are:
     *
     * <list type="bullet">
     *   <item>
     *     <description>
     *       <see cref="NabtoErrorCode.NotAttached"/>: If the target remote device is not attached to the basestation (the device is offline).
     *     </description>
     *   </item>
     *   <item>
     *     <description>
     *       <see cref="NabtoErrorCode.Timeout"/>: If a timeout occured when connecting to the basestation.
     *     </description>
     *   </item>
     *   <item>
     *     <description>
     *       <see cref="NabtoErrorCode.Forbidden"/>: If the basestation request is rejected.
     *     </description>
     *   </item>
     *   <item>
     *     <description>
     *       <see cref="NabtoErrorCode.TokenRejected"/>: If the basestation rejected based on an invalid SCT or JWT.
     *     </description>
     *   </item>
     *   <item>
     *     <description>
     *       <see cref="NabtoErrorCode.Dns"/>: If the server URL failed to resolve.
     *     </description>
     *   </item>
     *   <item>
     *     <description>
     *       <see cref="NabtoErrorCode.UnknownServerKey"/>: If the provided server key was not known by the basestation.
     *     </description>
     *   </item>
     *   <item>
     *     <description>
     *       <see cref="NabtoErrorCode.UnknownProductId"/>: If the provided product ID was not known by the basestation.
     *     </description>
     *   </item>
     *   <item>
     *     <description>
     *       <see cref="NabtoErrorCode.UnknownDeviceId"/>: If the provided device ID was not known by the basestation.
     *     </description>
     *   </item>
     *   <item>
     *     <description>
     *       <see cref="NabtoErrorCode.None"/>: If remote relay was not enabled.
     *     </description>
     *   </item>
     *   <item>
     *     <description>
     *       <see cref="NabtoErrorCode.OperationInProgress"/>: if the opening of the channel is still in progress.
     *     </description>
     *   </item>
     *   <item>
     *     <description>
     *       <see cref="NabtoErrorCode.InvalidState"/>:  if required options are missing for the remote connection
     *     </description>
     *   </item>
     *   <item>
     *     <description>
     *       <see cref="NabtoErrorCode.ConnectionRefused"/>: if the client could not connect to the basestation.
     *     </description>
     *   </item>
     * </list>
     * </summary>
     *
     * <returns>the remote channel error code</returns>
     */
    public NabtoErrorCode GetRemoteChannelErrorCode();

    /**
     * <summary>
     * Get underlying error code on the direct candidates channel.
     * </summary>
     *
     * <returns>the direct candidates channel error code</returns>
     */
    public NabtoErrorCode GetDirectCandidatesChannelErrorCode();

    /// <summary>
    /// Make a CoAP request to the device and return its response. The response is copied when the
    /// request completes, so it stays valid after the connection is gone.
    /// </summary>
    /// <param name="method">The method.</param>
    /// <param name="path">The path, e.g. /hello-world.</param>
    /// <param name="payload">The request payload. It needs a <paramref name="contentFormat"/>.</param>
    /// <param name="contentFormat">The content format of the payload, or null to send no payload. A
    /// content format with an empty payload sends an empty payload with that format.</param>
    /// <param name="cancellationToken">Stops the request. The call then throws
    /// <see cref="OperationCanceledException"/>.</param>
    /// <returns>The response.</returns>
    /// <exception cref="ArgumentException">There is a payload without a content format.</exception>
    /// <exception cref="NabtoException">The request failed, e.g. with <see cref="NabtoErrorCode.NotConnected"/>
    /// or <see cref="NabtoErrorCode.Stopped"/>. A CoAP error status (4.xx, 5.xx) is a response, not an exception.</exception>
    /// <exception cref="AllocationException">The SDK could not create the request.</exception>
    public Task<CoapResponse> CoapAsync(CoapMethod method, string path, ReadOnlyMemory<byte> payload = default,
        CoapContentFormat? contentFormat = null, CancellationToken cancellationToken = default);

    /**
     * <summary>
     * Create stream. The returned Stream object must be kept alive while in use.
     * </summary>
     * <exception cref="AllocationException"> if the underlying SDK failed to create the stream</exception>     *
     * <returns>The created stream.</returns>
     */
    public Nabto.Edge.Client.IStream CreateStream();

    /**
     * <summary>
     * Create a TCP tunnel. The returned TcpTunnel object must be kept alive while in use.
     * </summary>
     * <exception cref="AllocationException"> if the underlying SDK failed to create the tunnel</exception>     *
     * <returns>The created TCP tunnel.</returns>
     */
    public Nabto.Edge.Client.ITcpTunnel CreateTcpTunnel();

}