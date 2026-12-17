namespace Nabto.Edge.ClientIam.Tests;

using Nabto.Edge.Client;
using Nabto.Edge.Client.Impl;
using Nabto.Edge.Client.Tests;
using PeterO.Cbor;

// IamUtil findings of the December 2026 code review (IDs as in the redesign plan). See
// NabtoClient.Tests/RegressionTest.cs for the conventions.

[Trait("Category", "Regression")]
public class RegressionTest
{
    [KnownFailingFact("B20", "P3.5")]
    [Trait("Regression", "B20")]
    public async Task UsernameIsOnePathSegment()
    {
        var connection = new FakeConnection(new FakeCoapResponse(404));
        var ex = await Assert.ThrowsAsync<IamException>(() => IamUtil.GetUserAsync(connection, "a/role"));
        Assert.Equal(IamError.USER_DOES_NOT_EXIST, ex.Error);
        Assert.Equal("/iam/users/a%2Frole", connection.LastPath);
    }

    [KnownFailingFact("B21", "P3.5")]
    [Trait("Regression", "B21")]
    public async Task MalformedCborIsCannotParseResponse()
    {
        // 0xff (a CBOR "break" without an indefinite-length item) is not valid CBOR.
        var connection = new FakeConnection(new FakeCoapResponse(205, CoapContentFormat.ApplicationCbor, new byte[] { 0xff }));
        var ex = await Assert.ThrowsAsync<IamException>(() => IamUtil.GetCurrentUserAsync(connection));
        Assert.Equal(IamError.CANNOT_PARSE_RESPONSE, ex.Error);
    }

    [KnownFailingFact("B21", "P3.5")]
    [Trait("Regression", "B21")]
    public async Task UserWithoutUsernameIsCannotParseResponse()
    {
        var payload = CBORObject.NewMap().Add("Role", "Administrator").EncodeToBytes();
        var connection = new FakeConnection(new FakeCoapResponse(205, CoapContentFormat.ApplicationCbor, payload));
        var ex = await Assert.ThrowsAsync<IamException>(() => IamUtil.GetCurrentUserAsync(connection));
        Assert.Equal(IamError.CANNOT_PARSE_RESPONSE, ex.Error);
    }
}

[Trait("Category", "Regression")]
public class CreateUserRollbackRegressionTest : LocalAllowAllIamFixture
{
    [KnownFailingFact("B22", "P3.3")]
    [Trait("Regression", "B22")]
    public async Task FailedCreateUserLeavesNoUser()
    {
        var username = TestUtil.UniqueUsername();
        // The user is created first; the invalid fingerprint is rejected by a later request.
        var ex = await Assert.ThrowsAsync<IamException>(() =>
            IamUtil.CreateUserAsync(_connection, new IamUser { Username = username, Fingerprint = "not-a-fingerprint" }));
        Assert.Equal(IamError.INVALID_INPUT, ex.Error);

        var getEx = await Assert.ThrowsAsync<IamException>(() => IamUtil.GetUserAsync(_connection, username));
        Assert.Equal(IamError.USER_DOES_NOT_EXIST, getEx.Error);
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
            await IamUtil.GetDeviceDetailsAsync(_connection);
        }
        await LiveNativeObjectsAssert.HandlesFreedAsync(baseline);
    }
}

/// <summary>A connection which records the CoAP requests made on it and answers them all with one response.</summary>
internal sealed class FakeConnection : IConnection
{
    private readonly FakeCoapResponse _response;

    public FakeConnection(FakeCoapResponse response)
    {
        _response = response;
    }

    public string? LastPath { get; private set; }

    public IConnection.ConnectionEventHandler? ConnectionEventHandlers { get; set; }

    public Task<CoapResponse> CoapAsync(CoapMethod method, string path, ReadOnlyMemory<byte> payload = default,
        CoapContentFormat? contentFormat = null, CancellationToken cancellationToken = default)
    {
        LastPath = path;
        return Task.FromResult(_response.ToResponse());
    }

    public IConnection.ConnectionType GetConnectionType() => throw new NotImplementedException();
    public void SetOptions(string json) => throw new NotImplementedException();
    public void SetOptions(ConnectionOptions options) => throw new NotImplementedException();
    public string GetOptionsAsJson() => throw new NotImplementedException();
    public ConnectionOptions GetOptions() => throw new NotImplementedException();
    public string GetDeviceFingerprint() => throw new NotImplementedException();
    public string GetClientFingerprint() => throw new NotImplementedException();
    public Task ConnectAsync() => throw new NotImplementedException();
    public Task CloseAsync() => throw new NotImplementedException();
    public void Stop() => throw new NotImplementedException();
    public Task PasswordAuthenticateAsync(string username, string password) => throw new NotImplementedException();
    public NabtoErrorCode GetLocalChannelErrorCode() => throw new NotImplementedException();
    public NabtoErrorCode GetRemoteChannelErrorCode() => throw new NotImplementedException();
    public NabtoErrorCode GetDirectCandidatesChannelErrorCode() => throw new NotImplementedException();
    public IStream CreateStream() => throw new NotImplementedException();
    public ITcpTunnel CreateTcpTunnel() => throw new NotImplementedException();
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
