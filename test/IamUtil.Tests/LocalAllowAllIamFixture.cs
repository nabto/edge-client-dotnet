namespace Nabto.Edge.ClientIam.Tests;

using Xunit;

using Nabto.Edge.Client.Tests;
using Nabto.Edge.Client;

public class LocalAllowAllIamFixture : IAsyncLifetime, IDisposable
{

    protected Nabto.Edge.Client.INabtoClient _client;
    protected INabtoConnection _connection;

    // A new IamClient each time, because a failed first connect replaces _connection.
    protected IamClient Iam => new(_connection);

    protected Nabto.Edge.Client.Tests.TestDeviceRunner _testDevice = new TestDeviceRunner();

    private readonly string _privateKey;

    public LocalAllowAllIamFixture()
    {
        _client = Nabto.Edge.Client.NabtoClient.Create();
        _privateKey = _client.CreatePrivateKey();
        _connection = CreateConnection();
    }

    private INabtoConnection CreateConnection()
    {
        var connection = _client.CreateConnection(new ConnectionOptions());
        connection.UpdateOptions(GetConnectionOptions());
        connection.UpdateOptions(new ConnectionOptions { PrivateKey = _privateKey });
        return connection;
    }

    public void Dispose()
    {
        _testDevice.Dispose();
    }

    public ConnectionOptions GetConnectionOptions()
    {
        return new ConnectionOptions { ProductId = _testDevice.ProductId, DeviceId = _testDevice.DeviceId, Local = true, Remote = false };
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    public async Task InitializeAsync()
    {
        // The device was started by this fixture a moment ago and may not be discoverable on the
        // local network yet (seen on the Windows runners), so the first connect is retried.
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
        while (true)
        {
            try
            {
                await _connection.ConnectAsync();
                return;
            }
            catch (NabtoException e) when (e.Error == NabtoErrorCode.NoChannels && DateTime.UtcNow < deadline)
            {
                _connection.Dispose();
                _connection = CreateConnection();
                await Task.Delay(250);
            }
        }
    }

    public async Task<string> CreateDefaultUser()
    {
        var username = TestUtil.UniqueUsername();
        await Iam.CreateUserAsync(new IamUser { Username = username, Role = "Administrator", DisplayName = "displayname", Fingerprint = _connection.GetClientFingerprint() });
        return username;
    }
}
