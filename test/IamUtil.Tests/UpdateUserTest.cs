namespace Nabto.Edge.ClientIam.Tests;

public class UpdateUserTest : LocalAllowAllIamFixture, IAsyncLifetime
{
    protected string _testUser1;
    protected string _testUser2;
    public UpdateUserTest() : base()
    {
        _testUser1 = TestUtil.UniqueUsername();
        _testUser2 = TestUtil.UniqueUsername();
    }

    public new async Task InitializeAsync()
    {
        await base.InitializeAsync();

        await Iam.CreateUserAsync(new IamUser { Username = _testUser1 });
        await Iam.CreateUserAsync(new IamUser { Username = _testUser2 });
    }

    [Fact]
    public async Task UpdateUserDisplayName()
    {
        var newDisplayName = TestUtil.RandomString(10);
        await Iam.UpdateUserDisplayNameAsync(_testUser1, newDisplayName);

        var updatedUser = await Iam.GetUserAsync(_testUser1);

        Assert.Equal(newDisplayName, updatedUser.DisplayName);
    }

    [Fact]
    public async Task UpdateUserFcm()
    {
        var projectId = TestUtil.RandomString(10);
        var token = TestUtil.RandomString(10);
        await Iam.UpdateUserFcmAsync(_testUser1, projectId, token);

        var updatedUser = await Iam.GetUserAsync(_testUser1);

        Assert.NotNull(updatedUser.Fcm);
        Assert.Equal(projectId, updatedUser.Fcm.ProjectId);
        Assert.Equal(token, updatedUser.Fcm.Token);
    }


    [Fact]
    public async Task UpdateUserFingerprint()
    {
        var newFingerprint = TestUtil.RandomFingerprint();
        await Iam.UpdateUserFingerprintAsync(_testUser1, newFingerprint);

        var updatedUser = await Iam.GetUserAsync(_testUser1);

        Assert.Equal(newFingerprint, updatedUser.Fingerprint);
    }

    [Fact]
    public async Task UpdateUserFingerprintConflict()
    {
        var newFingerprint = TestUtil.RandomFingerprint();
        await Iam.UpdateUserFingerprintAsync(_testUser1, newFingerprint);

        IamException e = await Assert.ThrowsAsync<IamException>(async () => { await Iam.UpdateUserFingerprintAsync(_testUser2, newFingerprint); });

        Assert.Equal(IamError.FingerprintInUse, e.Error);
    }


    [Fact]
    public async Task UpdateUserNotificationCategories()
    {
        await Iam.UpdateUserNotificationCategoriesAsync(_testUser1, new List<string> { });

        var user = await Iam.GetUserAsync(_testUser1);

        Assert.NotNull(user.NotificationCategories);
        Assert.Empty(user.NotificationCategories);
    }

    [Fact]
    public async Task UpdateUserPassword()
    {
        var password = TestUtil.RandomString(16);
        await Iam.UpdateUserPasswordAsync(_testUser1, password);
    }

    [Fact]
    public async Task UpdateUserRole_NonExisisting()
    {
        var role = TestUtil.RandomString(10);
        var e = await Assert.ThrowsAsync<IamException>(async () => { await Iam.UpdateUserRoleAsync(_testUser1, role); });

        Assert.Equal(IamError.UserOrRoleDoesNotExist, e.Error);
    }

    [Fact]
    public async Task UpdateUserRole()
    {
        var roles = await Iam.GetRolesAsync();
        var role = roles[0];
        await Iam.UpdateUserRoleAsync(_testUser1, role);
        var user = await Iam.GetUserAsync(_testUser1);
        Assert.Equal(role, user.Role);
    }

    [Fact]
    public async Task UpdateUserSct()
    {
        var sct = TestUtil.RandomString(16);
        await Iam.UpdateUserSctAsync(_testUser1, sct);
        var user = await Iam.GetUserAsync(_testUser1);
        Assert.Equal(sct, user.Sct);
    }

    [Fact]
    public async Task UpdateUserUsernameAsync()
    {
        var newUsername = TestUtil.UniqueUsername();
        await Iam.UpdateUserUsernameAsync(_testUser1, newUsername);
        var user = await Iam.GetUserAsync(newUsername);
        Assert.Equal(newUsername, user.Username);
    }

    [Fact]
    public async Task UpdateUserUsernameNotUniqueAsync()
    {
        var e = await Assert.ThrowsAsync<IamException>(async () => { await Iam.UpdateUserUsernameAsync(_testUser1, _testUser2); });
        Assert.Equal(IamError.UsernameExists, e.Error);
    }


}
