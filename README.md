# Nabto Edge Client SDK .NET Library

A .NET library for the [Nabto Edge](https://docs.nabto.com/developer/guides/overview/nabto-edge.html)
Client SDK: connect to Nabto Edge devices and use CoAP, streams and TCP tunnels
over the connection, discover devices on the local network with mDNS, and pair
with devices and manage their users with the IAM library.

The library is in development (version 0.x): a minor version can have breaking
changes. Each is described in [CHANGELOG.md](CHANGELOG.md), and
[docs/migrating-to-0.12.md](docs/migrating-to-0.12.md) describes moving from
0.11 to 0.12.

## Requirements

The library targets .NET 10 (`net10.0`), so apps which reference it must target
`net10.0` or later. The libraries are trim- and AOT-compatible.

## Using the library

The library is used from source; it is not published to NuGet. Add this
repository to your project pinned to a release tag, e.g. as a git submodule:

```
git submodule add https://github.com/nabto/edge-client-dotnet.git external/edge-client-dotnet
git -C external/edge-client-dotnet checkout v0.12.0
git add external/edge-client-dotnet
```

and reference the projects you use:

```
dotnet add reference external/edge-client-dotnet/src/NabtoClient/NabtoClient.csproj
dotnet add reference external/edge-client-dotnet/src/IamUtil/IamUtil.csproj
```

`NabtoClient` is the client library (namespace `Nabto.Edge.Client`). `IamUtil`
is the IAM library (namespace `Nabto.Edge.ClientIam`), which references
`NabtoClient`.

To update to a newer release, read its section in [CHANGELOG.md](CHANGELOG.md),
check out its tag and commit the submodule:

```
git -C external/edge-client-dotnet fetch --tags
git -C external/edge-client-dotnet checkout v0.12.1
git add external/edge-client-dotnet
```

Releases are listed on the
[releases page](https://github.com/nabto/edge-client-dotnet/releases), and
[BRANCHES.md](BRANCHES.md) shows which versions are supported.

## Quick start

```
dotnet new console -n MyDemo
cd MyDemo
dotnet add reference path/to/edge-client-dotnet/src/NabtoClient/NabtoClient.csproj
dotnet add package Microsoft.Extensions.Logging.Console
```

Program.cs (also in [samples/Minimal](samples/Minimal/Program.cs)):

```csharp
using Nabto.Edge.Client;
using Microsoft.Extensions.Logging;

using var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
await using var client = NabtoClient.Create(new NabtoClientOptions { LoggerFactory = loggerFactory });
await using var connection = client.CreateConnection(new ConnectionOptions
{
    ProductId = "pr-...",
    DeviceId = "de-...",
    ServerConnectToken = "...",
    PrivateKey = client.CreatePrivateKey(),
});
await connection.ConnectAsync();
var response = await connection.CoapAsync(CoapMethod.Get, "/hello-world");
Console.WriteLine($"{response.StatusCode}: {System.Text.Encoding.UTF8.GetString(response.Payload.Span)}");
```

A real app creates the private key once and stores it, because the device
recognizes the client by the key's fingerprint (`connection.GetClientFingerprint()`).

The IAM library pairs with a device and manages its users over a connection:

```csharp
using Nabto.Edge.ClientIam;

var iam = new IamClient(connection);
await iam.PairPasswordOpenAsync("alice", "open-pairing-password");
var me = await iam.GetCurrentUserAsync();
```

More samples are in [samples/](samples): an interactive command line client,
an mDNS scanner and a TCP tunnel.

## Threading, cancellation and disposal

 * **Threads.** Every operation is asynchronous. The continuations of the
   library's tasks run on the thread pool, never on the SDK's own threads, so
   your code can block or call back into the library without stalling the SDK.
   Connection events (`StateChanged`) are raised on the thread pool, one at a
   time and in the order they happened; an exception from a handler is logged
   and doesn't stop later events. Logging is different: the SDK calls the
   logger from `NabtoClientOptions.LoggerFactory` on its own threads,
   synchronously, so the logger must be quick and must not call the client.
 * **Cancellation.** Operations take a `CancellationToken`. Cancelling it makes
   the call throw `OperationCanceledException`. Cancelling a CoAP request stops
   only that request; the connection stays usable. The SDK can't stop the other
   operations alone, so cancelling one stops the object it runs on: the
   connection for `ConnectAsync`, `PasswordAuthenticateAsync` and `CloseAsync`,
   the stream for a stream operation, and the tunnel for a tunnel operation.
 * **Disposal.** `DisposeAsync()` (`await using`) closes a connection, stream or
   tunnel gracefully, waiting at most 5 seconds for the device, and never
   throws. `Dispose()` stops it at once, and its pending operations fail with
   `NabtoErrorCode.Stopped`. A disposed object throws `ObjectDisposedException`.
   `INabtoClient.Stop()` stops every operation of a client.
 * **Errors.** SDK errors are `NabtoException`, with the error in `Error`
   (`NabtoErrorCode`). IAM errors are `IamException` with an `IamError`. Both
   derive from `NabtoEdgeException`.

## Platforms

The Nabto Edge Client SDK libraries are committed in `native_libraries/`, for
Linux x64, arm64 and arm (armhf), macOS (one universal library for x64 and
arm64) and 64-bit Windows. `native_libraries/sdk.json` pins them to a tag of
[nabto-client-sdk-releases](https://github.com/nabto/nabto-client-sdk-releases)
with the SHA-256 of each file. The Linux libraries need glibc 2.34 or newer.

A build copies them to `runtimes/<rid>/native/` in the app's output, and the
library loads the one for the platform it runs on:

 * A portable build (`dotnet build`, `dotnet run`) gets every platform's library.
 * A build for one platform (`dotnet publish -r linux-x64`) gets only that
   platform's library. If the app reaches this library through a class library
   of its own, that class library must set `<IsRidAgnostic>false</IsRidAgnostic>`
   so the runtime identifier is passed on; otherwise every library is copied,
   which works but is larger.

On other platforms, put a `nabto_client` library where the default native
library search finds it, e.g. next to the app.

To move to another SDK release, run `build-scripts/update_sdk.py update <tag>`
(e.g. `v5.16.1`) and commit the result.

## Development

`dotnet test` runs the tests of both libraries. Many of them connect to test
devices which Nabto runs on the internet, and the IAM tests also start local
test devices in the background. The tests in the `Preflight` category check
that the remote test devices are attached, so a failure there means the test
devices are down, not the code.

A change worth mentioning to users adds an entry to [changelog.d/](changelog.d)
in the same PR. Releases are made as described in [RELEASING.md](RELEASING.md).
