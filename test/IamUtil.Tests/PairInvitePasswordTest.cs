namespace Nabto.Edge.ClientIam.Tests;

using Nabto.Edge.Client.Tests;
using Nabto.Edge.Client;


public class PairInvitePasswordTest : LocalAllowAllIamFixture
{
    [Fact]
    public async Task PairSuccess()
    {
        // create a new user on the device

        var username = TestUtil.UniqueUsername();
        string password = "supersecret";
        await Iam.CreateUserAsync(new IamUser { Username = username, Password = password, Role = "Administrator" });

        var c = _client.CreateConnection(new ConnectionOptions());
        c.UpdateOptions(GetConnectionOptions());
        c.UpdateOptions(new ConnectionOptions { PrivateKey = _client.CreatePrivateKey() });

        await c.ConnectAsync();

        await new IamClient(c).PairPasswordInviteAsync(username, password);

        var user = await new IamClient(c).GetCurrentUserAsync();
        Assert.Equal(username, user.Username);
    }
}
