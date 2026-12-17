### Breaking changes
 * TCP tunnels are opened in one call: `INabtoConnection.OpenTcpTunnelAsync(service,
   localPort = 0, cancellationToken)` returns an open `ITcpTunnel`.
   `IConnection.CreateTcpTunnel()` and `ITcpTunnel.OpenAsync` are removed.
 * * `ITcpTunnel.GetLocalPort()` is the property `LocalPort`. It is read when the
     tunnel opens, so it never throws and keeps its value after the tunnel is
     closed or disposed.
 * * `ITcpTunnel.Stop()` is removed. Cancel the `CancellationToken` of
     `OpenTcpTunnelAsync` or `CloseAsync`, or dispose the tunnel.

### Added
 * Cancellation of opening and closing a TCP tunnel: cancelling the token stops
   the tunnel, and the call throws `OperationCanceledException`.
