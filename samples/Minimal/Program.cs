using Nabto.Edge.Client;
using Microsoft.Extensions.Logging;

using var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
var client = Nabto.Edge.Client.NabtoClient.Create(new NabtoClientOptions { LoggerFactory = loggerFactory });
var connection = client.CreateConnection();
connection.SetOptions(new ConnectionOptions { ProductId = "...", DeviceId = "...", ServerConnectToken = "...", PrivateKey = "..." });
await connection.ConnectAsync();
var coapRequest = connection.CreateCoapRequest("GET", "/path");
var response = await coapRequest.ExecuteAsync();
Console.WriteLine(System.Text.Encoding.UTF8.GetString(response.GetResponsePayload()));
