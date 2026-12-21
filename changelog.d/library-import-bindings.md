### Changed
 * The SDK's log level follows the levels the logger has enabled (via
   `ILogger.IsEnabled`) when the client is created, instead of always being
   `trace`, so log levels the logger drops are not produced and formatted at
   all. Enabling a more verbose level later does not reach the SDK; create a
   new client for that.

### Bug fixes
 * An exception thrown by the logger no longer ends the process. The log
   message is dropped.
 * Writing to a stream no longer leaks native memory: every write leaked a
   buffer the size of the written data.
 * A CoAP request with an empty payload works; it threw
   `IndexOutOfRangeException`. Errors from the SDK when setting the payload are
   reported instead of ignored.
 * The connection's options and fingerprints were freed with the .NET allocator
   instead of the SDK's. On Windows this could corrupt the heap.
