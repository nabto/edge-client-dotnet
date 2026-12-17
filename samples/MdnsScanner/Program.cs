using Nabto.Edge.Client;
using Microsoft.Extensions.Logging;

class Program
{
    public static async Task Main()
    {
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
        using var client = NabtoClient.Create(new NabtoClientOptions { LoggerFactory = loggerFactory });

        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, args) =>
        {
            args.Cancel = true;
            cts.Cancel();
        };
        Console.WriteLine("Press CTRL-C to exit.");

        try
        {
            await foreach (var r in client.ScanMdnsAsync(cancellationToken: cts.Token))
            {
                Console.WriteLine("Mdns Result. Action: " + r.Action + ", ServiceInstanceName " + r.ServiceInstanceName + ", ProductId: " + r.ProductId + ", DeviceId: " + r.DeviceId);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
