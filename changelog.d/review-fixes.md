### Changed
 * `ToString()` of `ConnectionOptions`, `IamUser` and `IamSettings` prints the
   private key, server key, tokens, passwords and SCTs as `[redacted]`, so
   logging one of them doesn't leak credentials.
 * `DisposeAsync()` of a connection, stream or TCP tunnel waits at most 5
   seconds for the graceful close, then stops the object. Before, it could wait
   until the keep-alive gave up when the device could no longer be reached.

### Bug fixes
 * `PasswordAuthenticateAsync` and `CoapAsync` throw `ArgumentNullException`
   for a null username, password or path, instead of passing a null pointer to
   the SDK.
 * An operation started on a stopped client no longer blocks the calling thread
   for up to 10 seconds while the SDK resolves it.
 * The SDK's log callback is removed before the client is freed, as the SDK
   requires.
