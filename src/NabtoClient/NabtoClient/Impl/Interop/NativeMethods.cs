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
    internal static partial int nabto_client_stop2(ClientHandle client);

    [LibraryImport(Library)]
    internal static partial int nabto_client_create_private_key(ClientHandle client, out byte* privateKey);

    [LibraryImport(Library)]
    internal static partial void nabto_client_string_free(byte* s);

    /***********
     * Logging *
     ***********/
    [LibraryImport(Library)]
    internal static partial int nabto_client_set_log_callback(ClientHandle client, delegate* unmanaged[Cdecl]<IntPtr, IntPtr, void> callback, IntPtr userData);

    // For ClientHandle.Free, where the handle is already closed.
    [LibraryImport(Library, EntryPoint = "nabto_client_set_log_callback")]
    internal static partial int nabto_client_set_log_callback_raw(IntPtr client, delegate* unmanaged[Cdecl]<IntPtr, IntPtr, void> callback, IntPtr userData);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int nabto_client_set_log_level(ClientHandle client, string level);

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
    internal static partial IntPtr nabto_client_connection_new(ClientHandle client);

    [LibraryImport(Library)]
    internal static partial void nabto_client_connection_free(IntPtr connection);

    [LibraryImport(Library)]
    internal static partial void nabto_client_connection_stop(ConnectionHandle connection);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int nabto_client_connection_set_options(ConnectionHandle connection, string options);

    [LibraryImport(Library)]
    internal static partial int nabto_client_connection_get_options(ConnectionHandle connection, out byte* options);

    [LibraryImport(Library)]
    internal static partial int nabto_client_connection_get_client_fingerprint(ConnectionHandle connection, out byte* fingerprint);

    [LibraryImport(Library)]
    internal static partial int nabto_client_connection_get_device_fingerprint(ConnectionHandle connection, out byte* fingerprint);

    [LibraryImport(Library)]
    internal static partial void nabto_client_connection_connect(ConnectionHandle connection, FutureHandle future);

    [LibraryImport(Library)]
    internal static partial void nabto_client_connection_close(ConnectionHandle connection, FutureHandle future);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void nabto_client_connection_password_authenticate(ConnectionHandle connection, string username, string password, FutureHandle future);

    [LibraryImport(Library)]
    internal static partial int nabto_client_connection_get_local_channel_error_code(ConnectionHandle connection);

    [LibraryImport(Library)]
    internal static partial int nabto_client_connection_get_remote_channel_error_code(ConnectionHandle connection);

    [LibraryImport(Library)]
    internal static partial int nabto_client_connection_get_direct_candidates_channel_error_code(ConnectionHandle connection);

    [LibraryImport(Library)]
    internal static partial int nabto_client_connection_get_type(ConnectionHandle connection, out int type);

    /*********************
     * Connection events *
     *********************/
    [LibraryImport(Library)]
    internal static partial int nabto_client_connection_events_init_listener(ConnectionHandle connection, ListenerHandle listener);

    // connectionEvent: Native memory; written when the future resolves.
    [LibraryImport(Library)]
    internal static partial void nabto_client_listener_connection_event(ListenerHandle listener, FutureHandle future, int* connectionEvent);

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
    internal static partial IntPtr nabto_client_future_new(ClientHandle client);

    [LibraryImport(Library)]
    internal static partial void nabto_client_future_free(IntPtr future);

    // Blocks until the future resolves or the time runs out (then FUTURE_NOT_RESOLVED).
    [LibraryImport(Library)]
    internal static partial int nabto_client_future_timed_wait(FutureHandle future, ulong milliseconds);

    [LibraryImport(Library)]
    internal static partial int nabto_client_future_set_callback2(FutureHandle future, delegate* unmanaged[Cdecl]<IntPtr, int, IntPtr, void> callback, IntPtr userData);

    /*************
     * Listeners *
     *************/
    [LibraryImport(Library)]
    internal static partial IntPtr nabto_client_listener_new(ClientHandle client);

    [LibraryImport(Library)]
    internal static partial void nabto_client_listener_free(IntPtr listener);

    [LibraryImport(Library)]
    internal static partial void nabto_client_listener_stop(ListenerHandle listener);

    /*****************
     * CoAP requests *
     *****************/
    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial IntPtr nabto_client_coap_new(ConnectionHandle connection, string method, string path);

    [LibraryImport(Library)]
    internal static partial void nabto_client_coap_free(IntPtr coap);

    [LibraryImport(Library)]
    internal static partial void nabto_client_coap_stop(CoapHandle coap);

    [LibraryImport(Library)]
    internal static partial int nabto_client_coap_set_request_payload(CoapHandle coap, ushort contentFormat, byte* payload, nuint payloadLength);

    [LibraryImport(Library)]
    internal static partial void nabto_client_coap_execute(CoapHandle coap, FutureHandle future);

    [LibraryImport(Library)]
    internal static partial int nabto_client_coap_get_response_status_code(CoapHandle coap, out ushort statusCode);

    [LibraryImport(Library)]
    internal static partial int nabto_client_coap_get_response_content_format(CoapHandle coap, out ushort contentFormat);

    // payload: Owned by the request; valid until it is freed.
    [LibraryImport(Library)]
    internal static partial int nabto_client_coap_get_response_payload(CoapHandle coap, out byte* payload, out nuint payloadLength);

    /***********
     * Streams *
     ***********/
    [LibraryImport(Library)]
    internal static partial IntPtr nabto_client_stream_new(ConnectionHandle connection);

    [LibraryImport(Library)]
    internal static partial void nabto_client_stream_free(IntPtr stream);

    [LibraryImport(Library)]
    internal static partial void nabto_client_stream_stop(StreamHandle stream);

    [LibraryImport(Library)]
    internal static partial void nabto_client_stream_open(StreamHandle stream, FutureHandle future, uint port);

    // buffer: Native memory; written until the future resolves.
    // readLength: Native memory; written when the future resolves.
    [LibraryImport(Library)]
    internal static partial void nabto_client_stream_read_all(StreamHandle stream, FutureHandle future, byte* buffer, nuint bufferLength, nuint* readLength);

    // buffer: Native memory; written until the future resolves.
    // readLength: Native memory; written when the future resolves.
    [LibraryImport(Library)]
    internal static partial void nabto_client_stream_read_some(StreamHandle stream, FutureHandle future, byte* buffer, nuint bufferLength, nuint* readLength);

    // buffer: Must stay valid until the future resolves.
    [LibraryImport(Library)]
    internal static partial void nabto_client_stream_write(StreamHandle stream, FutureHandle future, byte* buffer, nuint bufferLength);

    [LibraryImport(Library)]
    internal static partial void nabto_client_stream_close(StreamHandle stream, FutureHandle future);

    /***************
     * TCP tunnels *
     ***************/
    [LibraryImport(Library)]
    internal static partial IntPtr nabto_client_tcp_tunnel_new(ConnectionHandle connection);

    [LibraryImport(Library)]
    internal static partial void nabto_client_tcp_tunnel_free(IntPtr tunnel);

    [LibraryImport(Library)]
    internal static partial void nabto_client_tcp_tunnel_stop(TcpTunnelHandle tunnel);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial void nabto_client_tcp_tunnel_open(TcpTunnelHandle tunnel, FutureHandle future, string service, ushort localPort);

    [LibraryImport(Library)]
    internal static partial void nabto_client_tcp_tunnel_close(TcpTunnelHandle tunnel, FutureHandle future);

    [LibraryImport(Library)]
    internal static partial int nabto_client_tcp_tunnel_get_local_port(TcpTunnelHandle tunnel, out ushort localPort);

    /********
     * mDNS *
     ********/
    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int nabto_client_mdns_resolver_init_listener(ClientHandle client, ListenerHandle listener, string subType);

    // mdnsResult: Native memory; the result pointer is written when the future resolves.
    [LibraryImport(Library)]
    internal static partial void nabto_client_listener_new_mdns_result(ListenerHandle listener, FutureHandle future, IntPtr* mdnsResult);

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
