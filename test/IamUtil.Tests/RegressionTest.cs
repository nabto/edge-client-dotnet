namespace Nabto.Edge.ClientIam.Tests;

using Nabto.Edge.Client;
using Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Tests;

// IamUtil findings of the December 2026 code review (IDs as in the redesign plan). See
// NabtoClient.Tests/RegressionTest.cs for the conventions.

[Trait("Category", "Regression")]
public class RegressionTest
{
    [Fact]
    [Trait("Regression", "B20")]
    public async Task UsernameIsOnePathSegment()
    {
        var connection = new FakeConnection(new FakeCoapResponse(404));
        var ex = await Assert.ThrowsAsync<IamException>(() => new IamClient(connection).GetUserAsync("a/role"));
        Assert.Equal(IamError.UserDoesNotExist, ex.Error);
        Assert.Equal("/iam/users/a%2Frole", connection.LastPath);
    }

    [Fact]
    [Trait("Regression", "B21")]
    public async Task MalformedCborIsCannotParseResponse()
    {
        // 0xff (a CBOR "break" without an indefinite-length item) is not valid CBOR.
        var connection = new FakeConnection(new FakeCoapResponse(205, CoapContentFormat.ApplicationCbor, new byte[] { 0xff }));
        var ex = await Assert.ThrowsAsync<IamException>(() => new IamClient(connection).GetCurrentUserAsync());
        Assert.Equal(IamError.CannotParseResponse, ex.Error);
    }

    [Fact]
    [Trait("Regression", "B21")]
    public async Task UserWithoutUsernameIsCannotParseResponse()
    {
        var payload = TestCbor.Encode(TestCbor.Map(("Role", "Administrator")));
        var connection = new FakeConnection(new FakeCoapResponse(205, CoapContentFormat.ApplicationCbor, payload));
        var ex = await Assert.ThrowsAsync<IamException>(() => new IamClient(connection).GetCurrentUserAsync());
        Assert.Equal(IamError.CannotParseResponse, ex.Error);
    }
}

[Trait("Category", "Regression")]
public class CreateUserRollbackRegressionTest : LocalAllowAllIamFixture
{
    [Fact]
    [Trait("Regression", "B22")]
    public async Task FailedCreateUserLeavesNoUser()
    {
        var username = TestUtil.UniqueUsername();
        // The user is created first; the invalid fingerprint is rejected by a later request.
        var ex = await Assert.ThrowsAsync<IamException>(() =>
            Iam.CreateUserAsync(new IamUser { Username = username, Fingerprint = "not-a-fingerprint" }));
        Assert.Equal(IamError.InvalidInput, ex.Error);

        var getEx = await Assert.ThrowsAsync<IamException>(() => Iam.GetUserAsync(username));
        Assert.Equal(IamError.UserDoesNotExist, getEx.Error);
    }
}

[CollectionDefinition(Name, DisableParallelization = true)]
public class IamLiveNativeObjectsCollection
{
    public const string Name = "IamLiveNativeObjects";
}

[Trait("Category", "Regression")]
[Collection(IamLiveNativeObjectsCollection.Name)]
public class LeakRegressionTest : LocalAllowAllIamFixture
{
    [Fact]
    [Trait("Regression", "B19")]
    public async Task IamCallsFreeTheirCoapRequests()
    {
        LiveNativeObjectsAssert.CollectGarbage();
        var baseline = LiveNativeObjects.Handles;
        for (int i = 0; i < 5; i++)
        {
            await Iam.GetDeviceDetailsAsync();
        }
        await LiveNativeObjectsAssert.HandlesFreedAsync(baseline);
    }
}

/// <summary>
/// A connection which records the CoAP requests made on it and answers them with the given responses
/// in order, repeating the last one.
/// </summary>
internal sealed class FakeConnection : INabtoConnection
{
    private readonly FakeCoapResponse[] _responses;

    public FakeConnection(params FakeCoapResponse[] responses)
    {
        _responses = responses;
    }

    public List<(CoapMethod Method, string Path)> Requests { get; } = new();

    public string? LastPath { get; private set; }
    public CoapMethod? LastMethod { get; private set; }
    public byte[]? LastPayload { get; private set; }
    public CancellationToken LastCancellationToken { get; private set; }

#pragma warning disable CS0067 // never raised
    public event EventHandler<ConnectionEventArgs>? StateChanged;
#pragma warning restore CS0067


    public Task<CoapResponse> CoapAsync(CoapMethod method, string path, ReadOnlyMemory<byte> payload = default,
        CoapContentFormat? contentFormat = null, CancellationToken cancellationToken = default)
    {
        LastPath = path;
        LastMethod = method;
        LastPayload = payload.ToArray();
        LastCancellationToken = cancellationToken;
        var response = _responses[Math.Min(Requests.Count, _responses.Length - 1)];
        Requests.Add((method, path));
        return Task.FromResult(response.ToResponse());
    }

    public ConnectionOptions GetOptions() => throw new NotImplementedException();
    public void UpdateOptions(ConnectionOptions options) => throw new NotImplementedException();
    public void UpdateOptions(string json) => throw new NotImplementedException();
    public string GetOptionsAsJson() => throw new NotImplementedException();
    public string GetDeviceFingerprint() => throw new NotImplementedException();
    public string GetClientFingerprint() => throw new NotImplementedException();
    public ConnectionType GetConnectionType() => throw new NotImplementedException();
    public ChannelErrors ChannelErrors => throw new NotImplementedException();
    public IAsyncEnumerable<ConnectionEvent> ReadEventsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task ConnectAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task PasswordAuthenticateAsync(string username, string password, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task CloseAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<INabtoStream> OpenStreamAsync(uint port, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public Task<ITcpTunnel> OpenTcpTunnelAsync(string service, ushort localPort = 0, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    public void Dispose() { }
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

internal sealed class FakeCoapResponse
{
    private readonly ushort _statusCode;
    private readonly CoapContentFormat? _contentFormat;
    private readonly byte[]? _payload;

    public FakeCoapResponse(ushort statusCode, CoapContentFormat? contentFormat = null, byte[]? payload = null)
    {
        _statusCode = statusCode;
        _contentFormat = contentFormat;
        _payload = payload;
    }

    public CoapResponse ToResponse() => new(_statusCode, _contentFormat, _payload ?? Array.Empty<byte>());
}
