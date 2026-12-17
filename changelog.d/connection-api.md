### Breaking changes
 * `IConnection` is renamed `INabtoConnection`, and connections are created with
   their options: `INabtoClient.CreateConnection(ConnectionOptions)`.
 * * `ConnectionOptions` is a record with `init` properties, so options can be
     combined with `with`, e.g.
     `deviceOptions with { PrivateKey = key }`.
 * * `SetOptions(ConnectionOptions)` is `UpdateOptions(ConnectionOptions)`.
     `SetOptions(string json)` and `GetOptionsAsJson()` are removed; use
     `ConnectionOptions`.
 * * `GetOptions()`, `GetDeviceFingerprint()`, `GetClientFingerprint()` and
     `GetConnectionType()` are the properties `Options`, `DeviceFingerprint`,
     `ClientFingerprint` and `Type`.
 * * `GetLocalChannelErrorCode()`, `GetRemoteChannelErrorCode()` and
     `GetDirectCandidatesChannelErrorCode()` are the `ChannelErrors` property, a
     record with `Local`, `Remote` and `DirectCandidates`.
 * * `ConnectionEventHandlers` is the standard event `StateChanged`
     (`EventHandler<ConnectionEventArgs>`). `ConnectionEvent` and
     `ConnectionType` are top-level enums.
 * * `IConnection.Stop()` is removed. Cancel the `CancellationToken` of
     `ConnectAsync`, `PasswordAuthenticateAsync` or `CloseAsync`, or dispose the
     connection.

### Added
 * `ConnectAsync`, `PasswordAuthenticateAsync` and `CloseAsync` take a
   `CancellationToken`. Cancelling stops the connection (the SDK can't stop
   these operations alone), and the call throws `OperationCanceledException`.
 * `INabtoConnection.ReadEventsAsync()`: the connection events as an
   `IAsyncEnumerable<ConnectionEvent>`. Each enumeration has its own listener.
