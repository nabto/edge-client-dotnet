using Nabto.Edge.Client.Impl.Interop;

namespace Nabto.Edge.Client.Impl;

/// <summary>
/// The SDK's error code values, read once from the library, and the mapping between them and
/// <see cref="NabtoErrorCode"/>.
/// </summary>
internal static class ErrorCodes
{
    internal static readonly int Ok = NativeMethods.NABTO_CLIENT_EC_OK_value();
    internal static readonly int Stopped = NativeMethods.NABTO_CLIENT_EC_STOPPED_value();
    internal static readonly int CouldBlock = NativeMethods.NABTO_CLIENT_EC_COULD_BLOCK_value();
    internal static readonly int FutureNotResolved = NativeMethods.NABTO_CLIENT_EC_FUTURE_NOT_RESOLVED_value();
    internal static readonly int InvalidArgument = NativeMethods.NABTO_CLIENT_EC_INVALID_ARGUMENT_value();
    internal static readonly int Parse = NativeMethods.NABTO_CLIENT_EC_PARSE_value();
    internal static readonly int Unknown = NativeMethods.NABTO_CLIENT_EC_UNKNOWN_value();
    internal static readonly int NoData = NativeMethods.NABTO_CLIENT_EC_NO_DATA_value();

    private static readonly Dictionary<int, NabtoErrorCode> s_toPublic = new()
    {
        [NativeMethods.NABTO_CLIENT_EC_OK_value()] = NabtoErrorCode.Ok,
        [NativeMethods.NABTO_CLIENT_EC_BAD_RESPONSE_value()] = NabtoErrorCode.BadResponse,
        [NativeMethods.NABTO_CLIENT_EC_BAD_REQUEST_value()] = NabtoErrorCode.BadRequest,
        [NativeMethods.NABTO_CLIENT_EC_CLOSED_value()] = NabtoErrorCode.Closed,
        [NativeMethods.NABTO_CLIENT_EC_DNS_value()] = NabtoErrorCode.Dns,
        [NativeMethods.NABTO_CLIENT_EC_EOF_value()] = NabtoErrorCode.Eof,
        [NativeMethods.NABTO_CLIENT_EC_FORBIDDEN_value()] = NabtoErrorCode.Forbidden,
        [NativeMethods.NABTO_CLIENT_EC_FUTURE_NOT_RESOLVED_value()] = NabtoErrorCode.FutureNotResolved,
        [NativeMethods.NABTO_CLIENT_EC_INVALID_ARGUMENT_value()] = NabtoErrorCode.InvalidArgument,
        [NativeMethods.NABTO_CLIENT_EC_INVALID_STATE_value()] = NabtoErrorCode.InvalidState,
        [NativeMethods.NABTO_CLIENT_EC_NOT_CONNECTED_value()] = NabtoErrorCode.NotConnected,
        [NativeMethods.NABTO_CLIENT_EC_NOT_FOUND_value()] = NabtoErrorCode.NotFound,
        [NativeMethods.NABTO_CLIENT_EC_NOT_IMPLEMENTED_value()] = NabtoErrorCode.NotImplemented,
        [NativeMethods.NABTO_CLIENT_EC_NO_CHANNELS_value()] = NabtoErrorCode.NoChannels,
        [NativeMethods.NABTO_CLIENT_EC_NO_DATA_value()] = NabtoErrorCode.NoData,
        [NativeMethods.NABTO_CLIENT_EC_OPERATION_IN_PROGRESS_value()] = NabtoErrorCode.OperationInProgress,
        [NativeMethods.NABTO_CLIENT_EC_PARSE_value()] = NabtoErrorCode.Parse,
        [NativeMethods.NABTO_CLIENT_EC_PORT_IN_USE_value()] = NabtoErrorCode.PortInUse,
        [NativeMethods.NABTO_CLIENT_EC_STOPPED_value()] = NabtoErrorCode.Stopped,
        [NativeMethods.NABTO_CLIENT_EC_CERTIFICATE_VERIFICATION_FAILED_value()] = NabtoErrorCode.CertificateVerificationFailed,
        [NativeMethods.NABTO_CLIENT_EC_RESPONSE_TOO_LARGE_value()] = NabtoErrorCode.ResponseTooLarge,
        [NativeMethods.NABTO_CLIENT_EC_TIMEOUT_value()] = NabtoErrorCode.Timeout,
        [NativeMethods.NABTO_CLIENT_EC_UNKNOWN_value()] = NabtoErrorCode.Unknown,
        [NativeMethods.NABTO_CLIENT_EC_NONE_value()] = NabtoErrorCode.None,
        [NativeMethods.NABTO_CLIENT_EC_NOT_ATTACHED_value()] = NabtoErrorCode.NotAttached,
        [NativeMethods.NABTO_CLIENT_EC_TOKEN_REJECTED_value()] = NabtoErrorCode.TokenRejected,
        [NativeMethods.NABTO_CLIENT_EC_COULD_BLOCK_value()] = NabtoErrorCode.CouldBlock,
        [NativeMethods.NABTO_CLIENT_EC_UNAUTHORIZED_value()] = NabtoErrorCode.Unauthorized,
        [NativeMethods.NABTO_CLIENT_EC_TOO_MANY_REQUESTS_value()] = NabtoErrorCode.TooManyRequests,
        [NativeMethods.NABTO_CLIENT_EC_UNKNOWN_PRODUCT_ID_value()] = NabtoErrorCode.UnknownProductId,
        [NativeMethods.NABTO_CLIENT_EC_UNKNOWN_DEVICE_ID_value()] = NabtoErrorCode.UnknownDeviceId,
        [NativeMethods.NABTO_CLIENT_EC_UNKNOWN_SERVER_KEY_value()] = NabtoErrorCode.UnknownServerKey,
        [NativeMethods.NABTO_CLIENT_EC_CONNECTION_REFUSED_value()] = NabtoErrorCode.ConnectionRefused,
        [NativeMethods.NABTO_CLIENT_EC_PRIVILEGED_PORT_value()] = NabtoErrorCode.PrivilegedPort,
        [NativeMethods.NABTO_CLIENT_EC_DEVICE_INTERNAL_ERROR_value()] = NabtoErrorCode.DeviceInternalError,
    };

    private static readonly Dictionary<NabtoErrorCode, int> s_toNative = s_toPublic.ToDictionary(e => e.Value, e => e.Key);

    internal static NabtoErrorCode ToPublic(int ec)
    {
        return s_toPublic.TryGetValue(ec, out var error) ? error : NabtoErrorCode.Unknown;
    }

    internal static int ToNative(NabtoErrorCode error)
    {
        return s_toNative.TryGetValue(error, out var ec) ? ec : Unknown;
    }

    /// <summary>The SDK's name of a code, for instance NABTO_CLIENT_EC_OK; for logs.</summary>
    internal static unsafe string Name(int ec)
    {
        return Utf8.FromSdk(NativeMethods.nabto_client_error_get_string(ec));
    }

    /// <summary>The SDK's description of a code.</summary>
    internal static unsafe string Message(int ec)
    {
        return Utf8.FromSdk(NativeMethods.nabto_client_error_get_message(ec));
    }
}
