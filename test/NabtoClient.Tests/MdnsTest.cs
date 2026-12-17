using Xunit;

namespace Nabto.Edge.Client.Tests;

public class MdnsTest
{
    // On macOS 15 and later, Local Network privacy blocks multicast for command-line processes which
    // have not been granted access, as on the GitHub macOS runners (see build_and_test.yml), so
    // scans which must find a device are opt in there with NABTO_TEST_LOCAL_MDNS_DEVICE=1.
    private static bool LocalDevicesAreVisible =>
        !OperatingSystem.IsMacOS() || Environment.GetEnvironmentVariable("NABTO_TEST_LOCAL_MDNS_DEVICE") == "1";

    // Scans until the device is found. Other test devices (e.g. those of the IamUtil tests running
    // in parallel) are also announced.
    private static async Task<MdnsResult> FindAsync(INabtoClient client, TestDeviceRunner device)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await foreach (var result in client.ScanMdnsAsync(cancellationToken: cts.Token))
        {
            if (result.DeviceId == device.DeviceId)
            {
                return result;
            }
        }
        throw new Exception("The scan ended without finding the device");
    }

    [Fact]
    public async Task FindADevice()
    {
        if (!LocalDevicesAreVisible)
        {
            return;
        }
        using var client = NabtoClient.Create();
        using var device = new TestDeviceRunner();
        var result = await FindAsync(client, device);
        Assert.Equal(device.ProductId, result.ProductId);
        Assert.NotEqual(MdnsAction.Remove, result.Action);
        Assert.NotEmpty(result.ServiceInstanceName);
        Assert.Equal(device.DeviceId, result.TxtItems["deviceid"]);
        Assert.Equal(device.FriendlyName, result.TxtItems["fn"]);
    }

    [Fact]
    public async Task TwoScansAtOnce()
    {
        if (!LocalDevicesAreVisible)
        {
            return;
        }
        using var client = NabtoClient.Create();
        using var device = new TestDeviceRunner();
        var results = await Task.WhenAll(FindAsync(client, device), FindAsync(client, device));
        Assert.All(results, r => Assert.Equal(device.ProductId, r.ProductId));
    }

    [Fact]
    public async Task CancelAScan()
    {
        using var client = NabtoClient.Create();
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        var ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var _ in client.ScanMdnsAsync(cancellationToken: cts.Token))
            {
            }
        });
        Assert.Equal(cts.Token, ex.CancellationToken);
    }

    [Fact]
    public async Task CancelledBeforeTheScan()
    {
        using var client = NabtoClient.Create();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var _ in client.ScanMdnsAsync(cancellationToken: new CancellationToken(true)))
            {
            }
        });
    }

    [Fact]
    public async Task DisposingTheClientEndsTheScan()
    {
        var client = NabtoClient.Create();
        var scan = Task.Run(async () =>
        {
            await foreach (var _ in client.ScanMdnsAsync())
            {
            }
        });
        await Task.Delay(300);
        client.Dispose();
        await scan.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task DisposingTheClientBetweenResultsEndsTheScan()
    {
        if (!LocalDevicesAreVisible)
        {
            return;
        }
        var client = NabtoClient.Create();
        using var device = new TestDeviceRunner();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        int results = 0;
        await foreach (var _ in client.ScanMdnsAsync(cancellationToken: cts.Token))
        {
            results++;
            client.Dispose();
        }
        Assert.Equal(1, results);
    }

    [Fact]
    public void ScanIsLazy()
    {
        // Nothing starts until the enumeration does, so an unused scan needs no disposing.
        using var client = NabtoClient.Create();
        client.Stop();
        _ = client.ScanMdnsAsync();
    }
}
