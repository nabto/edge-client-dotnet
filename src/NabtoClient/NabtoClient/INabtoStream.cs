namespace Nabto.Edge.Client;

/// <summary>
/// A reliable, ordered byte stream to a device, opened with <see cref="INabtoConnection.OpenStreamAsync"/>.
///
/// One read and one write may be in progress at a time, as the SDK requires; a read and a write
/// may run at the same time. A second read, or a second write or close, throws
/// <see cref="InvalidOperationException"/>.
///
/// The SDK can't stop a single read or write, only the whole stream. Cancelling the token of any
/// operation therefore stops the stream: the operation throws <see cref="OperationCanceledException"/>,
/// and the other operations on the stream fail with <see cref="NabtoErrorCode.Stopped"/>.
///
/// <see cref="IAsyncDisposable.DisposeAsync"/> closes the write direction gracefully, as
/// <see cref="CloseAsync"/> does, and then frees the stream; if the close fails, e.g. because a write
/// is in progress, it stops the stream instead. The close waits for the device to acknowledge all
/// written data, for at most 5 seconds; then the stream is stopped. It never throws. <see cref="IDisposable.Dispose"/>
/// stops the stream at once, failing pending operations with <see cref="NabtoErrorCode.Stopped"/>,
/// and frees it. After that its operations throw <see cref="ObjectDisposedException"/>.
/// </summary>
public interface INabtoStream : IDisposable, IAsyncDisposable
{
    /// <summary>
    /// Read the bytes which are available, at most <c>buffer.Length</c>, waiting until at least one
    /// is. The bytes are read directly into <paramref name="buffer"/>.
    /// </summary>
    /// <param name="buffer">The buffer to read into.</param>
    /// <param name="cancellationToken">Stops the stream (see <see cref="INabtoStream"/>).</param>
    /// <returns>The number of bytes read, or 0 at the end of the stream or if <paramref name="buffer"/> is empty.</returns>
    /// <exception cref="InvalidOperationException">Another read is in progress.</exception>
    /// <exception cref="NabtoException">The read failed, e.g. with <see cref="NabtoErrorCode.Stopped"/>.</exception>
    public ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default);

    /// <summary>Read exactly <c>buffer.Length</c> bytes.</summary>
    /// <param name="buffer">The buffer to fill.</param>
    /// <param name="cancellationToken">Stops the stream (see <see cref="INabtoStream"/>).</param>
    /// <exception cref="EndOfStreamException">The stream ended before the buffer was filled. The
    /// content of the buffer is then undefined.</exception>
    /// <exception cref="InvalidOperationException">Another read is in progress.</exception>
    /// <exception cref="NabtoException">The read failed, e.g. with <see cref="NabtoErrorCode.Stopped"/>.</exception>
    public ValueTask ReadExactlyAsync(Memory<byte> buffer, CancellationToken cancellationToken = default);

    /// <summary>Write all of <paramref name="data"/>.</summary>
    /// <param name="data">The data to write. It is read directly; don't change it until the write is done.</param>
    /// <param name="cancellationToken">Stops the stream (see <see cref="INabtoStream"/>).</param>
    /// <exception cref="InvalidOperationException">Another write or a close is in progress.</exception>
    /// <exception cref="NabtoException">The write failed, e.g. with <see cref="NabtoErrorCode.Closed"/>
    /// after <see cref="CloseAsync"/>, or <see cref="NabtoErrorCode.Stopped"/>.</exception>
    public ValueTask WriteAsync(ReadOnlyMemory<byte> data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Close the write direction: the device reads to the end of the stream once it has received
    /// everything written. Reading is not affected.
    /// </summary>
    /// <param name="cancellationToken">Stops the stream (see <see cref="INabtoStream"/>).</param>
    /// <exception cref="InvalidOperationException">A write or another close is in progress.</exception>
    /// <exception cref="NabtoException">The close failed, e.g. with <see cref="NabtoErrorCode.Stopped"/>.</exception>
    public Task CloseAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// A <see cref="System.IO.Stream"/> which reads from and writes to this stream, for APIs which
    /// take one. It can't seek, and flushing does nothing. Disposing it disposes this stream.
    /// </summary>
    /// <returns>The adapter.</returns>
    public Stream AsStream();
}
