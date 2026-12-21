namespace Nabto.Edge.Client;

/// <summary>
/// The options of a connection. They are passed to <see cref="INabtoClient.CreateConnection"/> and
/// can be changed with <see cref="INabtoConnection.UpdateOptions(ConnectionOptions)"/> before the connection is
/// connected. Options which are null are not set.
/// </summary>
public sealed record ConnectionOptions
{
    /// <summary>PEM encoded EC private key.</summary>
    public string? PrivateKey { get; init; }

    /// <summary>Product id of the device to connect to.</summary>
    public string? ProductId { get; init; }

    /// <summary>Device id of the device to connect to.</summary>
    public string? DeviceId { get; init; }

    /// <summary>
    /// Override the default relay dispatcher endpoint. This is the initial server the client connects to
    /// find and make a remote connection to the remote peer. The default endpoint is
    /// https://productid.clients.nabto.com. This is only needed if the solution is deployed as a
    /// standalone solution with selfmanaged dns.
    /// </summary>
    public string? ServerUrl { get; init; }

    /// <summary>Set server key for legacy solutions not using Server Connect Tokens or JWT.</summary>
    public string? ServerKey { get; init; }

    /// <summary>Set a JWT to use when connecting to the Nabto basestation.</summary>
    public string? ServerJwtToken { get; init; }

    /// <summary>Set a Server Connect Token to use when connecting to the Nabto basestation.</summary>
    public string? ServerConnectToken { get; init; }

    /// <summary>Set application name (to simplify diagnostics).</summary>
    public string? AppName { get; init; }

    /// <summary>Set application version (to simplify diagnostics).</summary>
    public string? AppVersion { get; init; }

    /// <summary>Keep alive interval between client and device in milliseconds (default 30000).</summary>
    public int? KeepAliveInterval { get; init; }

    /// <summary>Keep alive retry interval between client and device in milliseconds (default 2000).</summary>
    public int? KeepAliveRetryInterval { get; init; }

    /// <summary>Keep alive max number of retries (default 15).</summary>
    public int? KeepAliveMaxRetries { get; init; }

    /// <summary>
    /// Set the timeout for getting the first DTLS packet back from the device. This is used to make a
    /// connection attempt fail faster if a route to the device is believed to be open, when in fact it
    /// is not. Eg. if the device lost its connection to the Nabto Server, but the server has yet to
    /// detect the disconnect. Value in milliseconds, default 10000.
    /// </summary>
    public int? DtlsHelloTimeout { get; init; }

    /// <summary>Enable/disable local connections (default enabled).</summary>
    public bool? Local { get; init; }

    /// <summary>Enable/disable remote connections mediated by the basestation, resulting in relay or P2P (default enabled).</summary>
    public bool? Remote { get; init; }

    /// <summary>Enable/disable P2P connections (default enabled).</summary>
    public bool? Rendezvous { get; init; }

    /// <summary>Use the legacy (pre Nabto Edge 5.2) protocol for local discovery.</summary>
    public bool? ScanLocalConnect { get; init; }

    /// <summary>
    /// If the device is not attached to the basestation, keep waiting for it to attach instead of failing
    /// the connect with <see cref="NabtoErrorCode.NotAttached"/>. While waiting, the connection emits the
    /// <see cref="ConnectionEvent.WaitingForAttach"/> event. Use <see cref="ConnectTimeout"/> to bound the wait.
    /// </summary>
    public bool? IgnoreDeviceNotAttached { get; init; }

    /// <summary>Timeout for the whole connect operation in milliseconds.</summary>
    public int? ConnectTimeout { get; init; }

    /// <summary>Timeout for discovering the device using mDNS in milliseconds.</summary>
    public int? MdnsTimeout { get; init; }

    // ToString() prints the private key, server key and tokens as [redacted].
    private bool PrintMembers(System.Text.StringBuilder builder) =>
        Impl.RecordText.Print(builder,
            (nameof(PrivateKey), Impl.RecordText.Secret(PrivateKey)),
            (nameof(ProductId), ProductId),
            (nameof(DeviceId), DeviceId),
            (nameof(ServerUrl), ServerUrl),
            (nameof(ServerKey), Impl.RecordText.Secret(ServerKey)),
            (nameof(ServerJwtToken), Impl.RecordText.Secret(ServerJwtToken)),
            (nameof(ServerConnectToken), Impl.RecordText.Secret(ServerConnectToken)),
            (nameof(AppName), AppName),
            (nameof(AppVersion), AppVersion),
            (nameof(KeepAliveInterval), KeepAliveInterval),
            (nameof(KeepAliveRetryInterval), KeepAliveRetryInterval),
            (nameof(KeepAliveMaxRetries), KeepAliveMaxRetries),
            (nameof(DtlsHelloTimeout), DtlsHelloTimeout),
            (nameof(Local), Local),
            (nameof(Remote), Remote),
            (nameof(Rendezvous), Rendezvous),
            (nameof(ScanLocalConnect), ScanLocalConnect),
            (nameof(IgnoreDeviceNotAttached), IgnoreDeviceNotAttached),
            (nameof(ConnectTimeout), ConnectTimeout),
            (nameof(MdnsTimeout), MdnsTimeout));
}

/// <summary>Connection life cycle events.</summary>
public enum ConnectionEvent
{
    /// <summary>Connection is established.</summary>
    Connected,

    /// <summary>Connection is closed.</summary>
    Closed,

    /// <summary>The underlying channel has changed, e.g. from relay to P2P.</summary>
    ChannelChanged,

    /// <summary>
    /// The device is not attached to the basestation and the connect is waiting for it to attach. Only
    /// emitted when the <see cref="ConnectionOptions.IgnoreDeviceNotAttached"/> option is enabled.
    /// </summary>
    WaitingForAttach,
}

/// <summary>The data of <see cref="INabtoConnection.StateChanged"/>.</summary>
public sealed class ConnectionEventArgs : EventArgs
{
    /// <summary>Create the event data.</summary>
    /// <param name="connectionEvent">The event.</param>
    public ConnectionEventArgs(ConnectionEvent connectionEvent)
    {
        Event = connectionEvent;
    }

    /// <summary>The event.</summary>
    public ConnectionEvent Event { get; }
}

/// <summary>The type of a connection.</summary>
public enum ConnectionType
{
    /// <summary>A local or P2P connection.</summary>
    Direct,

    /// <summary>Relayed through the basestation.</summary>
    Relay,
}

/// <summary>
/// Why each channel of a connection failed, or <see cref="NabtoErrorCode.None"/> if it was not used.
/// They explain a connect which failed with <see cref="NabtoErrorCode.NoChannels"/>.
/// </summary>
/// <param name="Local">
/// The local (mDNS) channel: <see cref="NabtoErrorCode.None"/> if mDNS discovery was not enabled,
/// <see cref="NabtoErrorCode.NotFound"/> if the device was not found, and
/// <see cref="NabtoErrorCode.OperationInProgress"/> if the scan is still in progress.
/// </param>
/// <param name="Remote">
/// The remote channel through the basestation, for instance <see cref="NabtoErrorCode.NotAttached"/>
/// if the device is offline, <see cref="NabtoErrorCode.TokenRejected"/> for an invalid SCT or JWT,
/// <see cref="NabtoErrorCode.Dns"/> if the server URL could not be resolved,
/// <see cref="NabtoErrorCode.UnknownProductId"/>, <see cref="NabtoErrorCode.UnknownDeviceId"/>,
/// <see cref="NabtoErrorCode.UnknownServerKey"/>, <see cref="NabtoErrorCode.Forbidden"/>,
/// <see cref="NabtoErrorCode.Timeout"/>, <see cref="NabtoErrorCode.ConnectionRefused"/>,
/// <see cref="NabtoErrorCode.InvalidState"/> if required options are missing,
/// <see cref="NabtoErrorCode.OperationInProgress"/>, or <see cref="NabtoErrorCode.None"/> if remote
/// connections were not enabled.
/// </param>
/// <param name="DirectCandidates">The channel to direct candidates.</param>
public sealed record ChannelErrors(NabtoErrorCode Local, NabtoErrorCode Remote, NabtoErrorCode DirectCandidates);

/// <summary>
/// A connection to a Nabto Edge device. Create it with <see cref="INabtoClient.CreateConnection"/>.
///
/// <see cref="IAsyncDisposable.DisposeAsync"/> closes a connected connection gracefully, as
/// <see cref="CloseAsync"/> does, telling the device, and then frees it; if the connection is not
/// connected, or the close fails or takes more than 5 seconds (e.g. because the device can't be
/// reached any more), it stops the connection instead. It never throws.
/// <see cref="IDisposable.Dispose"/> stops the connection at once, failing pending operations with
/// <see cref="NabtoErrorCode.Stopped"/>, and frees it. Streams and tunnels of the connection end
/// with it.
///
/// After the connection or its client is disposed, its members throw
/// <see cref="ObjectDisposedException"/>, except <c>Dispose</c> and <c>DisposeAsync</c>.
/// </summary>
public interface INabtoConnection : IDisposable, IAsyncDisposable
{
    /// <summary>
    /// Get the options of the connection, as the SDK has them, including defaults it filled in. The SDK
    /// never returns the private key, so <see cref="ConnectionOptions.PrivateKey"/> is always null.
    /// </summary>
    /// <returns>The options of the connection.</returns>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.Parse"/> if the SDK's options can't be read.</exception>
    public ConnectionOptions GetOptions();

    /// <summary>
    /// Set the options which are not null in <paramref name="options"/>; the others keep their values.
    /// Options must be set before <see cref="ConnectAsync"/>.
    /// </summary>
    /// <param name="options">The options to set.</param>
    /// <exception cref="ArgumentException">An option is invalid.</exception>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.InvalidState"/> if the connection is connecting or connected.</exception>
    public void UpdateOptions(ConnectionOptions options);

    /// <summary>
    /// Set the options in a JSON object, such as <c>{"ProductId": "pr-12345678"}</c>; the others keep
    /// their values. The SDK documents the options. Use this for options which
    /// <see cref="ConnectionOptions"/> does not have. Options must be set before <see cref="ConnectAsync"/>.
    /// </summary>
    /// <param name="json">The options to set, as a JSON object.</param>
    /// <exception cref="ArgumentException">The JSON or an option is invalid.</exception>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.InvalidState"/> if the connection is connecting or connected.</exception>
    public void UpdateOptions(string json);

    /// <summary>
    /// The options of the connection as the SDK has them, as a JSON object, including options which
    /// <see cref="ConnectionOptions"/> does not have. The private key is never included.
    /// </summary>
    /// <returns>The options as a JSON object.</returns>
    public string GetOptionsAsJson();

    /// <summary>
    /// Get the full fingerprint of the device's public key, encoded as hex. It is used to validate the
    /// identity of the device.
    /// </summary>
    /// <returns>The device's fingerprint.</returns>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.InvalidState"/> if the connection is not established.</exception>
    public string GetDeviceFingerprint();

    /// <summary>Get the fingerprint of the client's public key used for this connection, encoded as hex.</summary>
    /// <returns>The client's fingerprint.</returns>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.InvalidState"/> if no private key is set.</exception>
    public string GetClientFingerprint();

    /// <summary>Get the type of the connection.</summary>
    /// <returns>Whether the connection is direct (local or peer-to-peer) or relayed.</returns>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.NotConnected"/> if the connection is not established.</exception>
    public ConnectionType GetConnectionType();

    /// <summary>Why each channel failed; see <see cref="Nabto.Edge.Client.ChannelErrors"/>.</summary>
    public ChannelErrors ChannelErrors { get; }

    /// <summary>
    /// Raised on each connection event, on a thread pool thread. An exception from a handler is logged
    /// and does not stop later events. Events are read from the moment the connection is created.
    /// </summary>
    public event EventHandler<ConnectionEventArgs>? StateChanged;

    /// <summary>
    /// The connection events from now on, until the connection is closed, stopped or disposed, or its
    /// client is stopped or disposed. Each
    /// enumeration has its own listener, and gets the events from the moment it starts; earlier events
    /// are not replayed.
    /// </summary>
    /// <param name="cancellationToken">Ends the enumeration with <see cref="OperationCanceledException"/>.</param>
    /// <returns>The events.</returns>
    public IAsyncEnumerable<ConnectionEvent> ReadEventsAsync(CancellationToken cancellationToken = default);

    /// <summary>Establish the connection.</summary>
    /// <param name="cancellationToken">Stops the connection, which can't be used afterwards. The call then
    /// throws <see cref="OperationCanceledException"/>.</param>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.InvalidState"/> if the connection is missing required options, for instance a valid private key.</exception>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.Timeout"/> if the channel to the device was created but the DTLS connection to the device timed out.</exception>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.Stopped"/> if the client or the connection was stopped.</exception>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.DeviceInternalError"/> if the device encountered an internal error during the DTLS connect attempt. This is most likely due to no more connection resources available in the device.</exception>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.NoChannels"/> if a connection could not be established; <see cref="ChannelErrors"/> tells why.</exception>
    public Task ConnectAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// <para>Do a password authentication exchange with the device.</para>
    /// <para>The password authentication is bidirectional and based on PAKE, such that both the client and
    /// the device learn that the other end knows the password, without revealing the password to the
    /// other end. A specific use case is to prove the identity of a device whose identity is not already
    /// known, e.g. in a pairing scenario.</para>
    /// </summary>
    /// <param name="username">The username.</param>
    /// <param name="password">The password.</param>
    /// <param name="cancellationToken">Stops the connection, which can't be used afterwards; the SDK can't
    /// stop the authentication alone. The call then throws <see cref="OperationCanceledException"/>.</param>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.Unauthorized"/> if the username or password is invalid.</exception>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.NotFound"/> if the device doesn't support password authentication.</exception>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.NotConnected"/> if the connection is not established.</exception>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.OperationInProgress"/> if a password authentication is already in progress on the connection.</exception>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.TooManyRequests"/> if too many password attempts have been made.</exception>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.Stopped"/> if the client or connection is stopped.</exception>
    public Task PasswordAuthenticateAsync(string username, string password, CancellationToken cancellationToken = default);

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

    /// <summary>Open a stream to a stream port of the device.</summary>
    /// <param name="port">The stream port; the device's application decides which ports it listens on.</param>
    /// <param name="cancellationToken">Stops opening the stream. The call then throws
    /// <see cref="OperationCanceledException"/>.</param>
    /// <returns>The open stream.</returns>
    /// <exception cref="NabtoException">The stream could not be opened, e.g. with
    /// <see cref="NabtoErrorCode.NotConnected"/> or <see cref="NabtoErrorCode.Stopped"/>.</exception>
    /// <exception cref="AllocationException">The SDK could not create the stream.</exception>
    public Task<INabtoStream> OpenStreamAsync(uint port, CancellationToken cancellationToken = default);

    /// <summary>Open a TCP tunnel to a service of the device (see <see cref="ITcpTunnel"/>).</summary>
    /// <param name="service">The id of the service in the device's configuration, e.g. "http", "ssh" or "rtsp".</param>
    /// <param name="localPort">The local port to listen on, or 0 to let the system choose one; it is
    /// then <see cref="ITcpTunnel.LocalPort"/>.</param>
    /// <param name="cancellationToken">Stops opening the tunnel. The call then throws
    /// <see cref="OperationCanceledException"/>.</param>
    /// <returns>The open tunnel.</returns>
    /// <exception cref="NabtoException">The tunnel could not be opened, e.g. with
    /// <see cref="NabtoErrorCode.NotFound"/> for an unknown service, <see cref="NabtoErrorCode.Forbidden"/>
    /// if the device doesn't allow this client to use the service, <see cref="NabtoErrorCode.PrivilegedPort"/>
    /// if the process may not listen on <paramref name="localPort"/>, <see cref="NabtoErrorCode.NotConnected"/>
    /// or <see cref="NabtoErrorCode.Stopped"/>.</exception>
    /// <exception cref="AllocationException">The SDK could not create the tunnel.</exception>
    public Task<ITcpTunnel> OpenTcpTunnelAsync(string service, ushort localPort = 0, CancellationToken cancellationToken = default);

    /// <summary>Close the connection gracefully: the device is told.</summary>
    /// <param name="cancellationToken">Stops the connection instead of waiting for the close. The call then
    /// throws <see cref="OperationCanceledException"/>.</param>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.OperationInProgress"/> if another close is in progress.</exception>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.Stopped"/> if the client or connection was stopped.</exception>
    /// <exception cref="NabtoException">Thrown with <see cref="NabtoErrorCode.NotConnected"/> if the connection is not established.</exception>
    public Task CloseAsync(CancellationToken cancellationToken = default);
}
