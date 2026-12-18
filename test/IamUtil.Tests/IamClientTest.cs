namespace Nabto.Edge.ClientIam.Tests;

using Nabto.Edge.Client;
using PeterO.Cbor;

// IamClient against a fake connection: request paths, payloads and response decoding.
public class IamClientTest
{
    private static FakeConnection Cbor(CBORObject payload) =>
        new(new FakeCoapResponse(205, CoapContentFormat.ApplicationCbor, payload.EncodeToBytes()));

    public static IEnumerable<object[]> UserCalls() => new[]
    {
        new object[] { "GetUserAsync", "", (Func<IamClient, Task>)(c => c.GetUserAsync("a/b c")) },
        new object[] { "DeleteUserAsync", "", (Func<IamClient, Task>)(c => c.DeleteUserAsync("a/b c")) },
        new object[] { "UpdateUserFingerprintAsync", "/fingerprint", (Func<IamClient, Task>)(c => c.UpdateUserFingerprintAsync("a/b c", "f")) },
        new object[] { "UpdateUserPasswordAsync", "/password", (Func<IamClient, Task>)(c => c.UpdateUserPasswordAsync("a/b c", "p")) },
        new object[] { "UpdateUserRoleAsync", "/role", (Func<IamClient, Task>)(c => c.UpdateUserRoleAsync("a/b c", "r")) },
        new object[] { "UpdateUserSctAsync", "/sct", (Func<IamClient, Task>)(c => c.UpdateUserSctAsync("a/b c", "s")) },
        new object[] { "UpdateUserUsernameAsync", "/username", (Func<IamClient, Task>)(c => c.UpdateUserUsernameAsync("a/b c", "n")) },
        new object[] { "UpdateUserDisplayNameAsync", "/display-name", (Func<IamClient, Task>)(c => c.UpdateUserDisplayNameAsync("a/b c", "d")) },
        new object[] { "UpdateUserFcmAsync", "/fcm", (Func<IamClient, Task>)(c => c.UpdateUserFcmAsync("a/b c", "p", "t")) },
        new object[] { "UpdateUserNotificationCategoriesAsync", "/notification-categories", (Func<IamClient, Task>)(c => c.UpdateUserNotificationCategoriesAsync("a/b c", new[] { "x" })) },
    };

    [Theory]
    [MemberData(nameof(UserCalls))]
    public async Task UsernamesAreEscapedInPaths(string name, string suffix, Func<IamClient, Task> call)
    {
        var connection = new FakeConnection(new FakeCoapResponse(204));
        try
        {
            await call(new IamClient(connection));
        }
        catch (IamException)
        {
            // GetUserAsync can't decode the empty response; only the path matters here.
        }
        Assert.True(connection.LastPath == "/iam/users/a%2Fb%20c" + suffix, $"{name}: {connection.LastPath}");
    }

    [Fact]
    public async Task TheCancellationTokenIsPassedOn()
    {
        var connection = new FakeConnection(new FakeCoapResponse(204));
        using var cts = new CancellationTokenSource();
        await new IamClient(connection).UpdateUserSctAsync("u", "s", cts.Token);
        Assert.Equal(cts.Token, connection.LastCancellationToken);
    }

    [Fact]
    public async Task CreateUserSendsTheUsername()
    {
        var connection = new FakeConnection(new FakeCoapResponse(201));
        await new IamClient(connection).CreateUserAsync(new IamUser { Username = "alice" });
        Assert.Equal(CoapMethod.Post, connection.LastMethod);
        Assert.Equal("/iam/users", connection.LastPath);
        Assert.Equal("alice", CBORObject.DecodeFromBytes(connection.LastPayload)["Username"].AsString());
    }

    [Fact]
    public async Task AFailedCreateUserDeletesTheUser()
    {
        // Created, display name set, role rejected, deleted.
        var connection = new FakeConnection(new FakeCoapResponse(201), new FakeCoapResponse(204), new FakeCoapResponse(404), new FakeCoapResponse(202));
        var ex = await Assert.ThrowsAsync<IamException>(() =>
            new IamClient(connection).CreateUserAsync(new IamUser { Username = "a/b", DisplayName = "A", Role = "nope" }));
        Assert.Equal(IamError.UserOrRoleDoesNotExist, ex.Error);
        Assert.False(ex.Data.Contains(IamClient.RollbackFailureKey));
        Assert.Equal(new[]
        {
            (CoapMethod.Post, "/iam/users"),
            (CoapMethod.Put, "/iam/users/a%2Fb/display-name"),
            (CoapMethod.Put, "/iam/users/a%2Fb/role"),
            (CoapMethod.Delete, "/iam/users/a%2Fb"),
        }, connection.Requests);
    }

    [Fact]
    public async Task AFailedRollbackIsAttachedToTheOriginalException()
    {
        // Created, fingerprint rejected, delete forbidden.
        var connection = new FakeConnection(new FakeCoapResponse(201), new FakeCoapResponse(409), new FakeCoapResponse(403));
        var ex = await Assert.ThrowsAsync<IamException>(() =>
            new IamClient(connection).CreateUserAsync(new IamUser { Username = "u", Fingerprint = "f" }));
        Assert.Equal(IamError.FingerprintInUse, ex.Error);
        var rollbackFailure = Assert.IsType<IamException>(ex.Data[IamClient.RollbackFailureKey]);
        Assert.Equal(IamError.Forbidden, rollbackFailure.Error);
    }

    [Fact]
    public async Task ACreateUserWhichFailsToCreateDeletesNothing()
    {
        var connection = new FakeConnection(new FakeCoapResponse(409));
        var ex = await Assert.ThrowsAsync<IamException>(() =>
            new IamClient(connection).CreateUserAsync(new IamUser { Username = "u", Role = "r" }));
        Assert.Equal(IamError.UsernameExists, ex.Error);
        Assert.Single(connection.Requests);
    }

    [Fact]
    public async Task UserIsDecoded()
    {
        var payload = CBORObject.NewMap()
            .Add("Username", "alice")
            .Add("Role", "Admin")
            .Add("Fcm", CBORObject.NewMap().Add("ProjectId", "p").Add("Token", "t"))
            .Add("NotificationCategories", CBORObject.NewArray().Add("a").Add("b"))
            .Add("SomethingNew", 42);
        var user = await new IamClient(Cbor(payload)).GetCurrentUserAsync();
        Assert.Equal("alice", user.Username);
        Assert.Equal("Admin", user.Role);
        Assert.Null(user.DisplayName);
        Assert.Equal(new Fcm("p", "t"), user.Fcm);
        Assert.Equal(new[] { "a", "b" }, user.NotificationCategories);
    }

    [Fact]
    public async Task UsernameOfTheWrongTypeIsCannotParseResponse()
    {
        var connection = Cbor(CBORObject.NewMap().Add("Username", 42));
        var ex = await Assert.ThrowsAsync<IamException>(() => new IamClient(connection).GetCurrentUserAsync());
        Assert.Equal(IamError.CannotParseResponse, ex.Error);
        Assert.NotNull(ex.InnerException);
    }

    [Fact]
    public async Task RolesWhichAreNotAnArrayAreCannotParseResponse()
    {
        var connection = Cbor(CBORObject.NewMap().Add("Admin", true));
        var ex = await Assert.ThrowsAsync<IamException>(() => new IamClient(connection).GetRolesAsync());
        Assert.Equal(IamError.CannotParseResponse, ex.Error);
    }

    [Fact]
    public async Task AResponseWhichIsNotAMapIsCannotParseResponse()
    {
        var connection = Cbor(CBORObject.NewArray().Add("alice"));
        var ex = await Assert.ThrowsAsync<IamException>(() => new IamClient(connection).GetIamSettingsAsync());
        Assert.Equal(IamError.CannotParseResponse, ex.Error);
    }

    [Fact]
    public async Task UnknownPairingModesAreLeftOut()
    {
        var payload = CBORObject.NewMap().Add("Modes", CBORObject.NewArray().Add("LocalOpen").Add("SomethingNew"));
        var details = await new IamClient(Cbor(payload)).GetDeviceDetailsAsync();
        Assert.Equal(new[] { PairingMode.LocalOpen }, details.Modes);
        Assert.Null(details.FriendlyName);
    }

    [Fact]
    public async Task IamExceptionIsANabtoEdgeException()
    {
        var connection = new FakeConnection(new FakeCoapResponse(403));
        await Assert.ThrowsAsync<IamException>(() => new IamClient(connection).GetRolesAsync());
        var ex = await Assert.ThrowsAnyAsync<NabtoEdgeException>(() => new IamClient(connection).GetRolesAsync());
        Assert.Equal(IamError.Forbidden, ((IamException)ex).Error);
    }
}
