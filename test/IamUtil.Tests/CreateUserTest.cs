namespace Nabto.Edge.ClientIam.Tests;

public class CreateUserTest : LocalAllowAllIamFixture
{

    [Fact]
    public async Task CreateUser()
    {
        var username = TestUtil.UniqueUsername();
        await Iam.CreateUserAsync(new IamUser { Username = username });

        // ensure we are not paired
        IamException ex = await Assert.ThrowsAsync<IamException>(async () => { await Iam.GetCurrentUserAsync(); });
        Assert.Equal(IamError.UserDoesNotExist, ex.Error);

        await Iam.UpdateUserFingerprintAsync(username, _connection.GetClientFingerprint());

        var user = await Iam.GetCurrentUserAsync();
        Assert.Equal(username, user.Username);
    }
}
