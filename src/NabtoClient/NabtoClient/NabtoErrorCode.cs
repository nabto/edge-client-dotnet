namespace Nabto.Edge.Client;

/// <summary>
/// The error codes of the Nabto Edge Client SDK. What a code means in detail depends on the operation; see
/// the Nabto Edge Client SDK documentation. <see cref="NabtoException.NativeErrorCode"/> has the SDK's own
/// value, and a code this enum doesn't know (from a newer SDK) is <see cref="Unknown"/>.
/// </summary>
public enum NabtoErrorCode
{
    /// <summary>
    /// Operation was successful.
    /// </summary>
    Ok,

    /// <summary>
    /// Unexpected or wrongly formatted response from remote peer.
    /// </summary>
    BadResponse,

    /// <summary>
    /// Unexpected or wrongly formatted request.
    /// </summary>
    BadRequest,

    /// <summary>
    /// Connection is closed.
    /// </summary>
    Closed,

    /// <summary>
    /// A DNS related error occurred.
    /// </summary>
    Dns,

    /// <summary>
    /// End-of-file was reached.
    /// </summary>
    Eof,

    /// <summary>
    /// The current user has been rejected access to the requested resource.
    /// </summary>
    Forbidden,

    /// <summary>
    /// The queried future is not resolved yet.
    /// </summary>
    FutureNotResolved,

    /// <summary>
    /// Invalid argument specified.
    /// </summary>
    InvalidArgument,

    /// <summary>
    /// A function was invoked on the SDK when it was not in an appropriate state, for instance setting
    /// configuration parameters on a connection after it is connected.
    /// </summary>
    InvalidState,

    /// <summary>
    /// An operation was attempted that requires an open connection. If for instance a stream is opened or a
    /// CoAP request is executed on a connection that is not yet opened.
    /// </summary>
    NotConnected,

    /// <summary>
    /// An entity was not found (e.g., no hosts found during discovery).
    /// </summary>
    NotFound,

    /// <summary>
    /// Functionality not implemented.
    /// </summary>
    NotImplemented,

    /// <summary>
    /// It was not possible to open any channel (p2p, relay, direct) to the target device, ie no connection
    /// could be established.
    /// </summary>
    NoChannels,

    /// <summary>
    /// No data received.
    /// </summary>
    NoData,

    /// <summary>
    /// Another operation is in progress that may prevent the desired function to complete successfully.
    /// </summary>
    OperationInProgress,

    /// <summary>
    /// Parse error.
    /// </summary>
    Parse,

    /// <summary>
    /// Requested port is already in use.
    /// </summary>
    PortInUse,

    /// <summary>
    /// The requested entity has been stopped.
    /// </summary>
    Stopped,

    /// <summary>
    /// The TLS certificate of the basestation could not be verified.
    /// </summary>
    CertificateVerificationFailed,

    /// <summary>
    /// A CoAP response payload is larger than 1 MiB.
    /// </summary>
    ResponseTooLarge,

    /// <summary>
    /// A timeout occurred before the operation completed.
    /// </summary>
    Timeout,

    /// <summary>
    /// An unknown error occurred.
    /// </summary>
    Unknown,

    /// <summary>
    /// Always depends on context.
    /// </summary>
    None,

    /// <summary>
    /// The target device is not attached to any server (it is offline).
    /// </summary>
    NotAttached,

    /// <summary>
    /// The basestation rejected a connection due to invalid SCT or JWT.
    /// </summary>
    TokenRejected,

    /// <summary>
    /// An operation would have blocked a thread that should not be blocked.
    /// </summary>
    CouldBlock,

    /// <summary>
    /// A request did not have proper authorization.
    /// </summary>
    Unauthorized,

    /// <summary>
    /// A request was rejected due to rate limiting.
    /// </summary>
    TooManyRequests,

    /// <summary>
    /// The basestation rejected a connection due to unknown product ID.
    /// </summary>
    UnknownProductId,

    /// <summary>
    /// The basestation rejected a connection due to unknown device ID.
    /// </summary>
    UnknownDeviceId,

    /// <summary>
    /// The basestation rejected a connection due to unknown server key.
    /// </summary>
    UnknownServerKey,

    /// <summary>
    /// A connection was refused by the network.
    /// </summary>
    ConnectionRefused,

    /// <summary>
    /// A TCP Tunnel failed to open as it was attempted on a privileged port.
    /// </summary>
    PrivilegedPort,

    /// <summary>
    /// The device encountered an internal error during the dtls connect attempt. This is most likely due to
    /// no more connection resources available in the device.
    /// </summary>
    DeviceInternalError,
}
