namespace Nabto.Edge.ClientIam.Tests;

using Xunit;

public class DeviceInfoTest : LocalAllowAllIamFixture
{

    [Fact]
    public async Task ListRoles()
    {

        var roles = await Iam.GetRolesAsync();
        Assert.True(roles.Count > 0);
    }

    [Fact]
    public async Task ListNotificationCategories()
    {
        var categories = await Iam.GetNotificationCategoriesAsync();
        Assert.Empty(categories);
    }
}
