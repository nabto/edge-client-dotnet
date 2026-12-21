### Breaking changes
 * Clients are created with `NabtoClient.Create(NabtoClientOptions?)`.
   `INabtoClient.Create()` is removed.
 * The implementation classes (`NabtoClientImpl`, `ConnectionImpl`,
   `StreamImpl`, `TcpTunnelImpl`, `CoapRequestImpl`, `CoapResponseImpl`) are
   internal. Their public `IntPtr` constructors and `GetHandle()` methods are
   removed. Use the interfaces (`INabtoClient`, `INabtoConnection`, ...), which can
   also be implemented by test doubles.
 * `INabtoClient.GetVersion()` is replaced by the `INabtoClient.SdkVersion`
   property.

### Added
 * `NabtoClientOptions.LoggerFactory`. The SDK's log messages use the category
   `Nabto.Edge.Client.Sdk` and the wrapper's own messages `Nabto.Edge.Client`
   (`NabtoClient.SdkLogCategory` and `NabtoClient.LogCategory`).

### Changed
 * `INabtoClient.SetLogger()` is obsolete. Use
   `NabtoClientOptions.LoggerFactory`. `SetLogger` will be removed in a later
   version.
