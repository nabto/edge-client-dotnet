using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Nabto.Edge.Client.Impl.Interop;

/// <summary>
/// Bindings to the Nabto Edge Client SDK C API (nabto_client.h). The method names are the C names,
/// so they can be checked against the library's exports.
///
/// Conventions:
/// - Strings returned by the SDK are <c>byte*</c>; read them with <see cref="Utf8"/>. Strings which
///   the caller owns are freed with <see cref="nabto_client_string_free"/>, never by the marshaller.
/// - Output parameters which the SDK writes when a future resolves (after the call has returned)
///   are pointers to native memory, never to managed memory, which the garbage collector moves.
/// - API functions use the platform default calling convention (__stdcall on 32 bit Windows, as
///   NABTO_CLIENT_API). Callbacks are cdecl: their typedefs in the header have no convention.
/// </summary>
internal static unsafe partial class NativeMethods
{
    private const string Library = "nabto_client";

    internal enum NabtoClientConnectionType : int
    {
        Relay = 0,
        Direct
    }

    /**********
     * Client *
     **********/
    [LibraryImport(Library)]
    internal static partial byte* nabto_client_version();

    [LibraryImport(Library)]
    internal static partial IntPtr nabto_client_new();

    [LibraryImport(Library)]
    internal static partial int nabto_client_free2(IntPtr client);

    [LibraryImport(Library)]
    internal static partial int nabto_client_stop2(IntPtr client);

    [LibraryImport(Library)]
    internal static partial int nabto_client_create_private_key(IntPtr client, out byte* privateKey);

    [LibraryImport(Library)]
    internal static partial void nabto_client_string_free(byte* s);

    /***********
     * Logging *
     ***********/
    [LibraryImport(Library)]
    internal static partial int nabto_client_set_log_callback(IntPtr client, delegate* unmanaged[Cdecl]<IntPtr, IntPtr, void> callback, IntPtr userData);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int nabto_client_set_log_level(IntPtr client, string level);

    [LibraryImport(Library)]
    internal static partial int nabto_client_log_message_get_severity(IntPtr logMessage);

    [LibraryImport(Library)]
    internal static partial byte* nabto_client_log_message_get_message(IntPtr logMessage);

    [LibraryImport(Library)]
    internal static partial byte* nabto_client_log_message_get_module(IntPtr logMessage);

    /***************
     * Connections *
     ***************/
    [LibraryImport(Library)]
    internal static partial IntPtr nabto_client_connection_new(IntPtr client);

    [LibraryImport(Library)]
    internal static partial void nabto_client_connection_free(IntPtr connection);

    [LibraryImport(Library)]
    internal static partial void nabto_client_connection_stop(IntPtr connection);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int nabto_client_connection_set_options(IntPtr connection, string options);

    [LibraryImport(Library)]
    internal static partial int nabto_client_connection_get_options(IntPtr connection, out byte* options);

    [LibraryImport(Library)]
    internal static partial int nabto_client_connection_get_client_fingerprint(IntPtr connection, out byte* fingerprint);

    [LibraryImport(Library)]
    internal static partial int nabto_client_connection_get_device_fingerprint(IntPtr connection, out byte* fingerprint);

    [LibraryImport(Library)]
    internal static partial void nabto_client_connection_connect(IntPtr connection, IntPtr future);

    [LibraryImport(Library)]
    internal static partial void nabto_client_connection_close(IntPtr connection, IntPtr future);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void nabto_client_connection_password_authenticate(IntPtr connection, string username, string password, IntPtr future);

    [LibraryImport(Library)]
    internal static partial int nabto_client_connection_get_local_channel_error_code(IntPtr connection);

    [LibraryImport(Library)]
    internal static partial int nabto_client_connection_get_remote_channel_error_code(IntPtr connection);

    [LibraryImport(Library)]
    internal static partial int nabto_client_connection_get_direct_candidates_channel_error_code(IntPtr connection);

    [LibraryImport(Library)]
    internal static partial int nabto_client_connection_get_type(IntPtr connection, out int type);

    /*********************
     * Connection events *
     *********************/
    [LibraryImport(Library)]
    internal static partial int nabto_client_connection_events_init_listener(IntPtr connection, IntPtr listener);

    /// <param name="connectionEvent">Native memory; written when the future resolves.</param>
    [LibraryImport(Library)]
    internal static partial void nabto_client_listener_connection_event(IntPtr listener, IntPtr future, int* connectionEvent);

    [LibraryImport(Library)]
    internal static partial int NABTO_CLIENT_CONNECTION_EVENT_CONNECTED_value();

    [LibraryImport(Library)]
    internal static partial int NABTO_CLIENT_CONNECTION_EVENT_CLOSED_value();

    [LibraryImport(Library)]
    internal static partial int NABTO_CLIENT_CONNECTION_EVENT_CHANNEL_CHANGED_value();

    [LibraryImport(Library)]
    internal static partial int NABTO_CLIENT_CONNECTION_EVENT_WAITING_FOR_ATTACH_value();

    /***********
     * Futures *
     ***********/
    [LibraryImport(Library)]
    internal static partial IntPtr nabto_client_future_new(IntPtr client);

    [LibraryImport(Library)]
    internal static partial void nabto_client_future_free(IntPtr future);

    [LibraryImport(Library)]
    internal static partial int nabto_client_future_set_callback2(IntPtr future, delegate* unmanaged[Cdecl]<IntPtr, int, IntPtr, void> callback, IntPtr userData);

    /*************
     * Listeners *
     *************/
    [LibraryImport(Library)]
    internal static partial IntPtr nabto_client_listener_new(IntPtr client);

    [LibraryImport(Library)]
    internal static partial void nabto_client_listener_free(IntPtr listener);

    [LibraryImport(Library)]
    internal static partial void nabto_client_listener_stop(IntPtr listener);

    /*****************
     * CoAP requests *
     *****************/
    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial IntPtr nabto_client_coap_new(IntPtr connection, string method, string path);

    [LibraryImport(Library)]
    internal static partial void nabto_client_coap_free(IntPtr coap);

    [LibraryImport(Library)]
    internal static partial void nabto_client_coap_stop(IntPtr coap);

    [LibraryImport(Library)]
    internal static partial int nabto_client_coap_set_request_payload(IntPtr coap, ushort contentFormat, byte* payload, nuint payloadLength);

    [LibraryImport(Library)]
    internal static partial void nabto_client_coap_execute(IntPtr coap, IntPtr future);

    [LibraryImport(Library)]
    internal static partial int nabto_client_coap_get_response_status_code(IntPtr coap, out ushort statusCode);

    [LibraryImport(Library)]
    internal static partial int nabto_client_coap_get_response_content_format(IntPtr coap, out ushort contentFormat);

    /// <param name="payload">Owned by the request; valid until it is freed.</param>
    [LibraryImport(Library)]
    internal static partial int nabto_client_coap_get_response_payload(IntPtr coap, out byte* payload, out nuint payloadLength);

    /***********
     * Streams *
     ***********/
    [LibraryImport(Library)]
    internal static partial IntPtr nabto_client_stream_new(IntPtr connection);

    [LibraryImport(Library)]
    internal static partial void nabto_client_stream_free(IntPtr stream);

    [LibraryImport(Library)]
    internal static partial void nabto_client_stream_stop(IntPtr stream);

    [LibraryImport(Library)]
    internal static partial void nabto_client_stream_open(IntPtr stream, IntPtr future, uint port);

    /// <param name="buffer">Native memory; written until the future resolves.</param>
    /// <param name="readLength">Native memory; written when the future resolves.</param>
    [LibraryImport(Library)]
    internal static partial void nabto_client_stream_read_all(IntPtr stream, IntPtr future, byte* buffer, nuint bufferLength, nuint* readLength);

    /// <param name="buffer">Native memory; written until the future resolves.</param>
    /// <param name="readLength">Native memory; written when the future resolves.</param>
    [LibraryImport(Library)]
    internal static partial void nabto_client_stream_read_some(IntPtr stream, IntPtr future, byte* buffer, nuint bufferLength, nuint* readLength);

    /// <param name="buffer">Must stay valid until the future resolves.</param>
    [LibraryImport(Library)]
    internal static partial void nabto_client_stream_write(IntPtr stream, IntPtr future, byte* buffer, nuint bufferLength);

    [LibraryImport(Library)]
    internal static partial void nabto_client_stream_close(IntPtr stream, IntPtr future);

    /***************
     * TCP tunnels *
     ***************/
    [LibraryImport(Library)]
    internal static partial IntPtr nabto_client_tcp_tunnel_new(IntPtr connection);

    [LibraryImport(Library)]
    internal static partial void nabto_client_tcp_tunnel_free(IntPtr tunnel);

    [LibraryImport(Library)]
    internal static partial void nabto_client_tcp_tunnel_stop(IntPtr tunnel);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void nabto_client_tcp_tunnel_open(IntPtr tunnel, IntPtr future, string service, ushort localPort);

    [LibraryImport(Library)]
    internal static partial void nabto_client_tcp_tunnel_close(IntPtr tunnel, IntPtr future);

    [LibraryImport(Library)]
    internal static partial int nabto_client_tcp_tunnel_get_local_port(IntPtr tunnel, out ushort localPort);

    /********
     * mDNS *
     ********/
    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int nabto_client_mdns_resolver_init_listener(IntPtr client, IntPtr listener, string subType);

    /// <param name="mdnsResult">Native memory; the result pointer is written when the future resolves.</param>
    [LibraryImport(Library)]
    internal static partial void nabto_client_listener_new_mdns_result(IntPtr listener, IntPtr future, IntPtr* mdnsResult);

    [LibraryImport(Library)]
    internal static partial void nabto_client_mdns_result_free(IntPtr result);

    [LibraryImport(Library)]
    internal static partial byte* nabto_client_mdns_result_get_device_id(IntPtr result);

    [LibraryImport(Library)]
    internal static partial byte* nabto_client_mdns_result_get_product_id(IntPtr result);

    [LibraryImport(Library)]
    internal static partial byte* nabto_client_mdns_result_get_service_instance_name(IntPtr result);

    [LibraryImport(Library)]
    internal static partial byte* nabto_client_mdns_result_get_txt_items(IntPtr result);

    [LibraryImport(Library)]
    internal static partial int nabto_client_mdns_result_get_action(IntPtr result);

    /**********
     * Errors *
     **********/
    [LibraryImport(Library)]
    internal static partial byte* nabto_client_error_get_message(int ec);

    [LibraryImport(Library)]
    internal static partial byte* nabto_client_error_get_string(int ec);

    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_OK_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_BAD_RESPONSE_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_BAD_REQUEST_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_CLOSED_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_DNS_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_EOF_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_FORBIDDEN_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_FUTURE_NOT_RESOLVED_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_INVALID_ARGUMENT_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_INVALID_STATE_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_NOT_CONNECTED_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_NOT_FOUND_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_NOT_IMPLEMENTED_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_NO_CHANNELS_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_NO_DATA_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_OPERATION_IN_PROGRESS_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_PARSE_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_PORT_IN_USE_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_STOPPED_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_CERTIFICATE_VERIFICATION_FAILED_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_RESPONSE_TOO_LARGE_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_TIMEOUT_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_UNKNOWN_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_NONE_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_NOT_ATTACHED_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_TOKEN_REJECTED_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_COULD_BLOCK_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_UNAUTHORIZED_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_TOO_MANY_REQUESTS_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_UNKNOWN_PRODUCT_ID_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_UNKNOWN_DEVICE_ID_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_UNKNOWN_SERVER_KEY_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_CONNECTION_REFUSED_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_PRIVILEGED_PORT_value();
    [LibraryImport(Library)] internal static partial int NABTO_CLIENT_EC_DEVICE_INTERNAL_ERROR_value();
}
