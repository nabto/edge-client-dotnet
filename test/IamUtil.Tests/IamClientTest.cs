namespace Nabto.Edge.ClientIam.Tests;

using Nabto.Edge.Client;
using System.Formats.Cbor;

// IamClient against a fake connection: request paths, payloads and response decoding.
public class IamClientTest
{
    private static FakeConnection Cbor(object payload) =>
        new(new FakeCoapResponse(205, CoapContentFormat.ApplicationCbor, TestCbor.Encode(payload)));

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
        var reader = new CborReader(connection.LastPayload);
        Assert.Equal(1, reader.ReadStartMap());
        Assert.Equal("Username", reader.ReadTextString());
        Assert.Equal("alice", reader.ReadTextString());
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
        var payload = TestCbor.Map(
            ("Username", "alice"),
            ("Role", "Admin"),
            ("Fcm", TestCbor.Map(("ProjectId", "p"), ("Token", "t"))),
            ("NotificationCategories", new object[] { "a", "b" }),
            ("SomethingNew", TestCbor.Map(("Nested", new object[] { 42, true }))));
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
        var connection = Cbor(TestCbor.Map(("Username", 42)));
        var ex = await Assert.ThrowsAsync<IamException>(() => new IamClient(connection).GetCurrentUserAsync());
        Assert.Equal(IamError.CannotParseResponse, ex.Error);
        Assert.NotNull(ex.InnerException);
    }

    [Fact]
    public async Task RolesWhichAreNotAnArrayAreCannotParseResponse()
    {
        var connection = Cbor(TestCbor.Map(("Admin", true)));
        var ex = await Assert.ThrowsAsync<IamException>(() => new IamClient(connection).GetRolesAsync());
        Assert.Equal(IamError.CannotParseResponse, ex.Error);
    }

    [Fact]
    public async Task AResponseWhichIsNotAMapIsCannotParseResponse()
    {
        var connection = Cbor(new object[] { "alice" });
        var ex = await Assert.ThrowsAsync<IamException>(() => new IamClient(connection).GetIamSettingsAsync());
        Assert.Equal(IamError.CannotParseResponse, ex.Error);
    }

    [Fact]
    public async Task DataAfterTheCborValueIsCannotParseResponse()
    {
        var payload = TestCbor.Encode(new object[] { "Admin" }).Append((byte)0x01).ToArray();
        var connection = new FakeConnection(new FakeCoapResponse(205, CoapContentFormat.ApplicationCbor, payload));
        var ex = await Assert.ThrowsAsync<IamException>(() => new IamClient(connection).GetRolesAsync());
        Assert.Equal(IamError.CannotParseResponse, ex.Error);
    }

    [Fact]
    public async Task IndefiniteLengthCborIsDecoded()
    {
        var writer = new CborWriter();
        writer.WriteStartMap(null);
        writer.WriteTextString("Username");
        writer.WriteTextString("alice");
        writer.WriteTextString("NotificationCategories");
        writer.WriteStartArray(null);
        writer.WriteTextString("a");
        writer.WriteEndArray();
        writer.WriteEndMap();
        var connection = new FakeConnection(new FakeCoapResponse(205, CoapContentFormat.ApplicationCbor, writer.Encode()));
        var user = await new IamClient(connection).GetCurrentUserAsync();
        Assert.Equal("alice", user.Username);
        Assert.Equal(new[] { "a" }, user.NotificationCategories);
    }

    [Fact]
    public async Task UnknownPairingModesAreLeftOut()
    {
        var payload = TestCbor.Map(("Modes", new object[] { "LocalOpen", "SomethingNew" }));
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

/// <summary>Encodes test payloads: strings, ints, bools, object[] arrays and <see cref="Map"/>s.</summary>
internal static class TestCbor
{
    public sealed record MapValue((string Key, object Value)[] Entries);

    public static MapValue Map(params (string Key, object Value)[] entries) => new(entries);

    public static byte[] Encode(object value)
    {
        var writer = new CborWriter();
        Write(writer, value);
        return writer.Encode();
    }

    private static void Write(CborWriter writer, object value)
    {
        switch (value)
        {
            case string s: writer.WriteTextString(s); break;
            case int i: writer.WriteInt32(i); break;
            case bool b: writer.WriteBoolean(b); break;
            case object[] array:
                writer.WriteStartArray(array.Length);
                foreach (var item in array)
                {
                    Write(writer, item);
                }
                writer.WriteEndArray();
                break;
            case MapValue map:
                writer.WriteStartMap(map.Entries.Length);
                foreach (var (key, item) in map.Entries)
                {
                    writer.WriteTextString(key);
                    Write(writer, item);
                }
                writer.WriteEndMap();
                break;
            default: throw new ArgumentException("Not encodable: " + value);
        }
    }
}
