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
