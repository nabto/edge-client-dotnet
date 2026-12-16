### Bug fixes
 * When the client is stopped while an operation is running, the operation now
   waits for the SDK to resolve it before it ends. Before, it could end while
   the SDK still wrote to its memory (e.g. a stream read buffer or a connection
   event), which could corrupt the native heap.
