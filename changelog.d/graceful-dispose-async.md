### Changed
 * `DisposeAsync()` of a connection, stream or TCP tunnel closes it gracefully
   before freeing it, as `CloseAsync()` does: a connected connection tells the
   device, a stream closes its write direction, and a tunnel stops listening.
   If the object isn't open or the close fails, it is stopped instead.
   `DisposeAsync()` never throws. `Dispose()` still stops the object at once,
   failing its pending operations with `Stopped`.
