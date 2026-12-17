### Breaking changes
 * Streams are opened in one call: `INabtoConnection.OpenStreamAsync(port,
   cancellationToken)` returns an open `INabtoStream`. `IConnection.CreateStream()`,
   `IStream` and `IStream.OpenAsync` are removed.
 * * `ReadSomeAsync(int max)` is `ReadAsync(Memory<byte> buffer)`, which reads
     directly into the caller's buffer and returns the number of bytes read. It
     returns 0 at the end of the stream instead of throwing `NabtoException` with
     `Eof`.
 * * `ReadAllAsync(int bytes)` is `ReadExactlyAsync(Memory<byte> buffer)`. It
     throws `EndOfStreamException` if the stream ends before the buffer is full.
 * * `WriteAsync(byte[])` is `WriteAsync(ReadOnlyMemory<byte>)`; the data is not
     copied. `ReadAsync`, `ReadExactlyAsync` and `WriteAsync` return `ValueTask`.
 * * `IStream.Stop()` is removed. Cancel the `CancellationToken` of an operation,
     or dispose the stream. The SDK can only stop a whole stream, so cancelling
     any operation stops the stream.
 * * A second read while one is in progress, or a second write or close while
     one is in progress, throws `InvalidOperationException` instead of failing
     with `OperationInProgress`.

### Added
 * `INabtoStream.AsStream()`: a `System.IO.Stream` over the Nabto stream, for
   APIs which take a `Stream` (e.g. `CopyToAsync`, `StreamReader`).

### Bug fixes
 * Reading an exact number of bytes no longer returns fewer bytes when the stream
   ends in the middle; `ReadAllAsync` returned a short array.
 * Stream reads and writes no longer allocate native memory and copy the data;
   a read writes its length to memory the stream owns.
