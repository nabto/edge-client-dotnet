# Nabto Edge Client SDK .NET Library

This code is still in development, expect breaking changes to occur in future
versions.

## Requirements

The library targets .NET 10 (net10.0), so apps which reference it must target
net10.0 or later. The client library is trim- and AOT-compatible.

## Platforms

The Nabto Edge Client SDK libraries are committed in `native_libraries/`, for
Linux x64, arm64 and arm (armhf), macOS (one universal library for x64 and
arm64) and 64-bit Windows. `native_libraries/sdk.json` pins them to a tag of
[nabto-client-sdk-releases](https://github.com/nabto/nabto-client-sdk-releases)
with the SHA-256 of each file.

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

## Example usage of the library

The following is a minimal example of how the code can be used, it can probably
be used in many other ways in your C# projects.
```
dotnet new console -n MyDemo
cd MyDemo
dotnet add reference path/to/src/NabtoClient
dotnet add package Microsoft.Extensions.Logging.Console
```

samples/Minimal/Program.cs:
```
using Nabto.Edge.Client;
using Microsoft.Extensions.Logging;

using var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
var client = Nabto.Edge.Client.NabtoClient.Create(new NabtoClientOptions { LoggerFactory = loggerFactory });
var connection = client.CreateConnection(new ConnectionOptions { ProductId = "...", DeviceId = "...", ServerConnectToken = "...", PrivateKey = "..." });
await connection.ConnectAsync();
var response = await connection.CoapAsync(CoapMethod.Get, "/path");
Console.WriteLine(System.Text.Encoding.UTF8.GetString(response.Payload.Span));
```

The IAM library (`src/IamUtil`) pairs with a device and manages its users over a
connection:
```
using Nabto.Edge.ClientIam;

var iam = new IamClient(connection);
await iam.PairPasswordOpenAsync("alice", "open-pairing-password");
var me = await iam.GetCurrentUserAsync();
```


# Testing of the code.

dotnet test runs NabtoClient and IamUtil tests. IamUtil is using local test devices which is started as a background process.
