namespace Nabto.Edge.ClientIam.Tests;

using Xunit;

public class PairLocalInitialTest : LocalAllowAllIamFixture
{

    [Fact]
    public async Task InitialPairing()
    {
        var exception = await Assert.ThrowsAsync<IamException>(async () => { await Iam.PairLocalInitialAsync(); });
        Assert.Equal(IamError.PairingModeDisabled, exception.Error);
    }
}
