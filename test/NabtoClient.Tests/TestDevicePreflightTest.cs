namespace Nabto.Edge.Client.Tests;

// Connects to each remote test device which the other tests use. CI runs these first, as their own
// step, so a test device which is down shows up as that instead of as failures across the suite.
// The never-attached device (GetNotAttachedDevice) is left out on purpose.
[Trait("Category", "Preflight")]
public class TestDevicePreflightTest
{
    public static IEnumerable<object[]> RemoteDevices()
    {
        yield return new object[] { "coap", TestDevices.GetCoapDevice() };
        yield return new object[] { "stream", TestDevices.GetStreamDevice() };
        yield return new object[] { "tcp tunnel", TestDevices.GetTcpTunnelDevice() };
        yield return new object[] { "password authenticate", TestDevices.GetPasswordAuthenticateDevice() };
    }

    [Theory]
    [MemberData(nameof(RemoteDevices))]
    public async Task RemoteDeviceIsAttached(string name, TestDevice device)
    {
        using var client = NabtoClient.Create();
        using var connection = client.CreateConnection(new ConnectionOptions());
        connection.UpdateOptions(device.GetConnectOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = client.CreatePrivateKey() });
        try
        {
            await connection.ConnectAsync();
        }
        catch (NabtoException e)
        {
            throw new Xunit.Sdk.XunitException(
                $"The {name} test device {device.ProductId}/{device.DeviceId} is not reachable: {e.Message} " +
                $"(local: {e.Error}, remote channel: {connection.ChannelErrors.Remote})");
        }
        await connection.CloseAsync();
    }
}
