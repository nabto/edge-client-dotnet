# Nabto Edge Client SDK .NET Library

This code is still in development, expect breaking changes to occur in future
versions.

## Requirements

The library targets .NET 10 (net10.0), so apps which reference it must target
net10.0 or later. The client library is trim- and AOT-compatible.

## Compatible C# environments

Linux x86_64
Windows x86_64
Macos intel, arm

Other environments can be supported if the correct .so, .dll or .dylib is
available when running the resulting app/code.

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
