using Nabto.Edge.Client;
using Microsoft.Extensions.Logging;
using System.CommandLine;

class Program
{
    public static async Task Main(string[] args)
    {
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
        using var client = NabtoClient.Create(new NabtoClientOptions { LoggerFactory = loggerFactory });

        var productIdOption = new Option<string?>(
            name: "-p",
            description: "The product id to use."
            )
        { IsRequired = true };

        var deviceIdOption = new Option<string?>(
            name: "-d",
            description: "The device id to use.")
        { IsRequired = true };

        var rootCommand = new RootCommand("Stream Reader App");
        rootCommand.AddOption(productIdOption);
        rootCommand.AddOption(deviceIdOption);

        rootCommand.SetHandler(async (productIdValue, deviceIdValue) =>
        {
            using var cts = new CancellationTokenSource();
            Console.CancelKeyPress += (_, args) =>
            {
                args.Cancel = true;
                cts.Cancel();
            };
            Console.WriteLine("Press CTRL-C to exit.");

            var privateKey = client.CreatePrivateKey();
            await using var connection = client.CreateConnection(new ConnectionOptions { PrivateKey = privateKey, ProductId = productIdValue, DeviceId = deviceIdValue, ServerConnectToken = "demosct" });

            try
            {
                await connection.ConnectAsync(cts.Token);
                await using var stream = await connection.OpenStreamAsync(1234, cts.Token);
                var buffer = new byte[1024];
                long readTotal = 0;
                long readIncremental = 0;
                while (true)
                {
                    int read = await stream.ReadAsync(buffer, cts.Token);
                    if (read == 0)
                    {
                        Console.WriteLine("The device closed the stream. Total Read: " + readTotal);
                        break;
                    }
                    readTotal += read;
                    readIncremental += read;

                    if (readIncremental > 1024 * 1024)
                    {
                        Console.WriteLine("Total Read: " + readTotal);
                        readIncremental = 0;
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (NabtoException e)
            {
                Console.WriteLine("Failed: " + e.Message);
            }
        }, productIdOption, deviceIdOption);
        await rootCommand.InvokeAsync(args);
    }
};
