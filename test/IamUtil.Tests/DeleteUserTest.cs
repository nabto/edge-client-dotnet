namespace Nabto.Edge.ClientIam.Tests;

using Xunit;

public class DeleteUserTest : LocalAllowAllIamFixture, IAsyncLifetime
{
    protected string _testUser1;
    public DeleteUserTest() : base()
    {
        _testUser1 = TestUtil.UniqueUsername();
    }

    public new async Task InitializeAsync()
    {
        await base.InitializeAsync();

        await Iam.CreateUserAsync(new IamUser { Username = _testUser1 });
    }

    [Fact]
    public async Task DeleteUser()
    {
        await Iam.DeleteUserAsync(_testUser1);

        var e = await Assert.ThrowsAsync<IamException>(async () => await Iam.GetUserAsync(_testUser1));
        Assert.Equal(IamError.UserDoesNotExist, e.Error);
    }

    [Fact]
    public async Task DeleteUser_NonExisting()
    {
        var e = await Assert.ThrowsAsync<IamException>(async () => { await Iam.DeleteUserAsync("nonexisting"); });
        Assert.Equal(IamError.UserDoesNotExist, e.Error);
    }
}
