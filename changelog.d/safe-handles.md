### Bug fixes
 * Disposing a connection, stream, tunnel, CoAP request or the client while
   another thread is using it no longer crashes the process. The native object
   is now freed when the last call using it returns.
 * `INabtoClient.Dispose()` no longer throws `COULD_BLOCK` when called on an
   SDK callback thread. The client is freed from the thread pool instead.
