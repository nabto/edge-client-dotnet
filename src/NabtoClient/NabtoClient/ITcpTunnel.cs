namespace Nabto.Edge.Client;

/// <summary>
/// An open TCP tunnel, opened with <see cref="INabtoConnection.OpenTcpTunnelAsync"/>.
///
/// The tunnel listens on <see cref="LocalPort"/> on the local host. Each TCP connection to that
/// port gets its own stream to the device, which connects it to the tunnel's service there, like
/// an SSH tunnel. Existing TCP clients, e.g. an HTTP client or an RTSP player, can then reach the
/// device's service through the local port.
///
/// <see cref="IAsyncDisposable.DisposeAsync"/> closes the tunnel gracefully, as
/// <see cref="CloseAsync"/> does, and then frees it; if the close fails or takes more than 5 seconds,
/// it stops the tunnel instead. It never throws. <see cref="IDisposable.Dispose"/> stops the tunnel at once and frees it.
/// After that <see cref="CloseAsync"/> throws <see cref="ObjectDisposedException"/>; <see cref="LocalPort"/>
/// keeps its value.
/// </summary>
public interface ITcpTunnel : IDisposable, IAsyncDisposable
{
    /// <summary>
    /// The local port the tunnel listens on: the port given to
    /// <see cref="INabtoConnection.OpenTcpTunnelAsync"/>, or the port the system chose if that was 0.
    /// It keeps its value after the tunnel is closed.
    /// </summary>
    public ushort LocalPort { get; }

    /// <summary>Close the tunnel: stop listening on the local port and close the tunnel's connections.</summary>
    /// <param name="cancellationToken">Stops the tunnel instead of waiting for the close. The call
    /// then throws <see cref="OperationCanceledException"/>.</param>
    /// <exception cref="NabtoException">The close failed, e.g. with <see cref="NabtoErrorCode.Stopped"/>.</exception>
    public Task CloseAsync(CancellationToken cancellationToken = default);
}
