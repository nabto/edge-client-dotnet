# Migrating from 0.11 to 0.12

0.12 replaces the API of 0.11 with one that follows .NET conventions: objects are
created ready to use, operations take a `CancellationToken`, results are
immutable records, errors are enums, and the implementation classes are
internal. This guide lists every API of 0.11 that was removed or changed, and
what to use instead. `CHANGELOG.md` has the full list of changes, including the
bug fixes.

Before you start:

 * Apps must target .NET 10 (`net10.0`) or later. 0.11 targeted .NET 7.
 * The library depends on `Microsoft.Extensions.Logging.Abstractions` only. If
   your app used a logging provider through the library's dependency on
   `Microsoft.Extensions.Logging`, reference the provider package yourself.
 * The SDK libraries are copied to `runtimes/<rid>/native/` instead of the
   output root. If your build or installer copies `nabto_client.dll`,
   `libnabto_client.so` or `libnabto_client.dylib` by name, copy the
   `runtimes/` folder instead (see "Platforms" in the README).
 * 0.11 gets no further releases.

## A short example

```csharp
// 0.11
using var client = INabtoClient.Create();
client.SetLogger(logger);
using var connection = client.CreateConnection();
connection.SetOptions(new ConnectionOptions { ProductId = pid, DeviceId = did, PrivateKey = key });
await connection.ConnectAsync();
using var request = connection.CreateCoapRequest("GET", "/hello-world");
var response = await request.ExecuteAsync();
ushort status = response.GetResponseStatusCode();
byte[] body = response.GetResponsePayload();

// 0.12
await using var client = NabtoClient.Create(new NabtoClientOptions { LoggerFactory = loggerFactory });
await using var connection = client.CreateConnection(new ConnectionOptions { ProductId = pid, DeviceId = did, PrivateKey = key });
await connection.ConnectAsync(cancellationToken);
var response = await connection.CoapAsync(CoapMethod.Get, "/hello-world", cancellationToken: cancellationToken);
ushort status = response.StatusCode;
ReadOnlyMemory<byte> body = response.Payload;
```

## Things which work differently

 * **Stopping an operation.** The `Stop()` methods of connections, CoAP
   requests, streams, tunnels and mDNS scanners are removed. Cancel the
   `CancellationToken` passed to the operation; the call then throws
   `OperationCanceledException`. Cancelling a CoAP request stops only that
   request. The SDK can't stop the other operations alone, so cancelling one
   stops the connection, stream or tunnel it runs on.
   `INabtoClient.Stop()` is kept.
 * **Disposing.** `DisposeAsync()` of a connection, stream or tunnel now closes
   it gracefully first, as `CloseAsync()` does, for at most 5 seconds, and never
   throws. `Dispose()` stops it at once. Prefer `await using`. Using an object
   after it (or, for a connection, its client) is disposed throws
   `ObjectDisposedException`.
 * **Errors.** Error codes are the `NabtoErrorCode` enum instead of `int`
   constants, so `catch (NabtoException e) when (e.ErrorCode == NabtoClientError.NO_CHANNELS)`
   becomes `catch (NabtoException e) when (e.Error == NabtoErrorCode.NoChannels)`.
   `NabtoException`, `AllocationException` and the IAM library's `IamException`
   derive from `NabtoEdgeException`, so one `catch` handles every Nabto failure.
 * **End of stream.** Reading from a stream returns 0 at the end instead of
   throwing `NabtoException` with `EOF`.
 * **Threads.** Continuations of the library's tasks run on the thread pool, and
   connection events are raised on the thread pool, one at a time and in order.
   Logging is different: the SDK calls the logger on its own threads,
   synchronously, and the logger must not call the client (see
   `NabtoClientOptions.LoggerFactory`).
 * **Handlers that throw.** An exception thrown by a `StateChanged` handler is
   logged and later events are still delivered.

## Client

| 0.11 | 0.12 |
|---|---|
| `INabtoClient.Create()` | `NabtoClient.Create(NabtoClientOptions?)` |
| `client.SetLogger(logger)` | `new NabtoClientOptions { LoggerFactory = loggerFactory }`. `SetLogger` still works but is obsolete. The SDK logs to the category `Nabto.Edge.Client.Sdk` (`NabtoClient.SdkLogCategory`), the wrapper to `Nabto.Edge.Client` (`NabtoClient.LogCategory`). |
| `client.GetVersion()` | `client.SdkVersion` |
| `client.CreateConnection()` then `SetOptions(...)` | `client.CreateConnection(ConnectionOptions)` |
| `client.CreateMdnsScanner(subtype)` | `client.ScanMdnsAsync(subtype, cancellationToken)`, see [mDNS](#mdns) |
| `NabtoClientImpl`, `ConnectionImpl`, `StreamImpl`, `TcpTunnelImpl`, `CoapRequestImpl`, `CoapResponseImpl` and their `IntPtr` constructors and `GetHandle()` | Internal. Use the interfaces, which test doubles can implement. |

## Connections

| 0.11 | 0.12 |
|---|---|
| `IConnection` | `INabtoConnection` |
| `ConnectionOptions` with setters | A record with `init` properties. Combine options with `with`: `deviceOptions with { PrivateKey = key }`. |
| `SetOptions(ConnectionOptions)` | `UpdateOptions(ConnectionOptions)` |
| `SetOptions(string json)` | `UpdateOptions(string json)` |
| `GetOptions()` | `Options` |
| `GetOptionsAsJson()` | `GetOptionsAsJson()` (unchanged) |
| `GetDeviceFingerprint()`, `GetClientFingerprint()` | `DeviceFingerprint`, `ClientFingerprint` |
| `GetConnectionType()` returning `IConnection.ConnectionType` | `Type`, of the top-level enum `ConnectionType` |
| `GetLocalChannelErrorCode()`, `GetRemoteChannelErrorCode()`, `GetDirectCandidatesChannelErrorCode()` returning `int` | `ChannelErrors.Local`, `.Remote` and `.DirectCandidates`, of type `NabtoErrorCode` |
| `ConnectionEventHandlers += e => ...` | `StateChanged += (sender, args) => ...`, with the event in `args.Event`. Or `await foreach (var e in connection.ReadEventsAsync(cancellationToken))`. |
| `IConnection.ConnectionEvent` | The top-level enum `ConnectionEvent` |
| `ConnectAsync()`, `PasswordAuthenticateAsync(u, p)`, `CloseAsync()` | The same, with a `CancellationToken` |
| `Stop()` | Cancel the operation's token, or dispose the connection |

## CoAP

| 0.11 | 0.12 |
|---|---|
| `connection.CreateCoapRequest("GET", path)` then `ExecuteAsync()` | `connection.CoapAsync(CoapMethod.Get, path, cancellationToken: cancellationToken)` |
| `request.SetRequestPayload(CoapContentFormat.APPLICATION_CBOR, data)` | `connection.CoapAsync(CoapMethod.Post, path, data, CoapContentFormat.ApplicationCbor, cancellationToken)`. A payload without a content format throws `ArgumentException`. |
| `CoapContentFormat.TEXT_PLAIN` and the other `static ushort` fields | The enum `CoapContentFormat`: `CoapContentFormat.TextPlain`, ... Other formats are cast: `(CoapContentFormat)11542`. |
| `ICoapResponse.GetResponseStatusCode()` | `CoapResponse.StatusCode` |
| `GetResponseContentFormat()`, throwing `NO_DATA` without one | `ContentFormat`, null without one |
| `GetResponsePayload()`, throwing `NO_DATA` without one | `Payload`, a `ReadOnlyMemory<byte>`, empty without one |
| `ICoapRequest.Stop()` | Cancel the token |

The response is a copy, so it stays valid after the connection is disposed.

## Streams

| 0.11 | 0.12 |
|---|---|
| `connection.CreateStream()` then `OpenAsync(port)` | `connection.OpenStreamAsync(port, cancellationToken)` |
| `IStream` | `INabtoStream` |
| `byte[] data = await stream.ReadSomeAsync(max)` | `int n = await stream.ReadAsync(buffer, cancellationToken)`, which reads into your buffer and returns 0 at the end of the stream |
| `byte[] data = await stream.ReadAllAsync(count)` | `await stream.ReadExactlyAsync(buffer, cancellationToken)`, which throws `EndOfStreamException` if the stream ends first |
| `WriteAsync(byte[])` | `WriteAsync(ReadOnlyMemory<byte>, cancellationToken)` |
| `CloseAsync()` | `CloseAsync(cancellationToken)` |
| `Stop()` | Cancel the operation's token, or dispose the stream |
| `OperationInProgress` from a second concurrent read, or a second concurrent write or close | `InvalidOperationException` |

`stream.AsStream()` gives a `System.IO.Stream` for APIs such as `CopyToAsync`
and `StreamReader`.

## TCP tunnels

| 0.11 | 0.12 |
|---|---|
| `connection.CreateTcpTunnel()` then `OpenAsync(service, localPort)` | `connection.OpenTcpTunnelAsync(service, localPort, cancellationToken)`; `localPort` defaults to 0, any free port |
| `GetLocalPort()` | `LocalPort`, which keeps its value after the tunnel is closed |
| `CloseAsync()` | `CloseAsync(cancellationToken)` |
| `Stop()` | Cancel the operation's token, or dispose the tunnel |

## mDNS

```csharp
// 0.11
using var scanner = client.CreateMdnsScanner();
scanner.Handlers += result => Console.WriteLine(result.DeviceId);
scanner.Start();
await Task.Delay(TimeSpan.FromSeconds(5));
scanner.Stop();

// 0.12
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
try
{
    await foreach (var result in client.ScanMdnsAsync(cancellationToken: cts.Token))
    {
        Console.WriteLine(result.DeviceId);
    }
}
catch (OperationCanceledException)
{
}
```

| 0.11 | 0.12 |
|---|---|
| `IMdnsScanner` with `Start()`, `Stop()` and `Handlers` | `ScanMdnsAsync()`. The scan runs while it is enumerated; leave the loop or cancel the token to stop it. |
| `MdnsResult` with setters | An immutable record |
| `ProductId`, `DeviceId` empty when not announced | null |
| `TxtItems`, a `Dictionary<string, string>?` | An `IReadOnlyDictionary<string, string>`, empty when there are none |
| `MdnsResult.MdnsAction` | The top-level enum `MdnsAction` (`Add`, `Update`, `Remove`) |

## Errors

| 0.11 | 0.12 |
|---|---|
| `NabtoClientError.NO_CHANNELS` and the other `int` constants | `NabtoErrorCode.NoChannels`, ... |
| `NabtoException.ErrorCode` (`int`) | `NabtoException.Error` (`NabtoErrorCode`). `NativeErrorCode` has the SDK's value, for codes from a newer SDK which are `NabtoErrorCode.Unknown`. |
| `NabtoClientError.GetErrorMessage(code)`, `GetErrorString(code)` | The exception's `Message` |
| `new NabtoException(int)` | `new NabtoException(NabtoErrorCode)` |
| `NabtoException` and `AllocationException` deriving from `Exception` | Both derive from `NabtoEdgeException` |

## IAM

The static `IamUtil` class is replaced by `IamClient`, created for a
connection. Its methods are those of `IamUtil` without the connection
parameter, and each takes a `CancellationToken`:

```csharp
// 0.11
await IamUtil.PairPasswordOpenAsync(connection, "alice", password);
var me = await IamUtil.GetCurrentUserAsync(connection);

// 0.12
var iam = new IamClient(connection);
await iam.PairPasswordOpenAsync("alice", password, cancellationToken);
var me = await iam.GetCurrentUserAsync(cancellationToken);
```

| 0.11 | 0.12 |
|---|---|
| `IamUtil.X(connection, ...)` | `new IamClient(connection).X(..., cancellationToken)` |
| `IamUser` with setters | A record with `init` properties; `Username` is required and not null |
| `Fcm` with `ProjectId` and `Token` setters | `new Fcm(projectId, token)`. A user whose FCM configuration lacks either value has `Fcm` null. |
| `DeviceDetails`, `IamSettings` with public fields | Records with `init` properties |
| `DeviceDetails.Modes`, a `HashSet<PairingMode>` | An `IReadOnlySet<PairingMode>` |
| `GetRolesAsync()`, `GetNotificationCategoriesAsync()`, `IamUser.NotificationCategories` returning `List<string>` | `IReadOnlyList<string>` |
| `UpdateUserNotificationCategoriesAsync(connection, username, List<string>)` | `UpdateUserNotificationCategoriesAsync(username, IEnumerable<string>, cancellationToken)` |
| `IamError.USERNAME_EXISTS` and the other upper-case members | `IamError.UsernameExists`, ... |
| `IamError.USER_OR_ROLE_DOES_NOT_EXISTS` | `IamError.UserOrRoleDoesNotExist` |
| `PairingMode.LOCAL_OPEN` and the other upper-case members | `PairingMode.LocalOpen`, `PasswordOpen`, `PasswordInvite`, `LocalInitial` |
| `IamException` deriving from `Exception` | Derives from `NabtoEdgeException` |

Behaviour which changed:

 * Usernames are escaped in request paths, so the username `a/role` is that
   user instead of the `/role` endpoint of user `a`.
 * `CreateUserAsync()` deletes the user again if setting one of its properties
   fails or the call is cancelled. If the deletion fails too, its exception is in
   the thrown exception's `Data[IamClient.RollbackFailureKey]`.
 * A response which can't be decoded throws `IamException` with
   `IamError.CannotParseResponse` and the cause as the inner exception, instead
   of an exception from the CBOR library.
