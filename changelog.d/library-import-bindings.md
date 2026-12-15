### Changed
 * `IStream.ReadSomeAsync` and `ReadAllAsync` throw `ArgumentOutOfRangeException`
   for a negative size.
 * The SDK log level now follows the levels the logger has enabled (via
   `ILogger.IsEnabled`), instead of always being `trace`, so log levels the
   logger drops are not produced and formatted at all.

### Bug fixes
 * An exception thrown by the logger set with `SetLogger` no longer ends the
   process. The log message is dropped.
 * Fixed a native memory leak in `IStream.WriteAsync`: every write leaked a
   buffer the size of the written data.
 * `ICoapRequest.SetRequestPayload` accepts an empty payload (it threw
   `IndexOutOfRangeException`), and reports errors from the SDK instead of
   ignoring them.
 * `IConnection.GetOptionsAsJson()`, `GetOptions()` and the fingerprint getters
   freed strings from the SDK with the .NET allocator instead of the SDK's. On
   Windows this could corrupt the heap.
