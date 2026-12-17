using Nabto.Edge.Client;
using Microsoft.Extensions.Logging;
using Nabto.Edge.Client.Tests;

using System.Collections.Generic;
//using System.CommandLine;

class FoundDevice
{
    public string DeviceId = "";
}

class Scanner
{
    private Dictionary<string, MdnsResult> _devices = new Dictionary<string, MdnsResult>();
    public Scanner()
    {

    }

    void ResultHandler(MdnsResult mdnsResult)
    {
        if (mdnsResult.Action == MdnsAction.Add || mdnsResult.Action == MdnsAction.Update)
        {
            _devices[mdnsResult.ServiceInstanceName] = mdnsResult;
        }
        else if (mdnsResult.Action == MdnsAction.Remove)
        {
            _devices.Remove(mdnsResult.ServiceInstanceName);
        }

    }

    public async Task<List<FoundDevice>> GetDevices(INabtoClient client, int timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        try
        {
            await foreach (var result in client.ScanMdnsAsync(cancellationToken: cts.Token))
            {
                ResultHandler(result);
            }
        }
        catch (OperationCanceledException)
        {
        }
        List<FoundDevice> devices = new List<FoundDevice>();
        foreach (var d in _devices.Values)
        {
            if (d.DeviceId != null)
            {
                devices.Add(new FoundDevice { DeviceId = d.DeviceId });
            }
        }
        return devices;
    }
}


class Program
{
    private static readonly AutoResetEvent _closing = new AutoResetEvent(false);

    protected static void ctrlCHandler(object? sender, ConsoleCancelEventArgs args)
    {
        _closing.Set();
    }

    private static void GcCallback(object? state)
    {
        Console.WriteLine("invoking GC");
        GC.Collect();
        Console.WriteLine("GC done");

    }

    public static async Task DoMdnsScanAsync(int taskNumber, int n)
    {
        using (var client = NabtoClient.Create())
        {
            for (int i = 0; i < n; i++)
            {
                var scanner = new Scanner();
                var devices = await scanner.GetDevices(client, 500);
                Console.WriteLine("Scan {0}.{1} done found {2} devices", taskNumber, i, devices.Count);
            }
        }
    }

    public static async Task DoConnections(int taskNumber, int n)
    {
        using (var client = NabtoClient.Create())
        {
            //using var loggerFactory = LoggerFactory.Create (builder => builder.AddConsole().AddDebug().SetMinimumLevel(LogLevel.Trace));
            //using var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole().AddDebug().SetMinimumLevel(LogLevel.Trace));
            //var logger = loggerFactory.CreateLogger<NabtoClient>();
            //client.SetLogger(logger);


            //var c2 = Nabto.Edge.Client.Impl.NabtoClient.Create();

            // for (int j = 0; j < 1000; j++) {
            //     var l = Nabto.Edge.Client.Impl.Listener.Create(c2);
            //     Int64 sum = 0;


            //     for (Int64 k = 0; k < 10000000; k++) {
            //          sum+=k;
            //     }
            //     // Console.WriteLine("{0}", sum);
            //     l.Stop();

            //     for (Int64 k = 0; k < 10000000; k++) {
            //         sum+=k;
            //     }
            //     Console.WriteLine("{0}", sum);
            // }


            for (int i = 0; i < n; i++)
            {
                var device = TestDevices.GetTcpTunnelDevice();
                using (var connection = client.CreateConnection(device.GetConnectOptions() with { PrivateKey = client.CreatePrivateKey() }))
                {
                    await connection.ConnectAsync();

                    // Int64 sum = 0;


                    // for (Int64 j = 0; j < 1000000000; j++) {
                    //     sum+=j;
                    // }
                    // Console.WriteLine("{0}", sum);

                    //var coapRequest = connection.CreateCoapRequest("GET", "/hello-world");
                    //var response = await coapRequest.ExecuteAsync();


                    var tunnel = connection.CreateTcpTunnel();

                    ushort localPort = 0;
                    await tunnel.OpenAsync("http", localPort);
                    ushort boundPort = tunnel.GetLocalPort();
                    using (HttpClient httpClient = new HttpClient())
                    {

                        using HttpResponseMessage response = await httpClient.GetAsync("http://127.0.0.1:" + boundPort + "/");
                        response.EnsureSuccessStatusCode();
                        string responseBody = await response.Content.ReadAsStringAsync();
                    }
                    await tunnel.CloseAsync();

                    await connection.CloseAsync();
                    Console.WriteLine("connection {0}.{1} {2}", taskNumber, i, connection.GetHashCode());
                }
            }
        }
    }

    public static async Task Main(string[] args)
    {
        try
        {
            System.Threading.Timer timer = new System.Threading.Timer(GcCallback, null, 200, 200);
            var tasks = new List<Task>();

            for (int j = 0; j < 100; j++)
            {
                var k = j;
                tasks.Add(Task.Run(() => DoConnections(k, 100)));
                //tasks.Add(Task.Run(() => DoMdnsScanAsync(k,100)));
            }

            await Task.WhenAll(tasks);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }

};
